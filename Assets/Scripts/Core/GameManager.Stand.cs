using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    GameObject stand;
    Transform engineRoot;
    List<BenchPart> stages;
    Mesh casting;
    readonly List<GameObject> internals=new List<GameObject>();
    readonly Dictionary<int,GameObject> pistons=new Dictionary<int,GameObject>();
    bool building;
    float spin,elevationMotor;
    V shopEye;
    Quaternion shopLook;
    int CurrentStep=>onLift.motorDepth-(building?1:0);
    bool HasStep=>CurrentStep>=0&&CurrentStep<stages.Count;
    Transform swivel,cart;
    float standRoll;
    void BuildMotorCart(){
        standRoll=0;
        cart=RigNode("Mobile engine stand",room.transform);
        cart.localPosition=onLift.placed?onLift.cartSpot:MotorDock;
        if(Fixture(cart,"ScoutProp75",new V(0,-1.35f,0),0))return;
        for(int s=-1;s<=1;s+=2){
            float x=s*.36f;
            Strut(cart,new V(x,-1.24f,-.56f),new V(x,-1.24f,.55f),.075f,0xb74223);
            foreach(float z in new[]{-.48f,.46f}){
                var caster=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                caster.GetComponent<Collider>().enabled=false;
                caster.transform.SetParent(cart,false);
                caster.transform.localPosition=new V(x,-1.293f,z);
                caster.transform.localRotation=Quaternion.Euler(0,0,90);
                caster.transform.localScale=new V(.114f,.026f,.114f);
                caster.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(0x23282b));
            }
            Strut(cart,new V(x,-1.2f,-.48f),new V(0,-.65f,-.48f),.048f,0xbf4023);
        }
        Strut(cart,new V(-.38f,-1.24f,-.48f),new V(.38f,-1.24f,-.48f),.09f,0xbf4023);
        Strut(cart,new V(0,-1.24f,-.48f),new V(0,0,-.48f),.098f,0xbf4023);
        Strut(cart,new V(0,0,-.65f),new V(0,0,-.27f),.14f,0x394249);
        Strut(cart,new V(-.27f,0,-.64f),new V(.27f,0,-.64f),.034f,0xe2a426);
    }
    void RollMotor(){
        standRoll=(standRoll+90)%360;
        swivel.localRotation=Quaternion.Euler(0,0,standRoll);
        PlayShopSound();
    }
    void OpenStand(){
        if(onLift.onHook){ShopNotice("Lower the engine onto the stand first.");return;}
        if(!onLift.Off(17)){ShopNotice("Remove the engine from the vehicle first.");return;}
        if(onLift.toolJob>0&&onLift.toolJob<=31){ShopNotice("Press F to finish the open assembly first.");return;}
        buildSheet=false;confirmCore=false;
        Highlight(null);ghost=-1;RefreshParts();SetCursorLocked(false);
        shopEye=studio.transform.position;shopLook=studio.transform.rotation;
        stand=new GameObject("Engine service stand");stand.transform.position=cart.position;
        swivel=RigNode("Locking spindle",stand.transform);
        swivel.localRotation=Quaternion.Euler(0,0,standRoll);
        var builder=new Coachwork(onLift,VehicleCatalog.Get(YardFleet.Class(onLift)));
        stages=builder.Motor(out casting);
        engineRoot=ToolObject(swivel,casting);
        foreach(var part in stages){
            internals.Add(ToolObject(swivel,part.mesh).gameObject);
            if(part.piston)pistons[part.slot]=ToolObject(swivel,part.piston).gameObject;
        }
        building=onLift.toolJob>31?onLift.toolFit:onLift.motorDepth==stages.Count;
        PoseRig();RefreshStand();
    }
    void RefreshStand(){
        int step=CurrentStep;
        int slot=HasStep?stages[step].slot:0;
        engineRoot.gameObject.SetActive(slot==0);
        var build=onLift.Build;
        var baseFinish=engineRoot.GetComponent<Renderer>().sharedMaterial;
        var broken=Mat.Lit(new Color(.46f,.09f,.035f),.12f,.35f);
        foreach(var p in pistons)p.Value.SetActive(p.Key==slot);
        for(int i=0;i<stages.Count;i++){
            var part=internals[i];var data=stages[i];
            part.SetActive(data.slot==slot&&(i>=onLift.motorDepth||i==step));
            if(!part.activeSelf)continue;
            var renderer=part.GetComponent<Renderer>();
            if(highlighter==null){highlighter=new MaterialPropertyBlock();highlighter.SetFloat("_Focus",1);}
            renderer.SetPropertyBlock(i==step?highlighter:null);
            int group=EngineGroup(data.mesh.name);
            bool failed=group>=0&&build.damage[group]>=1;
            renderer.sharedMaterial=failed?broken:building&&i==step?outline:baseFinish;
        }
        V normal=HasStep?stages[step].axis:V.up;
        spin=normal.z<-.5f?146:34;
        elevationMotor=normal.y<-.5f?-51:normal.y>.5f?48:17;
        PositionStand();
    }
    void PositionStand(){
        int slot=HasStep?stages[CurrentStep].slot:0;
        var center=stand.transform.position+V.up*(slot>0?-.113f:.084f);
        studio.fieldOfView=40;
        studio.transform.position=center+Quaternion.Euler(-elevationMotor,spin,0)*V.forward*(slot>0?.487f:1.44f);
        studio.transform.LookAt(center);
    }
    void DisposeMotor(){
        if(stages!=null)foreach(var p in stages){Destroy(p.mesh);if(p.piston)Destroy(p.piston);}
        if(casting)Destroy(casting);
        internals.Clear();pistons.Clear();stages=null;
    }
    void LeaveStand(){
        studio.transform.SetPositionAndRotation(shopEye,shopLook);studio.fieldOfView=65;
        stand.SetActive(false);Destroy(stand);stand=null;DisposeMotor();PoseRig();
        SetCursorLocked(false);ShopNotice("Engine stand saved. T returns to it.");
    }
    static int Journal(string part){
        if(part.StartsWith("Rod cap ")&&int.TryParse(part.Substring(8),out int r)&&r>=1&&r<=4)return r-1;
        if(part.StartsWith("Main cap ")&&int.TryParse(part.Substring(9),out int m)&&m>=1&&m<=5)return m+3;
        return -1;
    }
    void DrawBearing(int i){
        Block(26,638,665,151,Ink);
        bool read=(onLift.gauged&(1<<i))!=0;
        TextAt(42,650,625,(read?onLift.Clearance(i)+" microns":"Gauge required")+"   /   Target 30–50 microns",20,onLift.BearingOK(i)?Sea:Orange);
        for(int j=0;j<3;j++){
            if(Btn(42+j*210,709,200,new[]{"Gauge","Thinner +10","Thicker -10"}[j],false,j==0||read)){
                onLift.FitBearing(i,j==0?0:j==1?-1:1);
                SaveProgress(false);
            }
        }
    }
    bool buildSheet,confirmCore;
    static int EngineGroup(string name){
        if(name=="Crankshaft")return 1;
        if(name.EndsWith("Connecting rod"))return 2;
        if(name.EndsWith("Wrist pin"))return 3;
        if(name.EndsWith("Ring pack"))return 4;
        if(name.EndsWith("Cylinder head"))return 5;
        if(name.EndsWith("Camshaft"))return 6;
        if(name.EndsWith("Valves and springs"))return 7;
        if(name.EndsWith("Head gasket"))return 8;
        if(name=="Oil pickup")return 9;
        if(name=="Flywheel")return 10;
        if(name.EndsWith("Timing drive"))return 11;
        return -1;
    }
    int StripTo(int group)=>group==0?stages.Count:stages.FindLastIndex(p=>EngineGroup(p.mesh.name)==group)+1;
    bool NeedsBenchPart(){
        if(!building||!HasStep)return false;
        var b=onLift.Build;
        int i=EngineGroup(stages[CurrentStep].mesh.name);
        return b.Absent(0)||b.damage[0]>=1||(i>=0&&(b.Absent(i)||b.damage[i]>=1));
    }
    bool FitInternal(int i,int grade){
        if(i<0||i>=EngineBuild.Groups.Length||grade<0||grade>2||onLift.rented||onLift.Job||onLift.toolJob!=0)return false;
        int depth=StripTo(i);
        var b=onLift.Build;
        if(depth<=0||onLift.motorDepth<depth||(!b.Absent(i)&&b.grade[i]==grade&&b.damage[i]<=0))return false;
        if(!Y.Pay(Data,EngineBuild.Price(i,grade),onLift))return false;
        b.grade[i]=grade;b.damage[i]=0;b.missing&=~(1<<i);
        if(i==0||i==1||i==2){onLift.gauged=0;onLift.shells=null;onLift.bearingWear=0;}
        if(i<=5)onLift.FreshEngine();
        if(i<=5||i==8)onLift.coolantC=82;
        onLift.dynoLast=null;onLift.roadVerified=false;
        onLift.leakTested=onLift.leakFailed=0;onLift.meterChecks&=~(1<<4);
        confirmCore=false;RefreshStand();SaveProgress(false);PlayShopSound();return true;
    }
    bool EmptyStockCore=>onLift.Build.missing==(1<<EngineBuild.Groups.Length)-2&&onLift.Build.grade[0]==0&&onLift.Build.damage[0]==0;
    bool StartBareBuild(){
        if(EmptyStockCore||onLift.Job||onLift.rented||onLift.toolJob!=0||onLift.motorDepth!=stages.Count||!Y.Pay(Data,EngineBuild.Price(0,0),onLift))return false;
        onLift.NewLongBlock();
        onLift.Build.missing=(1<<EngineBuild.Groups.Length)-2;
        confirmCore=false;building=true;RefreshStand();SaveProgress(false);return true;
    }
    void DrawEngineSheet(){
        var b=onLift.Build;
        Block(15,76,1410,807,Ink);
        TextAt(38,88,584,"ENGINE BUILD   /   "+b.Status,21,b.Ready?Sea:Orange);
        TextAt(630,88,760,"Torque vs. stock   /   2000 rpm  "+Mathf.RoundToInt(100*b.Output(2000))+"%     6000 rpm  "+Mathf.RoundToInt(100*b.Output(6000))+"%     Cash $"+Mathf.FloorToInt(Data.money),18);
        TextAt(38,135,1360,"Component set        /        Damage        /        Access                 Factory                              Sport                                  Race",18,Fog);
        for(int i=0;i<EngineBuild.Groups.Length;i++){
            int y=181+46*i,depth=StripTo(i);
            bool open=depth>0&&onLift.motorDepth>=depth&&onLift.toolJob==0&&!onLift.Job&&!onLift.rented;
            TextAt(38,y,226,EngineBuild.Groups[i],18);
            TextAt(266,y,105,b.Absent(i)?"Missing":b.damage[i]>=1?"Broken":Mathf.FloorToInt(b.damage[i]*100)+"%",17,b.Absent(i)||b.damage[i]>.5f?Orange:Sea);
            TextAt(373,y,150,open?"Exposed":depth==0?"N/A":onLift.Job||onLift.rented?"Locked":"Strip to "+depth,17,Fog);
            for(int level=0;level<3;level++){
                int price=EngineBuild.Price(i,level);
                bool current=!b.Absent(i)&&b.grade[i]==level;
                bool keep=current&&b.damage[i]<=0;
                string label=EngineBuild.Label(i,level)+(keep?"  / fitted":"  $"+price);
                if(Btn(518+level*295,y,286,label,current,open&&!keep&&Data.money>=price)){
                    FitInternal(i,level);GUIUtility.ExitGUI();
                }
            }
        }
        TextAt(38,742,1365,"Stroker adds low-end torque. Cams favor high rpm. Reinforce rods for boost, springs for revs and gaskets for heat.",17,Fog);
        TextAt(38,778,1365,confirmCore?"Replace ALL internals with an empty stock block? Buy all 11 sets before assembly.":"Prices cover each complete set. Strip to the indicated step to change it. Q reverses the stand sequence.",18,confirmCore?Orange:Sea);
        if(Btn(38,825,524,EmptyStockCore?"Bare block fitted":confirmCore?"Confirm new block / $460":"Start from bare block / $460",confirmCore,!EmptyStockCore&&onLift.motorDepth==stages.Count&&!onLift.Job&&!onLift.rented&&onLift.toolJob==0&&Data.money>=460)){
            if(confirmCore)StartBareBuild();else confirmCore=true;
            GUIUtility.ExitGUI();
        }
        if(Btn(1050,825,340,"B   Return to stand",true)){buildSheet=confirmCore=false;GUIUtility.ExitGUI();}
    }
    void StartMotorStep(){
        if(NeedsBenchPart()){buildSheet=true;SetCursorLocked(false);return;}
        if(!HasStep)return;
        var p=stages[CurrentStep];
        if(building&&onLift.toolJob==0&&!onLift.BearingOK(Journal(p.mesh.name)))return;
        StartTool(new Mount{mesh=p.mesh,axis=p.axis,pins=p.points,tool=p.tool,mm=p.size,name=p.mesh.name},32+CurrentStep,building,true);
    }
    void FinishMotorStep(){
        if(building&&HasStep&&stages[CurrentStep].mesh.name=="Crankshaft")onLift.FreshEngine();
        onLift.motorDepth+=building?-1:1;
        if(onLift.motorDepth==0)Y.message="Engine assembled. Return to the vehicle and fit it from the rack.";
        RefreshStand();SaveProgress(false);PlayShopSound();
    }
    void StandInput(){
        if(GameKeys.Down(KeyCode.B)||(buildSheet&&GameKeys.Down(KeyCode.Escape))){
            buildSheet=!buildSheet;confirmCore=false;SetCursorLocked(false);return;
        }
        if(buildSheet)return;
        if(GameKeys.Down(KeyCode.Escape)||GameKeys.Down(KeyCode.T)){LeaveStand();return;}
        bool turn=Input.GetMouseButton(1);SetCursorLocked(turn);
        if(turn){
            spin+=Input.GetAxisRaw("Mouse X")*3;
            elevationMotor=Mathf.Clamp(elevationMotor-Input.GetAxisRaw("Mouse Y")*3,-76,76);
            PositionStand();return;
        }
        if(GameKeys.Down(KeyCode.X))RollMotor();
        if(GameKeys.Down(KeyCode.Q)&&onLift.toolJob==0){building=!building;RefreshStand();}
        if(GameKeys.Down(KeyCode.E)||GameKeys.Down(KeyCode.F))StartMotorStep();
    }
    void DrawStand(){
        TextAt(32,17,460,HasStep&&stages[CurrentStep].slot>0?"PISTON VISE":"ENGINE STAND",22,Orange);
        TextAt(492,17,550,building?"REASSEMBLY":"TEARDOWN",21,Sea);
        TextAt(1070,17,335,onLift.motorDepth+" / "+stages.Count+" removed",20);
        Block(0,70,1440f*onLift.motorDepth/stages.Count,4,Sea);
        if(buildSheet){DrawEngineSheet();return;}
        if(Btn(1010,94,394,"B   Engine builds / parts",true)){buildSheet=true;GUIUtility.ExitGUI();}
        TextAt(1010,145,420,onLift.Build.Status,18,onLift.Build.Ready?Sea:Orange);
        string current=HasStep?stages[CurrentStep].mesh.name:building?"Assembled   /   T to return and install":"Bare block and pistons   /   Q to rebuild";
        int partGroup=HasStep?EngineGroup(current):-1;
        if(partGroup>=0){
            var set=onLift.Build;
            string condition=set.Absent(partGroup)?"Missing":set.damage[partGroup]>=1?"BROKEN":EngineBuild.Label(partGroup,set.grade[partGroup]);
            TextAt(1010,187,410,EngineBuild.Groups[partGroup]+"  /  "+condition,18,NeedsBenchPart()?Orange:Sea);
        }
        TextAt(28,819,866,current,21,Sea);
        TextAt(28,858,1040,"E   Work on part    /    Q   Reverse order    /    X   Roll 90 degrees    /    RMB   Orbit    /    T   Vehicle",17,Fog);
        int journal=HasStep&&building&&onLift.toolJob==0?Journal(current):-1;
        if(journal>=0)DrawBearing(journal);
        if(HasStep&&onLift.BearingOK(journal)&&Btn(1024,836,386,NeedsBenchPart()?"Replace required parts":onLift.toolJob!=0?"Resume fasteners":building?"Fit next part":"Work on next part",true)){
            StartMotorStep();GUIUtility.ExitGUI();
        }
    }
    void ResumeTools(){
        if(onLift.toolJob>31){OpenStand();if(stand)StartMotorStep();return;}
        var a=assemblies.Find(x=>x.id==onLift.toolJob-1);
        if(a==null)return;
        ghost=onLift.toolFit?a.id:-1;RefreshParts();SelectAssembly(a);
    }
 }
}
