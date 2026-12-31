using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    sealed class Assembly {
        public int id;
        public Mount mount;
        public List<Transform> hardware=new List<Transform>();
        public Renderer renderer;
        public Material[] original;
        public MeshCollider hit;
    }
    readonly List<Assembly> assemblies=new List<Assembly>();

    ProjectCar onLift;
    bool enterFromYard;
    MaterialPropertyBlock highlighter;
    void Highlight(Assembly part){
        if(pointed==part)return;
        if(pointed!=null)pointed.renderer.SetPropertyBlock(null);
        pointed=part;
        if(pointed==null||ghost>=0)return;
        if(highlighter==null){highlighter=new MaterialPropertyBlock();highlighter.SetFloat("_Focus",1);}
        pointed.renderer.SetPropertyBlock(highlighter);
    }
    GameObject room;
    YardFleet lifted;
    Material outline;
    Assembly pointed,selected;
    MeshCollider frame;
    int ghost=-1;
    float liftHeight,liftGoal,yaw,pitch,eyeLevel;
    Transform carriage;
    string instruction;
    float notice;
    void AddAssembly(int i,GameObject obj){
        var r=obj.GetComponent<Renderer>();
        var mc=obj.AddComponent<MeshCollider>();mc.sharedMesh=obj.GetComponent<MeshFilter>().sharedMesh;
        assemblies.Add(new Assembly{id=i,renderer=r,original=r.sharedMaterials,hit=mc});
    }
    void EnterShop(ProjectCar c){
        glazing=null;shopPointer=false;
        if(c.Type.c&&!Y.heavyYard){Y.message="Purchase the heavy yard in Business.";return;}
        AudioSetup();
        ClearPreview();
        onLift=c;assemblies.Clear();ghost=-1;selected=pointed=null;
        room=new GameObject("Bay 01 service floor");
        EnsureStudio();
        BeginBayScene(c);
        FullBayCamera(true);
        var parts=new Dictionary<int,Mesh>();
        lifted=YardFleet.Create(c,room.transform,null,parts);
        frame=lifted.gameObject.AddComponent<MeshCollider>();
        frame.sharedMesh=lifted.GetComponent<MeshFilter>().sharedMesh;
        foreach(var pair in parts){
            var obj=new GameObject(ServiceParts.Name[pair.Key]);
            obj.transform.SetParent(lifted.transform,false);
            lifted.AttachOwned(obj,pair.Value);AddAssembly(pair.Key,obj);
        }
        lifted.ApplyMud();
        for(int i=0;i<lifted.wheels.Length;i++)AddAssembly(i,lifted.wheels[i].gameObject);
        if(!outline)outline=new Material(Resources.Load<Shader>("Shaders/Fit"));
        c.EnsureFit();liftHeight=liftGoal=0;eyeLevel=1.64f;
        var spec=VehicleCatalog.Get(YardFleet.Class(c));
        InstallLift(spec);EquipBench(room.transform);
        studio.enabled=true;studio.nearClipPlane=.025f;studio.fieldOfView=65;
        yaw=144;pitch=18;
        studio.transform.SetPositionAndRotation(room.transform.position+new V(-2.4f,eyeLevel,spec.length*.5f+1.54f),Quaternion.Euler(pitch,yaw,0));
        instruction="Aim at a part and click to loosen its fasteners.";notice=Time.unscaledTime+2;
        Physics.SyncTransforms();PrepareMounts();InitFieldWork();SetupHands();BuildMotorCart();SetupRig();BuildJack();BuildSupports();
        BuildAir();panelWork=heatLock=spraying=false;panelHeat=0;reservoir=-1;testKit=false;exchanging=false;RefreshParts();Physics.SyncTransforms();
        spillTimer=0;spillVisual=null;DrawSpills();
        ShowGlassDamage();
        if(onLift.toolJob>0)ShopNotice("F   Resume saved fasteners");
    }
    void WorkshopRoom(Transform root,bool heavy){
        const int grey=0x525b63,yellow=0xe9a32c,black=0x172129;
        WorkshopMesh(root,"FoundryBay",heavy);
        WorkshopMesh(root,"FoundryBenches",heavy);
        FurnishBay(root);
        int blue=heavy?0xa64819:0x163c49;
        if(heavy){
            Cube(0,5.4f,0,16,.35f,.55f,yellow);
            Cube(0,5,0,1,.48f,.82f,black);
            for(int k=-1;k<=1;k+=2){
                Cube(k*6,5.5f,0,.28f,.49f,19,yellow);
                Cube(k*1.16f,.033f,0,.92f,.055f,8,grey);
                for(int j=-14;j<=14;j++)Cube(k*1.16f,.063f,j*.27f,.9f,.016f,.037f,black);
            }
        }
        void Cube(float x,float y,float z,float a,float b,float c,int paint,bool glow=false){
            Piece(root,new V(x,y,z),new V(a,b,c),paint,glow);
        }
        var floor=Piece(root,new V(0,-.07f,0),new V(17,.14f,20),0x505457);
        var concrete=Mat.Lit(new Color(.28f,.305f,.32f),.42f);
        concrete.SetFloat("_Surface",3);
        floor.GetComponent<Renderer>().sharedMaterial=concrete;
        // Continuous rear liner inside the collision wall, behind the service sign.
        Cube(0,3,9.87f,16.94f,6,.12f,grey);
        Cube(0,.72f,9.79f,16.94f,1.44f,.06f,blue);
        Cube(0,1.48f,9.79f,16.94f,.08f,.06f,yellow);
        Cube(0,.1f,9.74f,16.94f,.2f,.08f,black);
        Cube(0,3.78f,9.77f,8.6f,1.42f,.17f,black);
        Cube(0,3.13f,9.66f,8.6f,.065f,.05f,yellow);
        var sign=new GameObject("Service department").AddComponent<TextMesh>();
        sign.transform.SetParent(root,false);
        sign.transform.localPosition=new V(0,3.8f,9.65f);
        sign.fontSize=80;sign.characterSize=.062f;sign.anchor=TextAnchor.MiddleCenter;
        sign.fontStyle=FontStyle.Bold;
        sign.text=heavy?"HEAVY   /   DIESEL":"JUNKYARD   /   GARAGE";
        WallText.Fit(sign,8,1.05f);
        for(int j=-3;j<=3;j++){
            float z=j*2.52f+1.26f;
            Cube(0,5.62f,z,16.9f,.27f,.12f,black);
            Cube(0,5.48f,z,16.9f,.048f,.28f,grey);
            for(int side=-1;side<=1;side+=2)
                Cube(side*8.22f,3.81f,z,.19f,3.55f,.16f,black);
        }
        for(int side=-1;side<=1;side+=2){
            Cube(side*2.94f,.005f,0,.26f,.01f,7.8f,black);
            for(int i=-32;i<=32;i++)Cube(side*2.94f,.012f,i*.12f,.24f,.009f,.064f,grey);
            Cube(side*8.06f,2.28f,0,.62f,.1f,7.92f,black);
            Cube(side*8,2.21f,0,.23f,.04f,7.7f,0xffedca,true);
            Cube(side*4.4f,3.4f,9.79f,.14f,5,.21f,black);
            Cube(side*5.18f,5.22f,0,.052f,.052f,19,0xb13e1e);
            Cube(side*5.32f,5.22f,0,.065f,.065f,19,grey);
        }
        for(int s=-1;s<=1;s+=2){
            Cube(1.8f*s,.009f,0,.045f,.01f,10,yellow);
            for(int j=-3;j<=3;j++){
                Cube(s*8.38f,4.17f,j*2.52f,.09f,1.4f,2.29f,0xb2d1da,true);
                Cube(s*8.3f,4.17f,j*2.52f,.09f,1.4f,.063f,grey);
                Cube(s*8.3f,4.17f,j*2.52f,.09f,.064f,2.29f,grey);
                CeilingFixture(currentBay,s*3.2f,j*2.5f);
            }
            if(s>0)Cube(8.224f,1.64f,3.1f,.068f,.78f,1.55f,black);
            TwoPost(root,s);
            for(int k=-1;k<=1;k+=2){
                var o=new GameObject("Bay lamp");o.transform.SetParent(root,false);
                o.transform.localPosition=new V(s*2.8f,4.6f,k*3.3f);
                var light=o.AddComponent<Light>();light.range=8;light.intensity=1.06f;currentBay.ceiling.Add(light);
            }
        }
        Cube(0,4.08f,-1.05f,4.72f,.18f,.43f,blue);
        BuildEntrance(root,blue);
        for(int j=-1;j<=1;j+=2){
            Cube(j*4.1f,1.3f,-9.5f,.18f,2.6f,.22f,yellow);
            for(int k=0;k<6;k++)Cube(j*4.1f,.21f+k*.4f,-9.5f,.19f,.17f,.24f,black);
        }
    }
    Transform crane,chain,loadRoot;
    V engineSeat;
    bool rigged;
    float transfer;
    static readonly V MotorDock=new V(-4.8f,1.35f,3.3f);
    Transform RigNode(string label,Transform parent){
        var t=new GameObject(label).transform;t.SetParent(parent,false);return t;
    }
    Transform Strut(Transform root,V a,V b,float width,int tint){
        var t=Piece(root,(a+b)*.5f,new V(width,width,(b-a).magnitude),tint).transform;
        t.rotation=Quaternion.LookRotation(b-a,Abs((b-a).normalized.y)>.99f?V.forward:V.up);return t;
    }
    void SetupRig(){
        var motor=assemblies.Find(a=>a.id==17);
        crane=null;rigged=false;transfer=0;
        if(motor==null)return;
        var mesh=motor.hit.sharedMesh;
        engineSeat=room.transform.InverseTransformPoint(motor.hit.transform.TransformPoint(mesh.bounds.center));
        crane=RigNode("Folding engine crane",room.transform);
        const int red=0xbd3421,steel=0x36404a;
        if(!Fixture(crane,"ScoutProp74",new V(0,0,.91f),0)){
        for(int s=-1;s<=1;s+=2){
            float x=s*.52f;
            Strut(crane,new V(x,.11f,-.35f),new V(x,.11f,1.63f),.09f,red);
            foreach(float z in new[]{-.28f,1.57f})Piece(crane,new V(x,.055f,z),new V(.065f,.105f,.12f),steel);
            Strut(crane,new V(x,.16f,1.54f),new V(0,1.12f,1.47f),.045f,steel);
        }
        Strut(crane,new V(-.55f,.11f,1.5f),new V(.55f,.11f,1.5f),.105f,red);
        Strut(crane,new V(0,.14f,1.5f),new V(0,2.36f,1.38f),.125f,red);
        Strut(crane,new V(0,2.33f,1.45f),new V(0,2.86f,0),.1f,red);
        Strut(crane,new V(0,.66f,1.4f),new V(0,2.58f,.68f),.06f,0xc8d3d9);
        Strut(crane,new V(0,.66f,1.4f),new V(0,1.83f,.96f),.097f,steel);
        }
        chain=Piece(crane,V.zero,V.one,0xe5af35).transform;
        loadRoot=RigNode("Suspended engine",room.transform);
        var body=RigNode("Power unit",loadRoot);
        body.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        body.gameObject.AddComponent<MeshRenderer>().sharedMaterials=motor.original;
        body.localRotation=motor.hit.transform.rotation;body.localScale=motor.hit.transform.lossyScale;
        body.localPosition=-(body.localRotation*V.Scale(mesh.bounds.center,body.localScale));
        rigged=onLift.toolJob==18;
        crane.localPosition=rigged?Flat(engineSeat):onLift.placed?onLift.craneSpot:new V(4.9f,0,4);
        transfer=TargetHeight;
        rolling=null;
        PoseRig();
    }
    bool exchanging;
    int donorIndex;
    bool ExchangeReady(ProjectCar c)=>c!=null&&!c.Job&&c.Off(17)&&!c.onHook&&c.toolJob==0&&c.motorDepth==0;
    bool CompatibleDonor(ProjectCar c)=>c!=onLift&&ExchangeReady(c)&&c.Type.c==onLift.Type.c&&c.Type.m==onLift.Type.m;
    List<ProjectCar> Donors()=>Y.garage.FindAll(CompatibleDonor);
    string MotorName(ProjectCar c)=>Catalog.engines[c.engine].n+"   #"+(c.motorOrigin==0?c.uid:c.motorOrigin);
    string MotorState(ProjectCar c)=>c.EngineDead?c.Build.Status:!c.issues.Contains(4)?"No engine fault":c.done.Contains(4)?"Engine repaired":"Engine fault";
    void ExchangeEngine(ProjectCar other){
        var a=onLift;
        if(!Y.garage.Contains(a)||!Y.garage.Contains(other)||!ExchangeReady(a)||!CompatibleDonor(other))return;
        if(a.motorOrigin==0)a.motorOrigin=a.uid;
        if(other.motorOrigin==0)other.motorOrigin=other.uid;
        a.leakTested=a.leakFailed=other.leakTested=other.leakFailed=0;
        a.meterChecks&=~(1<<4);other.meterChecks&=~(1<<4);
        (a.engineBuild,other.engineBuild)=(other.engineBuild,a.engineBuild);
        (a.bearingWear,other.bearingWear)=(other.bearingWear,a.bearingWear);
        (a.coolantC,other.coolantC)=(other.coolantC,a.coolantC);
        a.dynoLast=other.dynoLast=null;
        (a.shells,other.shells)=(other.shells,a.shells);
        (a.gauged,other.gauged)=(other.gauged,a.gauged);
        (a.runInStage,other.runInStage)=(other.runInStage,a.runInStage);
        (a.runInTime,other.runInTime)=(other.runInTime,a.runInTime);
        a.roadVerified=other.roadVerified=false;
        (a.fuelLow,other.fuelLow)=(other.fuelLow,a.fuelLow);
        (a.fuelMid,other.fuelMid)=(other.fuelMid,a.fuelMid);
        (a.fuelHigh,other.fuelHigh)=(other.fuelHigh,a.fuelHigh);
        (a.induction,other.induction)=(other.induction,a.induction);
        (a.ownedBoost,other.ownedBoost)=(other.ownedBoost,a.ownedBoost);
        (a.engine,other.engine)=(other.engine,a.engine);
        (a.motorOrigin,other.motorOrigin)=(other.motorOrigin,a.motorOrigin);
        void TradeFlag(List<int> left,List<int> right){
            bool l=left.Remove(4),r=right.Remove(4);
            if(l)right.Add(4);if(r)left.Add(4);
        }
        TradeFlag(a.issues,other.issues);TradeFlag(a.done,other.done);
        int change=(a.inspections^other.inspections)&(1<<4);
        a.inspections^=change;other.inspections^=change;
        System.Array.Resize(ref a.fieldWork,320);System.Array.Resize(ref other.fieldWork,320);
        for(int part=0;part<32;part++)if(ServiceParts.Fault(part)==4)
            for(int j=part*10;j<part*10+10;j++)
                (a.fieldWork[j],other.fieldWork[j])=(other.fieldWork[j],a.fieldWork[j]);
        standRoll=0;PoseRig();exchanging=false;
        SaveProgress(false);PlayShopSound();ShopNotice(MotorName(a)+" now on stand. L to lift.");
    }
    bool ExchangeInput(){
        if(exchanging){
            if(GameKeys.Down(KeyCode.Escape)||GameKeys.Down(KeyCode.P))exchanging=false;
            return true;
        }
        if(!GameKeys.Down(KeyCode.P))return false;
        if(!ExchangeReady(onLift)){ShopNotice("Put a complete engine on the stand in an owned project.");return true;}
        if(Gap(studio.transform.position-room.transform.position,cart.localPosition)>3.6f){ShopNotice("Walk up to the loaded stand first.");return true;}
        ReturnGear();Highlight(null);SetCursorLocked(false);donorIndex=0;exchanging=true;
        return true;
    }
    void DrawExchange(){
        var choices=Donors();
        Block(260,206,920,470,Ink);
        TextAt(296,226,805,"ENGINE EXCHANGE    /    P or Esc to close",24,Orange);
        TextAt(296,286,844,onLift.Name+"   /   "+MotorName(onLift),22,Ivory);
        TextAt(296,330,844,MotorState(onLift),18,Fog);
        if(choices.Count==0){
            TextAt(296,407,848,"No compatible engine on another stand.",22,Orange);
            TextAt(296,462,848,"Leave this engine here. Open another owned project and pull its engine.",19,Ivory);
            TextAt(296,506,848,"Match road vehicles, bikes or heavy equipment. Finish all engine work.",19,Fog);
            return;
        }
        donorIndex=Clamp(donorIndex,0,choices.Count-1);
        var donor=choices[donorIndex];
        TextAt(296,395,844,donor.Name+"   /   "+MotorName(donor),22,Sea);
        TextAt(296,440,844,MotorState(donor)+"     /     "+(donorIndex+1)+" of "+choices.Count,18,Fog);
        TextAt(296,500,850,"Each stand receives the other engine, including its faults. Both require installation.",18,Ivory);
        if(Btn(296,575,175,"Previous",false))donorIndex=(donorIndex+choices.Count-1)%choices.Count;
        if(Btn(484,575,170,"Next",false))donorIndex=(donorIndex+1)%choices.Count;
        if(Btn(697,575,438,"Exchange engines",true)){ExchangeEngine(donor);GUIUtility.ExitGUI();}
    }
    Transform rolling;
    V Flat(V p)=>new V(p.x,0,p.z);
    float Gap(V a,V b)=>V.Distance(Flat(a),Flat(b));
    bool Suspended=>onLift.Off(17)&&onLift.onHook&&!rigged;
    float TargetHeight=>rigged?engineSeat.y:Suspended?2.18f:MotorDock.y;
    bool RigMoving=>crane&&Abs(transfer-TargetHeight)>.001f;
    void SaveRig(){
        onLift.placed=true;onLift.craneSpot=crane.localPosition;onLift.cartSpot=cart.localPosition;
        SaveProgress(false);
    }
    void PoseRig(){
        if(!crane)return;
        bool carrying=rigged||Suspended||RigMoving;
        float length=carrying?Max(.08f,2.86f-transfer-.19f):.62f;
        chain.localPosition=V.up*(2.86f-length*.5f);chain.localScale=new V(.032f,length,.032f);
        loadRoot.localPosition=carrying?crane.localPosition+V.up*transfer:cart.localPosition;
        loadRoot.localRotation=carrying?Quaternion.identity:Quaternion.Euler(0,0,standRoll);
        loadRoot.gameObject.SetActive(onLift.Off(17)&&!stand&&ghost!=17);
    }
    bool HoodInPlace=>!onLift.Off(16)&&assemblies.Any(a=>a.id==16);
    void ToggleRig(){
        if(!crane||RigMoving)return;
        if(onLift.toolJob!=0||onLift.motorDepth!=0){ShopNotice("Complete the engine or fasteners first.");return;}
        if(liftGoal>0||liftHeight>0||jacking){ShopNotice("Lower the vehicle and stow the jack first.");return;}
        float carGap=Gap(crane.localPosition,engineSeat),standGap=Gap(crane.localPosition,cart.localPosition);
        if(rigged){
            rigged=false;ghost=-1;
            if(!onLift.Off(17))transfer=TargetHeight;
        }else if(onLift.Off(17)&&(!onLift.onHook||standGap<carGap)){
            if(standGap>1.1f){ShopNotice("Roll the hook over the engine stand.");return;}
            crane.localPosition=Flat(cart.localPosition);standRoll=0;onLift.onHook=!onLift.onHook;ghost=-1;
        }else{
            if(HoodInPlace){ShopNotice("Remove the hood before attaching the crane.");return;}
            if(carGap>1.1f){ShopNotice("Roll the hook over the engine bay.");return;}
            crane.localPosition=Flat(engineSeat);rigged=true;
            if(!onLift.Off(17))transfer=TargetHeight;
        }
        RefreshParts();SaveRig();
        ShopNotice(rigged?"Engine aligned. Work on the mounts.":Suspended?"G   Roll loaded crane":"Crane released.");
    }
    void GrabRig(Transform gear,V eye){
        if(!crane||!gear)return;
        if(rolling){rolling=null;SaveRig();return;}
        if(rigged||onLift.toolJob!=0||RigMoving){ShopNotice("Release the crane or finish the fasteners first.");return;}
        if(Gap(eye,gear.localPosition)>3.6f){ShopNotice("Walk closer to the equipment.");return;}
        ReturnGear();ghost=-1;Highlight(null);RefreshParts();rolling=gear;
    }
    bool RollBy(V delta){
        V next=rolling.localPosition+Flat(delta);
        if(Abs(next.x)>6.48f||next.z< -8.65f||next.z>7.3f)return false;
        var spec=VehicleCatalog.Get(YardFleet.Class(onLift));
        if(rolling==cart&&Abs(next.x)<spec.width*.5f+.65f&&Abs(next.z)<spec.length*.5f+.74f)return false;
        if(Abs(Abs(next.x)-2.15f)<.7f&&Abs(next.z+1.05f)<.81f)return false;
        rolling.localPosition=next;PoseRig();return true;
    }
    bool RigInput(){
        if(RigMoving){
            transfer=MoveTowards(transfer,TargetHeight,Time.unscaledDeltaTime*1.1f);
            PoseRig();
            if(!RigMoving&&rigged&&onLift.Off(17)){ghost=17;RefreshParts();ShopNotice("Engine seated. Tighten mounts.");}
            return true;
        }
        if(toolBelt)return false;
        if(GameKeys.Down(KeyCode.G)||GameKeys.Down(KeyCode.V)||rolling&&GameKeys.Down(KeyCode.Escape)){
            GrabRig(GameKeys.Down(KeyCode.V)?cart:crane,studio.transform.position-room.transform.position);return true;
        }
        if(rolling)return false;
        if(GameKeys.Down(KeyCode.L)){ToggleRig();return true;}
        if((rigged||Suspended)&&(GameKeys.Down(KeyCode.T)||GameKeys.Down(KeyCode.F)&&onLift.toolJob==0)){
            ShopNotice("Release the crane or set the engine on the stand first.");return true;
        }
        return false;
    }
    string RigLabel(){
        if(RigMoving)return "Moving hook";
        if(rolling==cart)return "WASD   Roll stand    /    V   Park";
        if(rolling)return "WASD   Roll crane    /    G   Park";
        if(rigged)return "L   Release crane";
        if(!crane)return "No engine mounts";
        if(onLift.Off(17)&&Gap(crane.localPosition,cart.localPosition)<=1.1f)return Suspended?"L   Lower onto stand":"L   Lift from stand";
        return HoodInPlace?"Remove hood before crane":"L   Hook over bay    /    "+Gap(crane.localPosition,engineSeat).ToString("F1")+" m";
    }
    Transform jack,jackHandle,jackArm,jackPad,jackInsert;
    bool jacking;
    float pumpTime;
    void BuildJack(){
        jacking=false;pumpTime=-1;
        jack=RigNode("Hydraulic trolley jack",room.transform);
        for(int s=-1;s<=1;s+=2){
            float z=s*.145f;
            Strut(jack,new V(-.09f,.091f,z),new V(1.06f,.091f,z),.072f,0x20689d);
            foreach(float x in new[]{0f,.97f}){
                var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.GetComponent<Collider>().enabled=false;
                wheel.transform.SetParent(jack,false);
                wheel.transform.localPosition=new V(x,.066f,z*1.27f);
                wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                wheel.transform.localScale=new V(.13f,.028f,.13f);
                wheel.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(0x20272b));
            }
        }
        jackHandle=RigNode("Pump lever",jack);jackHandle.localPosition=new V(.98f,.14f,0);
        Strut(jackHandle,V.zero,V.up*1.13f,.043f,0x909aa1);
        Strut(jackHandle,V.up*.92f,V.up*1.19f,.056f,0x172129);
        Piece(jack,new V(.89f,.11f,0),new V(.31f,.097f,.28f),0x104d89);
        jackArm=Piece(jack,V.zero,V.one,0x2e86bb).transform;
        jackPad=Piece(jack,V.zero,new V(.22f,.06f,.21f),0x20272b).transform;
        jackInsert=Fixture(jack,"ScoutProp76",V.zero,0);
        if(jackInsert)jackArm.gameObject.SetActive(false);
        UpdateJack();
    }
    void UpdateJack(){
        jack.localPosition=jacking?new V(.12f,0,.18f):new V(3.65f,0,-3.15f);
        float h=jacking?liftHeight-(OnSupports?.04f:0):0;
        V pivot=new V(.85f,.118f,0),tip=new V(0,.129f+h,0);
        jackArm.localPosition=(pivot+tip)*.5f;
        jackArm.localScale=new V(.14f,.075f,(tip-pivot).magnitude);
        jackArm.localRotation=Quaternion.LookRotation(tip-pivot);
        jackPad.localPosition=tip+V.up*.042f;
        if(jackInsert)jackInsert.localScale=new V(1,tip.y/.31f,1);
        jackHandle.localRotation=Quaternion.Euler(0,0,-23-49*Max(0,1-Abs(Time.unscaledTime-pumpTime-.16f)/.16f));
    }
    void JackAction(bool lower){
        if(rigged||onLift.toolJob!=0||Abs(liftHeight-liftGoal)>.01f){ShopNotice("Finish the current operation first.");return;}
        if(!jacking){
            if(lower)return;
            if(liftHeight>.01f||onLift.Type.c||onLift.Type.m){ShopNotice("Use the shop lift for this vehicle or lower it first.");return;}
            jacking=true;UpdateJack();ShopNotice("Jack positioned. Tap J to pump.");return;
        }
        if(lower){
            if(standsSet){liftGoal=StandHeight;ShopNotice("Supported. J lifts clear for stand removal.");return;}
            if(assemblies.Any(a=>a.id<4&&onLift.Off(a.id))){ShopNotice("Fit all wheels before lowering.");return;}
            liftGoal=0;
            if(liftHeight<=.01f){jacking=false;UpdateJack();ShopNotice("Jack stowed.");}
        }else{
            liftGoal=Min(.8f,liftGoal+.16f);pumpTime=Time.unscaledTime;
            if(hydraulic)shopAudio.PlayOneShot(hydraulic,.2f);
        }
    }
    bool JackInput(){
        if(GameKeys.Down(KeyCode.U)){ToggleSupports();return true;}
        if(GameKeys.Down(KeyCode.J)||GameKeys.Down(KeyCode.N)){JackAction(GameKeys.Down(KeyCode.N));return true;}
        if(jacking&&(GameKeys.Down(KeyCode.L)||GameKeys.Down(KeyCode.F)&&onLift.toolJob==0)){
            ShopNotice("N   Lower and stow the floor jack first.");return true;
        }
        return false;
    }
    Transform supports;
    bool standsSet;
    const float StandHeight=.68f;
    bool OnSupports=>standsSet&&Abs(liftHeight-StandHeight)<.01f&&liftGoal==StandHeight;
    void BuildSupports(){
        standsSet=false;
        supports=RigNode("Matched jack stands",room.transform);
        var spec=VehicleCatalog.Get(YardFleet.Class(onLift));
        for(int s=-1;s<=1;s+=2)for(int end=-1;end<=1;end+=2){
            var t=RigNode("Locking axle stand",supports);
            t.localPosition=new V(s*spec.width*.33f,0,end*spec.wheelBase*.29f);
            if(Fixture(t,"ScoutProp77",V.zero,0))continue;
            for(int i=-1;i<=1;i+=2)for(int k=-1;k<=1;k+=2){
                V foot=new V(.155f*i,.02f,.155f*k);
                Strut(t,foot,V.up*.51f,.043f,0xe89d21);
                Piece(t,foot,new V(.086f,.032f,.086f),0x2c3539);
            }
            Piece(t,V.up*.45f,new V(.124f,.23f,.124f),0xe89d21);
            Piece(t,V.up*.65f,new V(.074f,.35f,.074f),0x41474c);
            for(int r=0;r<5;r++)Piece(t,new V(s*.041f,.585f+r*.042f,0),new V(.019f,.015f,.065f),0x939da1);
            Piece(t,V.up*(StandHeight+.14f),new V(.205f,.062f,.124f),0x202427);
            Strut(t,V.up*.49f,new V(s*.195f,.536f,0),.028f,0xbc3222);
        }
        supports.gameObject.SetActive(false);
    }
    void ToggleSupports(){
        if(!jacking||liftHeight<.79f||liftGoal<.79f||onLift.toolJob!=0){
            ShopNotice("Pump the floor jack to full height with J first.");return;
        }
        if(standsSet&&assemblies.Any(a=>a.id<4&&onLift.Off(a.id))){ShopNotice("Fit all wheels before removing stands.");return;}
        standsSet=!standsSet;supports.gameObject.SetActive(standsSet);
        PlayShopSound();ShopNotice(standsSet?"Stands locked. N to settle onto them.":"Stands removed. N to lower.");
    }
    Transform spillVisual;
    float spillTimer;
    int SpillSlot=>currentBay.heavy?2:0;
    bool Dripping(int i)=>FluidLevel(i)>0&&!onLift.Off(i==0?17:21)&&
        (i==0?FaultPresent(0):StressFailure(12));
    void DrawSpills(){
        if(Y.baySpills==null||Y.baySpills.Length!=4)System.Array.Resize(ref Y.baySpills,4);
        if(!spillVisual){
            spillVisual=RigNode("Fluid on floor",room.transform);
            for(int i=0;i<2;i++)for(int j=0;j<4;j++)
                AirShape(spillVisual,PrimitiveType.Cylinder,V.zero,V.one,i==0?0x281c14:0x439946);
        }
        for(int i=0;i<2;i++)for(int j=0;j<4;j++){
            int amount=Y.baySpills[SpillSlot+i];
            var spot=spillVisual.GetChild(i*4+j);
            spot.gameObject.SetActive(amount>0);
            float width=Min(1.15f,.17f+.105f*Sqrt(amount));
            spot.localPosition=new V((i==0?-.43f:.44f)+width*.24f*Sin(j*2),.018f+j*.001f,(i==0?.68f:1.48f)+width*.21f*Cos(j*2));
            spot.localScale=new V(width*(j==0?1:.62f),.002f,width*.73f);
        }
    }
    void SpillTick(float dt){
        spillTimer+=dt;
        if(spillTimer<12)return;
        spillTimer=0;
        bool changed=false;
        for(int i=0;i<2;i++)if(Dripping(i)){
            int slot=SpillSlot+i;
            Y.baySpills[slot]=Min(100,Y.baySpills[slot]+1);
            onLift.fluidDeficit+=1<<(7*i);
            changed=true;
        }
        if(changed){DrawSpills();SaveProgress(false);}
    }
    void AbsorbSpills(){
        Y.baySpills[SpillSlot]=Y.baySpills[SpillSlot+1]=0;
        DrawSpills();SaveProgress(false);
    }
    int reservoir=-1;
    static readonly string[] FluidNames={"Engine oil","Coolant","Brake fluid","Transmission oil"};
    int FluidLevel(int i)=>100-((onLift.fluidDeficit>>(i*7))&127);
    void ServiceFluid(int amount){
        int i=reservoir;
        if(i<0)return;
        if(amount>0&&((i==0&&onLift.Off(17))||(i==1&&onLift.Off(21)))){
            ShopNotice(i==0?"Fit the engine before filling.":"Fit the radiator before filling.");return;
        }
        int next=Clamp(FluidLevel(i)+amount,0,100);
        onLift.fluidDeficit=(onLift.fluidDeficit&~(127<<(7*i)))|((100-next)<<(7*i));
        SaveProgress(false);
    }
    bool FluidInput(){
        if(GameKeys.Down(KeyCode.I)){
            reservoir=(reservoir+2)%5-1;
            if(reservoir>=0){ReturnGear();Highlight(null);}
            notice=0;return true;
        }
        if(reservoir<0)return false;
        if(GameKeys.Down(KeyCode.Escape)){reservoir=-1;return true;}
        if(GameKeys.Down(KeyCode.Z))ServiceFluid(-10);
        if(GameKeys.Down(KeyCode.C))ServiceFluid(10);
        return true;
    }
    void DrawFluids(){
        if(reservoir<0){
            Block(990,307,425,46,Ink);
            TextAt(1002,310,405,onLift.fluidDeficit==0?"I   Fluid service":"I   Refill before driving",18,onLift.fluidDeficit==0?Fog:Orange);
            return;
        }
        Block(380,240,680,461,Ink);
        if(Btn(405,618,230,"Absorb spills",false,Y.baySpills[SpillSlot]+Y.baySpills[SpillSlot+1]>0))AbsorbSpills();
        TextAt(649,620,400,(Dripping(0)?"Oil leak   ":"")+(Dripping(1)?"Coolant leak":""),18,Orange);
        TextAt(405,252,640,"FLUID SERVICE    /    I   Next     Esc   Close",21,Orange);
        for(int i=0;i<4;i++){
            int y=320+i*54;
            TextAt(405,y,225,FluidNames[i],20,i==reservoir?Orange:Ivory);
            Block(635,y+14,295,13,Slate);
            Block(635,y+14,2.95f*FluidLevel(i),13,i==reservoir?Orange:Sea);
            TextAt(947,y,98,FluidLevel(i)+"%",18);
        }
        TextAt(405,552,630,"Z   Drain 10%      /      C   Fill 10%      /      Shop supplies",18,Sea);
    }
    void ShopNotice(string s){instruction=s;notice=Time.unscaledTime+2.7f;}
    bool WheelPart(int i)=>i<16;
    string PartLabel(int i){
        if(onLift.Type.m&&i<16)return (i%4==0?"Front ":"Rear ")+ServiceParts.Name[i].Split(' ').Last();
        return ServiceParts.Name[i];
    }
    string Blocked(int id,bool fit){
        if(onLift.glassPart==id)return "E   Resume glass replacement";
        if(onLift.toolJob!=0)return "Press F to resume your unfinished part.";
        if(id==17&&HoodInPlace)return "Remove the hood before moving the engine.";
        if(id==16&&fit&&rigged)return "Release the crane with L before fitting the hood.";
        if(id==17&&fit&&onLift.motorDepth>0)return "Rebuild the engine on the stand first. Press T.";
        if(jacking&&WheelPart(id)&&!OnSupports)return "J to full height, U for stands, N to settle.";
        if(id==17&&(!rigged||RigMoving))return "Press L to attach the engine crane first.";
        if(WheelPart(id)&&liftHeight<.62f)return "Click the green lift button to raise the vehicle first.";
        foreach(var a in assemblies){
            if(!fit&&!onLift.Off(a.id)&&(ServiceParts.NeedsOff(id)&(1<<a.id))!=0)return "Remove "+PartLabel(a.id)+" first.";
            if(fit&&onLift.Off(a.id)&&(ServiceParts.NeedsOff(a.id)&(1<<id))!=0)return "Install "+PartLabel(a.id)+" first.";
        }
        return null;
    }
    void RefreshParts(){
        PoseRig();
        foreach(var a in assemblies){
            SyncHardware(a);
            bool installed=!onLift.Off(a.id),show=a.id==ghost;
            a.renderer.gameObject.SetActive(installed||show);
            a.renderer.sharedMaterials=show?Enumerable.Repeat(outline,a.original.Length).ToArray():a.original;
        }
    }
    void CycleShelf(int direction){
        if(onLift.removed==0){ShopNotice("All parts are installed.");return;}
        int index=ghost;
        for(int k=0;k<ServiceParts.Name.Length;k++){
            index=(index+direction+ServiceParts.Name.Length)%ServiceParts.Name.Length;
            if((index!=17||rigged)&&onLift.Off(index)&&assemblies.Any(a=>a.id==index)){
                Highlight(null);ghost=index;RefreshParts();return;
            }
        }
    }
    void CloseShop(){HideSheet();gapMode=frameMode=false;
        ReleaseCord();airSocket=-1;
        FullBayCamera(false);
        studio.backgroundColor=studioBackdrop;RestoreBayScene();
        ReturnGear();gearRack.Clear();chores.Clear();hoverGear=null;focusPin=null;compressor.Stop();if(workshopAtlas)Destroy(workshopAtlas);
        SetCursorLocked(false);onLift=null;selected=pointed=null;assemblies.Clear();
        room.SetActive(false);Destroy(room);studio.enabled=false;studio.nearClipPlane=.3f;
        if(!practicing){Y.message="Workshop saved.";Changed();}
    }
    bool pitRun;
    float pitStart;
    void StartPit(){
        if(onLift.Incomplete||onLift.Type.m||ghost>=0){ShopNotice("Use a fully assembled four-wheel vehicle in removal mode.");return;}
        if(liftHeight<1.25f||liftGoal<1.25f){ShopNotice("Click the green lift button and wait for full lift height.");return;}
        var wheel=assemblies.FirstOrDefault(a=>a.id==0);
        if(wheel==null||Blocked(0,false)!=null){ShopNotice("Front wheel unavailable.");return;}
        pitStart=Time.unscaledTime;pitRun=true;SelectAssembly(wheel);
    }
    void PitNext(){
        if(onLift.Off(0)){
            ghost=0;RefreshParts();SelectAssembly(assemblies.First(a=>a.id==0));return;
        }
        pitRun=false;
        float time=Time.unscaledTime-pitStart;
        if(Y.bestPitTime<=0||time<Y.bestPitTime)Y.bestPitTime=time;
        bool paid=time<=60&&Y.lastPitDay!=Y.day+1;
        if(paid){Y.lastPitDay=Y.day+1;Data.money+=175;}
        ShopNotice("Pit stop "+time.ToString("F1")+"s   /   Best "+Y.bestPitTime.ToString("F1")+"s"+(paid?"   +$175":""));
        SaveProgress(false);
    }
    Transform paintBooth,sprayPistol,mist;
    bool spraying;
    static readonly int[] Mixes={0xd34226,0x146b73,0xf49425,0x274ca1,0x722748,0x18232c,0xe8e4d6,0x739143,0xaab6c4};
    int BoothColor=>onLift.paintMix==Mixes.Length&&onLift.paint>=0?onLift.paint:Mixes[onLift.paintMix%Mixes.Length];
    void DeployBooth(){
        if(paintBooth){paintBooth.gameObject.SetActive(true);return;}
        paintBooth=RigNode("Retractable spray curtains",room.transform);
        var boothShell=Fixture(paintBooth,"ScoutProp83",V.zero,0);
        for(int s=-1;s<=1;s+=2){
            if(!boothShell)for(int i=-11;i<=11;i++){
                float x=s*(4.24f+(i%2)*.046f);
                Piece(paintBooth,new V(x,1.95f,i*.53f),new V(.064f,3.9f,.54f),i%2==0?0xb5c2c5:0x95a5aa);
            }
            Piece(paintBooth,new V(s*4,3.4f,0),new V(.13f,.25f,11.9f),0xe4f7ff,true);
            Piece(paintBooth,new V(s*4,1.13f,0),new V(.13f,.07f,11.9f),0xff9023);
            Piece(paintBooth,new V(s*1.5f,.013f,0),new V(.38f,.016f,9),0x27363b);
            for(int j=-30;j<=30;j++)Piece(paintBooth,new V(s*1.5f,.024f,j*.145f),new V(.37f,.01f,.028f),0x89949a);
        }
        sprayPistol=RigNode("Gravity feed spray gun",bodyTool);
        if(!Fixture(sprayPistol,"ScoutProp91",new V(0,-.1f,-.18f),0)){
        Strut(sprayPistol,V.back*.115f,V.back*.24f,.038f,0x486776);
        Strut(sprayPistol,V.back*.21f,new V(.04f,-.115f,-.28f),.034f,0x252f35);
        AirShape(sprayPistol,PrimitiveType.Cylinder,new V(0,.067f,-.195f),new V(.073f,.055f,.073f),0xe3e6df);
        Piece(sprayPistol,new V(0,.129f,-.195f),new V(.079f,.011f,.079f),0x213039);
        }
        mist=RigNode("Paint fan",sprayPistol);
        for(int i=0;i<20;i++)Piece(mist,V.zero,V.one*.004f,0xc5ebf0,true);
    }
    // target panel, edge of that panel facing the fresh paint (-X,+X,-Y,+Y,-Z,+Z).
    static readonly int[][] Seams={
        new[]{3,5,5,4},new[]{4,5,6,4},new[]{5,1,6,0},
        new[]{0,4,8,0},new[]{1,4,8,1},new[]{0,5,2,0},new[]{1,5,2,1},
        new[]{5,5,6,5},new[]{3,4,4,4},new[]{0,3,1,3}
    };
    bool BlendPresent(int z){
        var part=assemblies.Find(a=>a.id==(z==2?16:22+z));
        if(z<3&&(part==null||onLift.Off(part.id)))return false;
        var mesh=z<3?part.hit.sharedMesh:frame.sharedMesh;
        return mesh.colors32.Any(c=>c.a==140+z);
    }
    void CycleBlend(){
        if(!spraying||onLift.coatStep!=0)return;
        int allowed=0;
        for(int i=0;i<2;i++)if(BlendPresent(Seams[Zone][2*i]))allowed|=1<<i;
        do{onLift.blendChoice=(onLift.blendChoice+1)&3;}while((onLift.blendChoice&allowed)!=onLift.blendChoice);
        if(allowed==0)metalHint="No adjoining panels installed.";
    }
    string BlendLabel(){
        var s=Seams[Zone];
        switch(onLift.blendChoice){
            case 1:return Zones[s[0]];
            case 2:return Zones[s[2]];
            case 3:return Zones[s[0]]+" + "+Zones[s[2]];
            default:return "Off";
        }
    }
    void FinishBlend(){
        var s=Seams[Zone];
        if(onLift.edgePaint!=null||onLift.blendChoice!=0){
            System.Array.Resize(ref onLift.edgePaint,Zones.Length*6);
            System.Array.Clear(onLift.edgePaint,Zone*6,6);
            for(int i=0;i<2;i++){
                int target=s[2*i];
                if((onLift.blendChoice&(1<<i))!=0&&BlendPresent(target))
                    onLift.edgePaint[target*6+s[2*i+1]]=BoothColor+1;
            }
        }
        onLift.blendChoice=0;
        // Rebuild only color buffers from the saved finish, avoiding cumulative tint on repeat coats.
        var parts=new Dictionary<int,Mesh>();
        var builder=new Coachwork(onLift,VehicleCatalog.Get(YardFleet.Class(onLift))){separated=parts,buildAttachments=true};
        var fresh=builder.Body();
        void CopyFinish(Mesh src,Mesh dst){
            if(dst.vertexCount==src.vertexCount)dst.colors32=src.colors32;
        }
        CopyFinish(fresh,frame.sharedMesh);Destroy(fresh);
        foreach(var pair in parts){
            var a=assemblies.Find(p=>p.id==pair.Key);
            if(a!=null&&(pair.Key==16||pair.Key==22||pair.Key==23))CopyFinish(pair.Value,a.hit.sharedMesh);
            Destroy(pair.Value);
        }
    }
    const int PreparedPanel=124;
    bool NeedsPrimer=>onLift.panelStep==PreparedPanel;
    void StartSpray(){
        if(!CompressorLive||!Connected){ShopNotice(ConnectHint);return;}
        if(onLift.toolJob!=0||(onLift.panelStep!=0&&!NeedsPrimer)||onLift.dentPulls>0||rigged||Suspended||liftHeight!=liftGoal){
            ShopNotice("Finish open work and release the crane first.");return;
        }
        if(Abs(studio.transform.position.x-room.transform.position.x)>3.85f){
            ShopNotice("Stand beside the vehicle before deploying curtains.");return;
        }
        ReturnGear();Highlight(null);ghost=-1;RefreshParts();
        if(!ChooseZone(0)){ShopNotice("Install the selected panel before painting.");return;}
        BuildMetalTools();DeployBooth();pulling=false;panelWork=spraying=true;metalPass=0;
        SetCursorLocked(false);metalHint=null;PaintSurface();
    }
    bool extractor;
    void ToggleExtractor(){extractor=!extractor;metalPass=0;ClickPawl(extractor?1.2f:.7f);}
    void SprayPass(bool correct,bool held,float dt){
        if(!extractor||onLift.coatStep>=48){
            mist.gameObject.SetActive(false);metalPass=0;
            if(!extractor)return;
            onLift.cureSeconds=Max(0,onLift.cureSeconds-dt);
            if(onLift.cureSeconds<=0)FinishCure();
            return;
        }
        bool active=correct&&held&&AirReady;
        mist.gameObject.SetActive(active);
        if(!active){metalPass=0;return;}
        for(int i=0;i<mist.childCount;i++){
            float u=Repeat(Time.unscaledTime*5+i*.23f,1);
            mist.GetChild(i).localPosition=new V(.053f*u*Sin(i*17),.046f*u*Cos(i*17),-.11f*(1-u));
        }
        psi=Max(0,psi-12*dt);metalPass+=dt;
        if(metalPass<.14f)return;
        metalPass=0;onLift.coatStep++;
        if(NeedsPrimer&&onLift.coatStep==16){
            onLift.rust=Max(0,onLift.rust-.1f);
            if(onLift.rust<.0001f)onLift.rust=0;
            onLift.panelStep=0;
            onLift.sheetMarks=onLift.sheetWidth=onLift.sheetHeight=onLift.sheetGauge=onLift.sheetCuts=0;
            ShopNotice("Primer sealed. Continue with base and clear coats.");
        }
        if(onLift.coatStep>=48){
            onLift.cureSeconds=12;
            mist.gameObject.SetActive(false);
        }
        PaintSurface();
        if(onLift.coatStep%16==0)SaveProgress(false);
    }
    void FinishCure(){
            System.Array.Resize(ref onLift.panelColors,Zones.Length);
            onLift.panelColors[Zone]=BoothColor+1;
            FinishBlend();
            onLift.coatStep=0;panelWork=false;FinishSurface();
            if(onLift.issues.Contains(6)&&!onLift.done.Contains(6))Y.Fix(Data,onLift,6,true);
            ShopNotice("Clear coat cured. "+Zones[Zone]+" saved.");
            SaveProgress(false);
    }
    void DrawSpray(){
        TextAt(30,16,470,Zones[Zone]+"    /    "+(onLift.coatStep<16?"PRIMER":onLift.coatStep<32?"BASE COAT":"CLEAR COAT"),20,Orange);
        Block(548,18,58,32,YardFleet.Tint(BoothColor));
        TextAt(625,16,475,"#"+BoothColor.ToString("X6")+"    /    "+onLift.coatStep+" of 48",20,Sea);
        TextAt(1120,16,290,"Air "+FloorToInt(psi)+" PSI",19,Fog);
        Block(0,68,30*onLift.coatStep,4,Sea);
        Block(22,136,518,44,Ink);
        TextAt(34,140,500,"Y   Exhaust fan   "+(extractor?"ON":"OFF")+(onLift.coatStep>=48?"    /    Cure "+CeilToInt(onLift.cureSeconds)+"s"+(extractor?"":" paused"):""),19,extractor?Sea:Orange);
        if(NeedsPrimer)TextAt(640,88,710,"Seal repaired metal   /   "+onLift.coatStep+" of 16 primer passes",18,Orange);
        Block(22,84,600,46,Ink);
        TextAt(34,89,580,(onLift.coatStep==0?"T   Blend into    /    ":"Blend locked    /    ")+BlendLabel(),18,Sea);
        TextAt(30,818,1350,!Connected?ConnectHint:psi<45?"Use the compressor switch":metalHint??"Move to the highlighted panel.",19,Sea);
        TextAt(30,855,1390,(onLift.coatStep>0?"Finish this panel":NeedsPrimer?"Repair panel locked":"N   Panel")+(onLift.coatStep==0?"    /    R   Color":"")+"    /    LMB   Spray    /    RMB   Cursor    /    WASD   Walk    /    F5   Save    /    F6 or Esc   Save and leave",17,Fog);
    }
    bool panelWork,heatLock,pulling;
    bool Dented=>onLift.issues.Contains(5)&&!onLift.done.Contains(5);
    Transform slideHammer,slideWeight,spreader;
    float struck;
    void PullDent(bool correct,bool click){
        slideWeight.localPosition=V.back*(.115f+.19f*Sin(PI*Clamp01((Time.unscaledTime-struck)*4)));
        if(!click||!correct)return;
        struck=Time.unscaledTime;ClickPawl(.64f);
        if(++onLift.dentPulls>=8){
            onLift.dentPulls=0;onLift.inspections|=1<<5;
            Y.Fix(Data,onLift,5,true);panelWork=false;
            ShopNotice("Dent pulled. Body damage repaired.");
        }
        SaveProgress(false);
    }
    float panelHeat,metalPass;
    Transform blastGun,blastStream;
    bool Blasting=>!pulling&&!spraying&&PanelPhase==0&&onLift.blastMedia>0;
    bool GlassBeads=>onLift.blastMedia==2;
    int BlastPressure=>GlassBeads?45:70;
    void CycleMedia(){
        if(pulling||spraying||PanelPhase!=0)return;
        onLift.blastMedia=(onLift.blastMedia+1)%3;
        metalPass=0;metalHint=null;
    }
    void BuildBlaster(){
        blastGun=RigNode("Media blaster",bodyTool);
        Strut(blastGun,V.back*.055f,V.back*.20f,.022f,0xaaa899);
        Strut(blastGun,V.back*.18f,V.back*.31f,.048f,0xd78323);
        Strut(blastGun,V.back*.27f,new V(.04f,-.15f,-.34f),.042f,0x212931);
        AirShape(blastGun,PrimitiveType.Cylinder,new V(0,.077f,-.24f),new V(.094f,.06f,.094f),0xb2bfc2);
        Piece(blastGun,new V(0,.142f,-.24f),new V(.10f,.014f,.10f),0x202733);
        blastStream=RigNode("Abrasive spray",blastGun);
        for(int i=0;i<22;i++)Piece(blastStream,V.zero,V.one*.006f,i%2==0?0xe4d4b3:0xb5aba3);
        blastGun.gameObject.SetActive(false);
    }
    void BlastEffect(bool firing){
        blastGun.gameObject.SetActive(Blasting);
        blastStream.gameObject.SetActive(firing);
        if(!firing)return;
        for(int i=0;i<blastStream.childCount;i++){
            float t=Repeat(Time.unscaledTime*7+i*.38197f,1);
            float width=t*(GlassBeads?.045f:.085f);
            blastStream.GetChild(i).localPosition=new V(Cos(i*2.4f)*width,Sin(i*2.4f)*width,-.055f*(1-t));
        }
    }
    int PanelPhase=>onLift.panelStep<16?0:onLift.panelStep<44?1:onLift.panelStep<48?2:onLift.panelStep<76?3:onLift.panelStep<92?4:onLift.panelStep<108?5:6;
    Vector2 PanelPoint(int step){
        if(step>=76)step=(step-76)%16;
        if(step<16){
            int row=step/4,col=step%4;
            return new Vector2(558+(row%2==0?col:3-col)*108,342+row*72);
        }
        if(step>=44&&step<48)return new Vector2((step==44||step==46)?510:930,step==44||step==47?298:598);
        int i=step>=48?step-48:step-16;
        if(i<8)return new Vector2(480+i*60,268);
        if(i<14)return new Vector2(960,268+(i-8)*60);
        if(i<22)return new Vector2(960-(i-14)*60,628);
        return new Vector2(480,628-(i-22)*60);
    }
    void OpenPanelWork(){
        if(NeedsPrimer){StartSpray();return;}
        if(onLift.coatStep>0){ShopNotice("F6   Finish the open paint job first.");return;}
        pulling=Dented&&onLift.panelStep==0;
        if(!pulling&&onLift.rust<=0&&onLift.panelStep==0){ShopNotice("No corrosion on this project.");return;}
        if(onLift.toolJob!=0||rigged||Suspended||liftHeight!=liftGoal){ShopNotice("Finish the active operation first.");return;}
        ReturnGear();Highlight(null);SetCursorLocked(false);
        ghost=-1;RefreshParts();
        if(!ChooseZone(0)){ShopNotice("Fit the missing panel or expose more metal first.");return;}
        BuildMetalTools();bodyTool.gameObject.SetActive(false);metalHint=null;
        panelWork=true;metalPass=0;PaintSurface();
    }
    // The cutout uses the same 8 x 6 grid as the panel shader.
    bool Fabricating=>panelWork&&!spraying&&!pulling&&onLift.panelStep==44&&onLift.sheetCuts<4;
    int OpeningWidth=>RoundToInt(unitSize*8000);
    int OpeningHeight=>RoundToInt(unitSize*6000);
    bool SheetFits=>Abs(onLift.sheetWidth-OpeningWidth)<=1&&Abs(onLift.sheetHeight-OpeningHeight)<=1;
    static readonly int[] SheetTargets={20,27,34,41};
    int SheetTarget=>onLift.sheetMarks<4?44+onLift.sheetMarks:SheetTargets[onLift.sheetCuts];
    string GaugeLabel=>onLift.sheetGauge==0?"1.0 mm":onLift.sheetGauge==1?"1.2 mm":"0.8 mm";
    Mesh sheetMesh;
    Transform sheetView;
    readonly Transform[] sheetTrim=new Transform[4];
    void HideSheet(){
        if(sheetView)Destroy(sheetView.gameObject);
        if(sheetMesh)Destroy(sheetMesh);
        sheetMesh=null;sheetView=null;
    }
    void UpdateSheet(){
        if(!panelWork||spraying||pulling||onLift.panelStep!=44||onLift.sheetMarks<4){
            HideSheet();return;
        }
        if(!sheetView){
            sheetView=RigNode("Formed steel patch",room.transform);
            for(int edge=0;edge<4;edge++){
                var trim=Piece(sheetView,V.zero,V.one,0x976238);
                sheetTrim[edge]=trim.transform;
                var collider=trim.GetComponent<Collider>();
                if(collider)collider.enabled=false;
            }
            sheetMesh=new Mesh{name="Patch blank"};
            sheetView.gameObject.AddComponent<MeshFilter>().sharedMesh=sheetMesh;
            sheetView.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat.Lit(new Color(.42f,.51f,.55f),.48f,.55f);
        }
        V horizontal=BumperPanel?V.right:V.forward,vertical=UpperPanel?V.right:V.up;
        // Leave a narrow strip of stock outside each uncut edge.
        for(int edge=0;edge<4;edge++){
            var trim=sheetTrim[edge];
            trim.gameObject.SetActive(edge>=onLift.sheetCuts);
            if(edge<onLift.sheetCuts)continue;
            bool across=edge%2==0;
            V axis=across?vertical:horizontal;
            float offset=(across?onLift.sheetHeight:onLift.sheetWidth)*.0005f+.006f;
            trim.position=WorkCenter+Outside*.065f+axis*offset*(edge<2?1:-1);
            trim.rotation=Quaternion.LookRotation(Outside,vertical);
            trim.localScale=new V(across?onLift.sheetWidth*.001f:.012f,across?.012f:onLift.sheetHeight*.001f,.001f);
        }
        var points=new V[25];
        var faces=new int[96];
        int k=0;
        for(int j=0;j<=4;j++)for(int i=0;i<=4;i++){
            int a=j*5+i;
            V p=WorkCenter+horizontal*((i-2)*onLift.sheetWidth*.00025f)+vertical*((j-2)*onLift.sheetHeight*.00025f);
            // Form each vertex to the measured body surface after the fourth shear.
            if(onLift.sheetCuts==4)p=(SkinPoint(p,out var sample)?sample.point:p)+Outside*.003f;
            else p+=Outside*.065f;
            points[a]=sheetView.InverseTransformPoint(p);
            if(i==4||j==4)continue;
            int b=a+1,c=a+5;
            if(V.Dot(V.Cross(horizontal,vertical),Outside)<0){b=a+5;c=a+1;}
            faces[k++]=a;faces[k++]=b;faces[k++]=c;
            faces[k++]=b;faces[k++]=a+6;faces[k++]=c;
        }
        sheetMesh.vertices=points;sheetMesh.triangles=faces;
        sheetMesh.RecalculateNormals();sheetMesh.RecalculateBounds();
    }
    void SizeSheet(int width,int height,bool gauge){
        if(!Fabricating||onLift.sheetMarks<4||onLift.sheetCuts!=0)return;
        onLift.sheetWidth=Clamp(onLift.sheetWidth+width*2,OpeningWidth-20,OpeningWidth+20);
        onLift.sheetHeight=Clamp(onLift.sheetHeight+height*2,OpeningHeight-20,OpeningHeight+20);
        if(gauge)onLift.sheetGauge=(onLift.sheetGauge+1)%3;
        metalPass=0;UpdateSheet();
    }
    Transform scrap;
    bool LooseScrap=>!onLift.scrapRemoved&&onLift.sheetMarks==0;
    void SheetRay(Ray ray,bool held,float dt){
        bool measure=onLift.sheetMarks<4;
        bool ready=measure||SheetFits;
        bodyTool.gameObject.SetActive(false);spatter.gameObject.SetActive(false);
        aimRing.gameObject.SetActive(ready);
        if(!ready){metalPass=0;return;}
        V point=LooseScrap?WorkCenter:WorkPoint(SheetTarget);
        if(measure&&SkinPoint(point,out var sample))point=sample.point;
        else if(!measure)point+=Outside*.065f;
        aimRing.position=point+Outside*.009f;
        aimRing.rotation=Quaternion.FromToRotation(V.left,Outside);
        aimRing.localScale=V.one*unitSize*.55f;
        if(LooseScrap){
            if(!scrap){
                scrap=Piece(room.transform,V.zero,V.one,0x934723).transform;
                var col=scrap.GetComponent<Collider>();
                if(col)col.enabled=false;
            }
            scrap.gameObject.SetActive(true);
            scrap.SetPositionAndRotation(point+Outside*(.004f+.15f*metalPass),Quaternion.LookRotation(Outside,UpperPanel?V.right:V.up));
            scrap.localScale=new V(OpeningWidth*.001f,OpeningHeight*.001f,.004f);
        }
        var plane=new Plane(Outside,point);
        if(!held||V.Dot(ray.origin-point,Outside)<=0||!plane.Raycast(ray,out float distance)||distance>2.25f||
            V.Distance(ray.GetPoint(distance),point)>unitSize*.76f||
            frame.Raycast(ray,out _,distance-.012f)){
            metalPass=0;return;
        }
        metalPass+=dt;
        if(LooseScrap){
            if(metalPass>=.45f){
                scrap.gameObject.SetActive(false);
                metalPass=0;onLift.scrapRemoved=true;ClickPawl(.7f);SaveProgress(false);
            }
            return;
        }
        if(metalPass<(measure?.12f:.24f))return;
        metalPass=0;ClickPawl(measure?1.4f:.65f);
        if(measure){
            if(++onLift.sheetMarks==4){
                onLift.sheetWidth=OpeningWidth+12;
                onLift.sheetHeight=OpeningHeight+8;
            }
        }else onLift.sheetCuts++;
        UpdateSheet();SaveProgress(false);
    }
    void DrawSheet(){
        var c=onLift;
        if(LooseScrap){TextAt(30,17,1200,"REMOVE CUTOUT   /   Hold LMB on the center ring to lift out the rusted steel",20,Orange);return;}
        bool measure=c.sheetMarks<4;
        TextAt(30,17,1200,"PATCH FABRICATION   /   "+Zones[Zone]+"   /   "+(measure?"Measure "+c.sheetMarks+" of 4":"Shear "+c.sheetCuts+" of 4"),20,Orange);
        if(!measure){
            Block(24,92,436,140,Ink);
            TextAt(38,100,404,"Opening   "+OpeningWidth+" x "+OpeningHeight+" mm",19,Sea);
            TextAt(38,139,404,"Blank   "+c.sheetWidth+" x "+c.sheetHeight+" mm    /    "+GaugeLabel,18,SheetFits?Sea:Orange);
            TextAt(38,180,404,c.sheetCuts>0?"Dimensions locked":SheetFits?"Ready to shear":"Match both dimensions to begin",17,Fog);
            TextAt(38,236,530,"Thicker sheets heat up more slowly during welding.",16,Sea);
        }
        TextAt(30,815,1370,measure?"Hold LMB on the four amber marks to measure the opening.":c.sheetCuts>0?"Hold LMB at each edge to cut and form the patch.": "Left / right   Width     Up / down   Height     T   Thickness     Hold LMB on rings to shear",19,Sea);
        TextAt(30,853,1370,"WASD   Walk    /    F5   Save    /    B or Esc   Save and leave",18,Fog);
    }
    void TracePanel(Vector2 point,bool held,float dt){
        if(Fabricating)return;
        int phase=PanelPhase;
        if(panelHeat>=1)heatLock=true;else if(panelHeat<.55f)heatLock=false;
        if(!held||Vector2.Distance(point,PanelPoint(onLift.panelStep))>36||heatLock){
            panelHeat=Max(0,panelHeat-dt*.58f);metalPass=0;return;
        }
        if(phase==3&&!MigLive){metalPass=0;return;}
        if((phase<2||phase>=5)&&!AirReady){metalPass=0;return;}
        if(Blasting&&psi<BlastPressure){metalPass=0;return;}
        if(phase<2||phase>=5)psi=Max(0,psi-(Blasting?(GlassBeads?9:27):phase==6?8:13)*dt);
        metalPass+=dt;
        float dwell=Blasting?(GlassBeads?.18f:.08f):phase==2?.24f:phase==4?.20f:phase==6?.16f:.115f;
        if(metalPass<dwell)return;
        metalPass=0;onLift.panelStep++;
        if(onLift.panelStep==44)onLift.scrapRemoved=false;
        if(phase==3)panelHeat+=onLift.sheetGauge==1?.11f:onLift.sheetGauge==2?.16f:.13f;
        ClickPawl(phase==3?1.4f:.77f);
        if(NeedsPrimer){
            panelWork=false;panelHeat=0;
            ShopNotice("Fine sanding complete. Connect air and press F6 to seal "+Zones[Zone]+" with primer.");
        }
        if(!panelWork||phase!=PanelPhase)SaveProgress(false);
    }
    MeshCollider skin;
    MaterialPropertyBlock patina;
    V patchOrigin;
    float unitSize;
    Transform aimRing,bodyTool,abrasive,torchTip,clampTool,spatter;
    Transform[] clips=new Transform[4];
    string metalHint;
    V WorkCenter=>lifted.transform.TransformPoint(patchOrigin);
    V WorkPoint(int index){
        var uv=PanelPoint(index);
        return WorkCenter+((BumperPanel?V.right:V.forward)*(uv.x-720)+(UpperPanel?V.right:V.up)*(448-uv.y))*(unitSize/60);
    }
    bool SkinPoint(V target,out RaycastHit hit){
        return skin.Raycast(new Ray(target+Outside*4,-Outside),out hit,4.6f);
    }
    static readonly string[] Zones={"Left door","Right door","Hood","Left rear quarter","Right rear quarter","Left front fender","Right front fender","Front bumper","Rear bumper","Roof"};
    int Zone=>Clamp(onLift.panelZone,0,Zones.Length-1);
    bool UpperPanel=>Zone==2||Zone==9;
    bool BumperPanel=>Zone==7||Zone==8;
    V Outside=>BumperPanel?(Zone==7?V.forward:V.back):UpperPanel?V.up:Zone==1||Zone==4||Zone==6?V.right:V.left;
    bool ChooseZone(int direction){
        int previous=Zone;
        for(int j=0;j<Zones.Length;j++){
            onLift.panelZone=(previous+direction+j)%Zones.Length;
            if(FindPanel())return true;
            if(onLift.panelStep!=0||onLift.coatStep!=0)break;
        }
        onLift.panelZone=previous;return false;
    }
    bool FindPanel(){
        Physics.SyncTransforms();
        var door=assemblies.Find(a=>a.id==(Zone==2?16:22+Zone));
        if(Zone<3&&door==null)return false;
        if(Zone>=3)door=null;
        skin=door!=null?door.hit:frame;
        if(!skin.gameObject.activeInHierarchy)return false;
        var box=skin.bounds;
        // Fenders share the chassis mesh. Only accept a patch entirely inside the selected color mask.
        var triangles=Zone>=5?skin.sharedMesh.triangles:null;
        var colors=Zone>=5?skin.sharedMesh.colors32:null;
        if(BumperPanel||Zone==9){
            var verts=skin.sharedMesh.vertices;bool found=false;
            for(int j=0;j<colors.Length;j++)if(colors[j].a==140+Zone){
                var pt=skin.transform.TransformPoint(verts[j]);
                if(!found){box=new Bounds(pt,V.zero);found=true;}else box.Encapsulate(pt);
            }
            if(!found)return false;
        }
        bool Matches(RaycastHit h)=>triangles==null||(h.triangleIndex>=0&&h.triangleIndex*3<triangles.Length&&colors[triangles[h.triangleIndex*3]].a==140+Zone);
        foreach(float size in new[]{.053f,.037f,.022f,.012f})
        foreach(float level in new[]{.5f,.36f,.48f,.25f,.61f,.72f})
        foreach(float along in new[]{.5f,.35f,.65f,.22f,.78f}){
            var center=box.min+V.Scale(box.size,new V(Zone==2?level:.5f,level,Zone>=5?.657f+.323f*along:Zone>=3?.035f+.20f*along:along));
            if(Zone==9)center=box.min+V.Scale(box.size,new V(level,.5f,along));
            if(BumperPanel)center=box.min+V.Scale(box.size,new V(along,level,.5f));
            if(!SkinPoint(center,out var sample)||!Matches(sample)||V.Dot(sample.normal,Outside)<.42f)continue;
            patchOrigin=lifted.transform.InverseTransformPoint(sample.point);unitSize=size;
            bool valid=true;
            for(int i=0;i<48;i++){
                if(!SkinPoint(WorkPoint(i),out var h)||!Matches(h)||Abs(V.Dot(h.point-sample.point,Outside))>.115f||V.Dot(h.normal,Outside)<.25f){valid=false;break;}
            }
            if(valid)return true;
        }
        return false;
    }
    void FinishSurface(){
        HideSheet();
        if(scrap)scrap.gameObject.SetActive(false);
        panelSaveUntil=0;
        extractor=false;
        if(paintBooth)paintBooth.gameObject.SetActive(false);spraying=false;
        if(!skin)return;
        skin.GetComponent<Renderer>().SetPropertyBlock(null);
        aimRing.gameObject.SetActive(false);bodyTool.gameObject.SetActive(false);
        spatter.gameObject.SetActive(false);
        foreach(var t in clips)t.gameObject.SetActive(false);
        skin=null;SetCursorLocked(false);
    }
    void BuildMetalTools(){
        if(aimRing)return;
        var root=room.transform;
        aimRing=RigNode("Seam guide",root);
        for(int i=0;i<12;i++){
            float a=i*PI/6;
            var t=Piece(aimRing,new V(0,Cos(a),Sin(a)),new V(.1f,.14f,.43f),0xffaf25,true);
            t.transform.localRotation=Quaternion.Euler(i*30,0,0);
        }
        bodyTool=RigNode("Sheet metal tools",root);
        BuildBlaster();
        abrasive=RigNode("Pneumatic grinder",bodyTool);
        AirShape(abrasive,PrimitiveType.Cylinder,new V(0,0,-.014f),new V(.104f,.007f,.104f),0x393b3c).localRotation=Quaternion.Euler(90,0,0);
        if(!Fixture(abrasive,"ScoutProp85",new V(.02f,-.107f,-.175f),0)){
        Strut(abrasive,new V(0,0,-.02f),new V(0,0,-.098f),.043f,0xb5b9b9);
        Strut(abrasive,new V(0,0,-.077f),new V(.18f,-.07f,-.19f),.061f,0xc84b19);
        Strut(abrasive,new V(.16f,-.06f,-.18f),new V(.26f,-.12f,-.28f),.043f,0x212528);
        }
        torchTip=RigNode("MIG torch",bodyTool);
        Strut(torchTip,V.zero,new V(0,0,-.054f),.017f,0xe6a86d);
        Strut(torchTip,new V(0,0,-.054f),new V(.09f,-.02f,-.12f),.014f,0x91989a);
        Strut(torchTip,new V(.09f,-.02f,-.12f),new V(.13f,-.15f,-.21f),.041f,0x16628c);
        clampTool=RigNode("Panel clamp",bodyTool);
        Strut(clampTool,V.zero,new V(.02f,0,-.1f),.026f,0xbac3ca);
        Strut(clampTool,new V(.02f,0,-.1f),new V(.13f,-.03f,-.18f),.03f,0xb6301d);
        spatter=RigNode("Metal sparks",root);
        for(int i=0;i<14;i++)Piece(spatter,V.zero,new V(.002f,.002f,.018f),i%3==0?0xdafaff:0xffac36,true);
        for(int i=0;i<4;i++)clips[i]=Piece(root,V.zero,new V(.024f,.022f,.039f),0xe47025).transform;
        spreader=RigNode("Filler spreader",bodyTool);
        Piece(spreader,new V(.02f,0,-.008f),new V(.098f,.059f,.006f),0xe9c280);
        Strut(spreader,new V(.05f,0,-.015f),new V(.18f,-.07f,-.105f),.034f,0x363b3d);
        slideHammer=RigNode("Slide hammer",bodyTool);
        Strut(slideHammer,V.zero,V.back*.39f,.017f,0x9aa7af);
        Strut(slideHammer,V.back*.385f-V.right*.065f,V.back*.385f+V.right*.065f,.032f,0x1b232b);
        slideWeight=AirShape(slideHammer,PrimitiveType.Cylinder,V.back*.115f,new V(.057f,.06f,.057f),0xf29123);
        slideWeight.localRotation=Quaternion.Euler(90,0,0);
        Strut(slideHammer,V.zero,V.back*.023f,.049f,0x394657);
        patina=new MaterialPropertyBlock();
    }
    void PaintSurface(){
        UpdateSheet();
        patina.SetFloat("_PaintZone",spraying?140+Zone:0);
        patina.SetFloat("_CoatStep",onLift.coatStep);patina.SetColor("_PaintMix",YardFleet.Tint(BoothColor));
        patina.SetVector("_Panel",new Vector4(WorkCenter.x,WorkCenter.y,WorkCenter.z,unitSize));
        patina.SetVector("_DentAxis",Outside);patina.SetFloat("_Dent",pulling?1-onLift.dentPulls/8f:0);
        patina.SetFloat("_Top",BumperPanel?2:UpperPanel?1:0);patina.SetFloat("_Step",onLift.panelStep);
        skin.GetComponent<Renderer>().SetPropertyBlock(patina);
        for(int i=0;i<4;i++){
            bool show=onLift.panelStep<76&&onLift.panelStep>44+i&&SkinPoint(WorkPoint(44+i),out _);
            clips[i].gameObject.SetActive(show);
            if(show&&SkinPoint(WorkPoint(44+i),out var pos))clips[i].position=pos.point+Outside*.012f;
        }
    }
    void WorkRay(Ray ray,bool held,float dt){
        if(Fabricating){SheetRay(ray,held,dt);return;}
        int n=spraying?onLift.coatStep%16:pulling?new[]{5,6,10,9,4,7,11,8}[onLift.dentPulls]:onLift.panelStep;
        SkinPoint(WorkPoint(n),out var guide);
        aimRing.gameObject.SetActive(true);aimRing.rotation=Quaternion.FromToRotation(V.left,Outside);aimRing.position=guide.point+Outside*.009f;
        aimRing.localScale=V.one*unitSize*.55f;
        float range=V.Distance(ray.origin,guide.point);
        bool hit=skin.Raycast(ray,out var contact,2.25f)&&V.Dot(contact.normal,Outside)>.2f&&V.Dot(ray.origin-WorkCenter,Outside)>0;
        if(hit&&frame!=skin&&frame.Raycast(ray,out var obstacle,contact.distance-.006f))hit=false;
        bool correct=hit&&V.Distance(contact.point,guide.point)<unitSize*(Blasting&&!GlassBeads?1.12f:.76f);
        BlastEffect(Blasting&&correct&&held&&AirReady&&psi>=BlastPressure);
        bodyTool.gameObject.SetActive(hit);
        if(hit)bodyTool.SetPositionAndRotation(contact.point+contact.normal*.005f,Quaternion.LookRotation(-contact.normal,V.up));
        slideHammer.gameObject.SetActive(pulling);spreader.gameObject.SetActive(!pulling&&PanelPhase==4);
        if(sprayPistol)sprayPistol.gameObject.SetActive(spraying);
        if(spraying){
            abrasive.gameObject.SetActive(false);torchTip.gameObject.SetActive(false);clampTool.gameObject.SetActive(false);
            spatter.gameObject.SetActive(false);
            metalHint=range>2.25f?"Walk closer to "+Zones[Zone]:"Hold left mouse on the amber ring. Follow each pass.";
            if(!extractor||onLift.coatStep>=48){
                aimRing.gameObject.SetActive(false);bodyTool.gameObject.SetActive(false);
                metalHint=!extractor?"Y   Start extraction to enable spraying and curing":"Leave the fan running until clear coat cures.";
            }
            SprayPass(correct,held,dt);return;
        }
        if(pulling){
            abrasive.gameObject.SetActive(false);torchTip.gameObject.SetActive(false);clampTool.gameObject.SetActive(false);
            spatter.gameObject.SetActive(false);
            metalHint="Click the ring for each slide hammer pull.";
            PullDent(correct,held&&Input.GetMouseButtonDown(0));
            if(panelWork)PaintSurface();else FinishSurface();
            return;
        }
        abrasive.gameObject.SetActive(!Blasting&&(PanelPhase<2||PanelPhase>=5));torchTip.gameObject.SetActive(PanelPhase==3);clampTool.gameObject.SetActive(PanelPhase==2);
        bool cutting=!Blasting&&held&&correct&&!heatLock&&PanelPhase<4&&PanelPhase!=2&&(PanelPhase==3?MigLive:AirReady);
        spatter.gameObject.SetActive(cutting);
        if(cutting){
            spatter.position=contact.point;
            for(int i=0;i<spatter.childCount;i++){
                var s=spatter.GetChild(i);
                float u=Repeat(Time.unscaledTime*5+i*.367f,1);
                var v=new V(-.18f,Cos(i*9)*.19f-u*.19f,Sin(i*7)*.28f);
                s.localPosition=v*u;s.rotation=Quaternion.LookRotation(v);
            }
        }
        metalHint=range>2.25f||V.Dot(ray.origin-WorkCenter,Outside)<=0?"Move closer to "+Zones[Zone]+" (within 2.25 m)":heatLock?"Let the weld cool":(PanelPhase<2||PanelPhase>=5)&&psi<45?"Low pressure. Use the compressor switch.":"Hold LMB on the amber ring and follow it along the panel";
        if(Blasting&&range<=2.25f)metalHint=psi<BlastPressure?"Requires "+BlastPressure+" PSI. Let the compressor recharge.":"Hold LMB and sweep the amber targets. T changes media.";
        if(PanelPhase>=4&&range<=2.25f&&(PanelPhase==4||AirReady))
            metalHint=PanelPhase==4?"Spread filler over the weld. Hold LMB on each ring.":PanelPhase==5?"Level the filler with 80 grit. Follow the guide.":"Feather the edges with 180 grit before primer.";
        TracePanel(PanelPoint(n),held&&correct,dt);
        if(Zone==9&&ray.origin.y<=WorkCenter.y+.15f)metalHint="Hold Shift to reach above the roof.";
        if(!panelWork)FinishSurface();else if(n!=onLift.panelStep)PaintSurface();
    }
    string panelSaveMessage;
    float panelSaveUntil;
    void SavePanelCheckpoint(){
        SyncPoseToData();
        bool ok=SaveSystem.Save(Data);
        int step=spraying?onLift.coatStep:pulling?onLift.dentPulls:onLift.panelStep;
        panelSaveMessage=ok?Zones[Zone]+" saved   /   "+step+(spraying?" of 48":pulling?" of 8":" of "+PreparedPanel):"Save failed. Try F5 again.";
        panelSaveUntil=Time.unscaledTime+2.5f;
    }
    void NextWorkPanel(){
        bool wasSpraying=spraying, fanRunning=extractor;
        onLift.blendChoice=0;
        FinishSurface();
        if(!ChooseZone(1)){panelWork=false;return;}
        if(wasSpraying){
            spraying=true;
            DeployBooth();
            extractor=fanRunning;
        }
        metalPass=0;
        metalHint=null;
        PaintSurface();
    }
    bool PanelControls(){
        if(panelWork){
            if(GameKeys.Down(KeyCode.F5)){SavePanelCheckpoint();return true;}
            if(Fabricating){
                int x=(GameKeys.Down(KeyCode.RightArrow)?1:0)-(GameKeys.Down(KeyCode.LeftArrow)?1:0);
                int y=(GameKeys.Down(KeyCode.UpArrow)?1:0)-(GameKeys.Down(KeyCode.DownArrow)?1:0);
                bool gauge=GameKeys.Down(KeyCode.T);
                if(x!=0||y!=0||gauge){SizeSheet(x,y,gauge);return true;}
            }else if(GameKeys.Down(KeyCode.T)){if(spraying)CycleBlend();else CycleMedia();return true;}
            if(spraying&&GameKeys.Down(KeyCode.Y)){ToggleExtractor();return true;}
            if(spraying&&onLift.coatStep==0&&GameKeys.Down(KeyCode.R)){
                onLift.paintMix=(onLift.paintMix+1)%(Mixes.Length+(onLift.paint>=0?1:0));metalPass=0;PaintSurface();return true;
            }
            if(GameKeys.Down(KeyCode.N)&&onLift.panelStep==0&&onLift.dentPulls==0&&onLift.coatStep==0){
                NextWorkPanel();return true;
            }
            if(GameKeys.Down(KeyCode.Escape)||GameKeys.Down(KeyCode.B)||GameKeys.Down(KeyCode.F6)){
                panelWork=false;FinishSurface();SaveProgress(false);return true;
            }
            return false;
        }
        if(GameKeys.Down(KeyCode.F6)){StartSpray();return true;}
        if(!GameKeys.Down(KeyCode.B))return false;
        OpenPanelWork();return true;
    }
    void DrawPatch(){
        if(Fabricating){DrawSheet();return;}
        string title=pulling?"SLIDE HAMMER":Blasting?(GlassBeads?"GLASS BEADS":"SAND BLASTER"):PanelPhase==0?"AIR GRINDER":PanelPhase==1?"CUT-OFF WHEEL":PanelPhase==2?"CLAMP STEEL":PanelPhase==3?"MIG WELDER":PanelPhase==4?"BODY FILLER":PanelPhase==5?"80 GRIT SANDER":"180 GRIT SANDER";
        TextAt(30,17,455,title+"  /  "+Zones[Zone],19,Orange);
        TextAt(500,17,505,pulling?"Pulls   "+onLift.dentPulls+" / 8":"Rust "+RoundToInt(onLift.rust*100)+"%    /    "+onLift.panelStep+" of "+PreparedPanel,19,Sea);
        TextAt(1060,17,355,PanelPhase==3?"Heat "+FloorToInt(Clamp01(panelHeat)*100)+"%":"Air "+FloorToInt(psi)+" PSI",19,Fog);
        Block(0,68,1440*(pulling?onLift.dentPulls/8f:(float)onLift.panelStep/PreparedPanel),4,Sea);
        TextAt(30,815,1340,!pulling&&PanelPhase==3&&!MigLive?"Esc to leave. "+NeedMigPower:!pulling&&(PanelPhase<2||PanelPhase>=5)&&(!Connected||!CompressorLive)?ConnectHint:metalHint??"Find the amber ring on the left side.",20,Sea);
        TextAt(30,853,1370,(!pulling&&PanelPhase==0?"T   Grinder / sand / glass beads     ":"")+"N   Panel   /   WASD   Walk   /   RMB   Cursor   /   Ctrl   Crouch   /   F5   Save   /   B or Esc   Leave",18,Fog);
    }
    int redLead=1,blackLead;
    bool meterLoad;
    static readonly string[] Posts={"Ground","Battery +","Alternator","Fuse feed"};
    float PostVoltage(int post){
        if(post==0)return 0;
        bool running=meterLoad&&!onLift.Off(29);
        bool weak=running&&StressFailure(3);
        float battery=!running?12.6f:weak?11.7f:14.2f;
        if(post==2)return running?battery+.1f:12.6f;
        return post==3?battery-(running?.15f:.02f):battery;
    }
    float ProbeVoltage()=>PostVoltage(redLead)-PostVoltage(blackLead);
    static readonly string[] FaultCodes={"P0562   System voltage low","P0300   Misfire detected","P0217   Engine overheated"};
    static readonly int[] CodeFaults={3,4,12};
    int ActiveCodes(){
        int mask=onLift.EngineDead?1<<4:0;
        foreach(int id in CodeFaults)if(StressFailure(id))mask|=1<<id;
        return mask;
    }
    string scannerResult;
    void ScanCodes(bool clear){
        if(onLift.Off(20)||onLift.Off(17))return;
        int active=ActiveCodes();
        bool resolved=(onLift.storedCodes&~active)!=0;
        onLift.storedCodes=clear?active:onLift.storedCodes|active;
        scannerResult=clear?(resolved?"Resolved codes cleared.":"No resolved codes to clear."):
            active==0?"Scan complete. No active faults.":"Scan complete. Active faults found.";
        foreach(int id in CodeFaults)if((active&(1<<id))!=0)Diagnose(onLift,id);
        SaveProgress(false);
    }
    int leakCylinder;
    int LossPercent(int i,bool bad)=>bad?36+(onLift.uid&7):4+((onLift.uid&7)+i)%6;
    void TestLeak(int i){
        if(i<0||i>=Cylinders||TestBlock()!=null||!AirReady||psi<80)return;
        psi-=8;
        int bit=1<<i;
        onLift.leakTested|=bit;
        if(FaultPresent(4)&&i==(onLift.uid&0x7fffffff)%Cylinders){
            onLift.leakFailed|=bit;Diagnose(onLift,4);
        }else onLift.leakFailed&=~bit;
        SaveProgress(false);PlayShopSound();
    }
    void DrawLeak(){
        leakCylinder=Clamp(leakCylinder,0,Cylinders-1);
        for(int i=0;i<Cylinders;i++){
            float x=304+i*104;
            if(Btn(x,310,96,"#"+(i+1),leakCylinder==i))leakCylinder=i;
            bool bad=(onLift.leakFailed&(1<<i))!=0;
            TextAt(x+3,375,94,(onLift.leakTested&(1<<i))==0?"--":LossPercent(i,bad)+"%",21,bad?Orange:Sea);
        }
        if(Btn(304,447,255,"Pressurize #"+(leakCylinder+1),true,TestBlock()==null&&AirReady&&psi>=80))TestLeak(leakCylinder);
        TextAt(584,449,554,TestBlock()??(!AirReady?"Connect shop air":"Supply "+FloorToInt(psi)+" PSI   /   80 required"),18);
        TextAt(304,532,820,"Saved air loss by cylinder    /    Target under 10%. Retest after repair.",19);
        TextAt(304,598,820,"Compare high loss with the low cylinder in Compression.",18,Fog);
    }
    void DrawScanner(){
        bool linked=!onLift.Off(20)&&!onLift.Off(17);
        if(Btn(304,314,260,"Read codes",false,linked))ScanCodes(false);
        if(Btn(576,314,260,"Clear resolved",false,linked))ScanCodes(true);
        if(!linked){TextAt(304,407,835,"No connection. Fit engine and battery.",20,Orange);return;}
        int active=ActiveCodes(),row=0;
        for(int i=0;i<CodeFaults.Length;i++){
            int bit=1<<CodeFaults[i];
            if((onLift.storedCodes&bit)==0)continue;
            bool live=(active&bit)!=0;
            TextAt(304,402+54*row++,820,FaultCodes[i]+(live?"     /     ACTIVE":"     /     HISTORY"),20,live?Orange:Sea);
        }
        if(row==0&&scannerResult==null)TextAt(304,402,820,"No stored codes. Read codes to check for current faults.",19);
        if(scannerResult!=null)TextAt(304,402+54*row,820,scannerResult,19,Sea);
        TextAt(304,605,840,"Run Charging or Cooling first to expose intermittent faults.",18,Fog);
        TextAt(304,647,840,"Clearing history does not repair a fault or complete a retest.",18,Fog);
    }
    void DrawProbes(){
        for(int lead=0;lead<2;lead++){
            float y=317+lead*65;
            TextAt(304,y,120,lead==0?"RED +":"BLACK -",20,lead==0?Orange:Ivory);
            for(int k=0;k<4;k++)if(Btn(430+174*k,y,168,Posts[k],(lead==0?redLead:blackLead)==k)){
                if(lead==0)redLead=k;else blackLead=k;
            }
        }
        if(Btn(304,462,230,meterLoad?"Load ON":"Load OFF",meterLoad)){
            meterLoad=!meterLoad;
            if(meterLoad&&TestBlock()==null&&!onLift.Off(29)){
                if(StressFailure(3))Diagnose(onLift,3);
                else onLift.baseline|=1<<3;
                SaveProgress(false);
            }
        }
        TextAt(567,462,560,TestBlock()??(meterLoad&&onLift.Off(29)?"Alternator missing":ProbeVoltage().ToString("+0.00;-0.00;0.00")+" V DC"),24,Sea);
        TextAt(304,550,837,"Compare battery + to ground. Target 13 V or more with load on.",19);
        TextAt(304,613,837,"Repeat under load for intermittent faults. Verify repairs in Charging.",18,Fog);
    }
    bool testKit;
    int testMode;
    float meterTime;
    static readonly int[] Circuits={4,3,12};
    static readonly string[] MeterNames={"Compression","Charging","Cooling"};
    static readonly string[] MeterActions={"Crank engine","Load alternator","Pump and hold"};
    bool FaultPresent(int id)=>onLift.issues.Contains(id)&&!onLift.done.Contains(id);
    int Cylinders=>onLift.Type.m?2:onLift.engine>=2?8:4;
    string TestBlock(){
        if(onLift.EngineDead)return "Engine failure. Inspect internals on the stand.";
        if(onLift.toolJob!=0||onLift.Off(17)||onLift.Off(20))return "Fit engine and battery and finish fasteners.";
        if(testMode==2&&onLift.Off(21))return "Install the radiator first.";
        if(testMode==1&&onLift.Off(29))return "Install the alternator first.";
        return null;
    }
    bool StressFailure(int i)=>FaultPresent(i)&&(!onLift.Intermittent(i)||(onLift.baseline&(1<<i))!=0);
    void MeterTick(bool held,float seconds){
        if(!held||TestBlock()!=null){meterTime=0;return;}
        if(meterTime>=1)return;
        meterTime=Mathf.Min(1,meterTime+seconds/(testMode==0?Cylinders*.52f:2.2f));
        if(meterTime<1)return;
        int fault=Circuits[testMode],bit=1<<fault;
        onLift.meterChecks|=bit;
        if(StressFailure(fault)){onLift.meterFailed|=bit;Diagnose(onLift,fault);}
        else if(onLift.Intermittent(fault)){
            onLift.meterFailed&=~bit;
            onLift.baseline|=bit;
            if(onLift.done.Contains(fault))onLift.verified|=bit;
        }
        else onLift.meterFailed&=~bit;
        SaveProgress(false);PlayShopSound();
    }
    bool MeterControls(){
        if(!testKit){
            if(!GameKeys.Down(KeyCode.F7))return false;
            ReturnGear();Highlight(null);SetCursorLocked(false);testKit=true;meterTime=0;testMode=0;meterLoad=false;scannerResult=null;
        }else if(GameKeys.Down(KeyCode.Escape)||GameKeys.Down(KeyCode.F7)){
            testKit=false;return true;
        }
        if(testMode>=3)return true;
        MeterTick(GameKeys.Held(KeyCode.Space),Time.unscaledDeltaTime);return true;
    }
    float Reading(int cylinder,bool bad){
        int seed=onLift.uid&0x7fffffff;
        if(testMode==0)return bad&&cylinder==seed%Cylinders?84+seed%8:168+(seed%9+cylinder*5)%11;
        if(testMode==1)return bad?11.7f:14.2f;
        return bad?6:15;
    }
    void DrawMeter(){
        Block(266,144,908,652,Ink);
        if(Btn(302,721,271,"Multimeter",testMode==3)){scannerResult=null;testMode=3;}
        TextAt(304,171,820,"DIAGNOSTIC KIT    /    "+onLift.Name,23,Orange);
        for(int i=0;i<3;i++)if(Btn(302+i*282,231,271,MeterNames[i],i==testMode)){
            scannerResult=null;testMode=i;meterTime=0;GUIUtility.ExitGUI();
        }
        if(Btn(584,721,271,"OBD-II",testMode==4))testMode=4;
        if(Btn(866,721,271,"Leak-down",testMode==5))testMode=5;
        if(testMode==5){DrawLeak();return;}
        if(testMode==4){DrawScanner();return;}
        if(testMode==3){DrawProbes();return;}
        int bit=1<<Circuits[testMode];
        bool saved=(onLift.meterChecks&bit)!=0,live=meterTime>0&&meterTime<1;
        bool bad=live?StressFailure(Circuits[testMode]):(onLift.meterFailed&bit)!=0;
        int n=testMode==0?Cylinders:1;
        for(int j=0;j<n;j++){
            float w=832f/n,x=304+j*w;
            float sample=Clamp01(meterTime*n-j);
            float value=Reading(j,bad);
            if(live)value=testMode==2?Lerp(15,value,sample):value*sample;
            bool low=testMode==0?value<140:testMode==1?value<13:value<13;
            Color hue=low?Orange:Sea;
            float fraction=value/(testMode==0?200:18);
            Block(x,310,w-9,115,Slate);
            if(live||saved)Block(x,425-115*fraction,w-9,115*fraction,hue);
            TextAt(x+7,432,w-9,(n>1?"#"+(j+1)+"   ":"")+(!saved&&!live?"--":value.ToString(testMode==0?"F0":"F1")),18,Ivory);
        }
        TextAt(304,484,845,testMode==0?"Compression    /    target 140+ PSI per cylinder":testMode==1?"Charging voltage    /    target 13+ V under load":"Pressure retention    /    target 13+ PSI after hold",19,Fog);
        string result=live?"Measuring...":!saved?"Untested":bad?"Last test failed    /    "+Observations[Circuits[testMode]]:"Last test passed";
        int circuit=Circuits[testMode];
        bool repeat=onLift.Intermittent(circuit);
        if(repeat&&!live)result=TestStep(onLift,circuit);
        TextAt(304,536,840,TestBlock()??result,22,bad?Orange:Sea);
        string action=repeat?((onLift.baseline&bit)==0?"Baseline":testMode==1?"Full electrical load":"Hot pressure hold"):MeterActions[testMode];
        Block(304,602,823,7,Slate);Block(304,602,meterTime*823,7,Sea);
        TextAt(304,639,845,"Hold Space   "+action+"     /     Release to reset    /    F7   Close",18,Ivory);
    }
    bool gapMode;
    int gapPanel;
    static readonly int[] GapIds={22,23,16};
    bool CanFit(int i)=>!onLift.Off(GapIds[i])&&assemblies.Any(a=>a.id==GapIds[i]);
    void OpenGaps(){
        if(onLift.Type.c||onLift.Type.m||rigged||jacking||onLift.toolJob!=0||liftGoal!=liftHeight||ghost>=0){
            ShopNotice("Use a stationary car or truck and finish active work first.");return;
        }
        gapPanel=System.Array.FindIndex(GapIds,id=>!onLift.Off(id)&&assemblies.Any(a=>a.id==id));
        if(gapPanel<0){ShopNotice("Install a door or hood first.");return;}
        ReturnGear();Highlight(null);SetCursorLocked(false);gapMode=true;
    }
    void ShiftPanel(int step){
        if(!gapMode||!CanFit(gapPanel)||onLift.railMm.Any(x=>Abs(x)>2))return;
        int old=onLift.fitMm[gapPanel];
        int next=Clamp(old+step,-3,3);
        if(next==old)return;
        onLift.fitMm[gapPanel]=next;
        var part=assemblies.First(a=>a.id==GapIds[gapPanel]);
        part.renderer.transform.localPosition+=(gapPanel==2?V.right:V.forward)*((next-old)*.001f);
        Physics.SyncTransforms();ClickPawl(1.2f);SaveProgress(false);
    }
    void GapInput(){
        if(GameKeys.Down(KeyCode.F9)||GameKeys.Down(KeyCode.Escape)){gapMode=false;return;}
        for(int i=0;i<3;i++)if(GameKeys.Down(KeyCode.Alpha1+i)&&CanFit(i))gapPanel=i;
        if(GameKeys.Down(KeyCode.LeftArrow))ShiftPanel(-1);
        else if(GameKeys.Down(KeyCode.RightArrow))ShiftPanel(1);
    }
    void DrawGaps(){
        Block(335,445,770,368,Ink);
        TextAt(366,460,540,"PANEL FIT    /    4 mm target",23);
        if(Btn(930,458,140,"F9   Close")){gapMode=false;return;}
        for(int i=0;i<3;i++)if(Btn(365+i*238,518,230,(i+1)+"   "+Zones[i],gapPanel==i,CanFit(i)))gapPanel=i;
        int d=onLift.fitMm[gapPanel];
        bool hood=gapPanel==2,ready=onLift.railMm.All(x=>Abs(x)<=2);
        TextAt(370,575,230,(hood?"Left":"Rear")+"   "+(4+d)+" mm",19);
        TextAt(887,575,185,(hood?"Right":"Front")+"   "+(4-d)+" mm",19);
        Block(370,619,700,45,Slate);
        Block(490,619,460,45,Ink);
        Block(530+d*10,619,380,45,d==0?Sea:Orange);
        if(Btn(370,682,340,hood?"<   Left 1 mm":"<   Rearward 1 mm",false,ready&&d>-3))ShiftPanel(-1);
        if(Btn(730,682,340,hood?"Right 1 mm   >":"Forward 1 mm   >",false,ready&&d<3))ShiftPanel(1);
        TextAt(370,743,700,!ready?"Straighten the frame first. Close with F9, raise using the post and use F8.":d==0?"Even gaps    /    Arrow keys adjust    /    Changes autosave":"Use the arrow keys to balance both clearances.",18,ready&&d==0?Sea:Orange);
    }
    V MoveInShop(bool looking,float dt){
        if(looking){
            yaw+=Input.GetAxisRaw("Mouse X")*2.1f;pitch=Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.1f,-75,86);
        }
        var spec=VehicleCatalog.Get(YardFleet.Class(onLift));

        liftHeight=MoveTowards(liftHeight,liftGoal,dt*1.32f);
        lifted.transform.localPosition=V.up*liftHeight;
        carriage.localPosition=jacking?V.zero:V.up*liftHeight;UpdateJack();
        var p=studio.transform.position-room.transform.position;
        var priorPosition=p;if(!panelWork)UpdateEntrance(dt,p);
        var direction=new V((GameKeys.Held(KeyCode.D)||(!Fabricating&&GameKeys.Held(KeyCode.RightArrow))?1:0)-(GameKeys.Held(KeyCode.A)||(!Fabricating&&GameKeys.Held(KeyCode.LeftArrow))?1:0),0,(GameKeys.Held(KeyCode.W)||(!Fabricating&&GameKeys.Held(KeyCode.UpArrow))?1:0)-(GameKeys.Held(KeyCode.S)||(!Fabricating&&GameKeys.Held(KeyCode.DownArrow))?1:0));
        p+=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(direction,1)*dt*(rolling?1.55f:3.15f);
        p=DoorMovement(priorPosition,p);
        eyeLevel=MoveTowards(eyeLevel,GameKeys.Held(KeyCode.LeftControl)?.69f:GameKeys.Held(KeyCode.LeftShift)?2.42f:1.64f,dt*3.4f);
        p.y=eyeLevel;
        float left=spec.width*.5f+.16f,end=spec.length*.5f+.16f;
        if(Abs(p.x)<left&&Abs(p.z)<end&&eyeLevel>liftHeight){
            if(left-Abs(p.x)<end-Abs(p.z))p.x=Mathf.Sign(p.x)*left;else p.z=Mathf.Sign(p.z)*end;
        }
        if(panelWork)p.z=Max(-9,p.z);
        if(spraying&&Abs(p.z)<6)p.x=Clamp(p.x,-4,4);
        if(rolling&&(p.z< -9||!RollBy(p-priorPosition)))p=priorPosition;
        if(practicing)p.z=Max(p.z,-9);
        studio.transform.SetPositionAndRotation(room.transform.position+p,Quaternion.Euler(pitch,yaw,0));
        return p;
    }
    bool shopPointer;
    bool FreeShopLook(){
        if(Input.GetMouseButtonDown(1))shopPointer=!shopPointer;
        return !shopPointer;
    }
    // Keep the spray target readable at shallow viewing angles and small window sizes.
    void DrawSprayGuide(){
        if(!spraying||!extractor||!aimRing||!aimRing.gameObject.activeInHierarchy||onLift.coatStep>=48)return;
        var uv=studio.WorldToViewportPoint(aimRing.position);
        if(uv.z<=0||uv.x<0||uv.x>1||uv.y<0||uv.y>1)return;
        var p=BayPoint(uv);
        for(int side=-1;side<=1;side+=2){
            float dx=p.x+side*16,dy=p.y+side*16;
            Block(dx-7,p.y-4,14,8,Ink);
            Block(p.x-4,dy-7,8,14,Ink);
            Block(dx-5,p.y-2,10,4,Orange);
            Block(p.x-2,dy-5,4,10,Orange);
        }
    }
    void DrawShopAim(){
        if(Cursor.lockState!=CursorLockMode.Locked)return;
        Block(717,447,6,6,Ink);
        Block(718,448,4,4,Ivory);
    }
    void ShopInput(){
        UpdateAir(Time.unscaledDeltaTime);
        if(!detail&&!stand&&!panelWork&&reservoir<0)SpillTick(Time.unscaledDeltaTime);
        if(glazing!=null){GlassInput();return;}
        if(carriedPlug>=0){
            if(GameKeys.Down(KeyCode.R)||GameKeys.Down(KeyCode.Escape)){ReleaseCord();return;}
            bool look=FreeShopLook();
            SetCursorLocked(look);MoveInShop(look,Min(.065f,Time.unscaledDeltaTime));
            CordControl(studio.ViewportPointToRay(BayViewport(look?new Vector2(720,450):BayMouse())),Input.GetMouseButtonDown(0));
            return;
        }
        if(!detail&&!stand&&!toolBelt&&GameKeys.Down(KeyCode.Alpha0)){NearestReel();return;}
        if(detail){ToolInput();return;}
        if(stand){StandInput();return;}
        if(gapMode){GapInput();return;}
        if(!frameMode&&!testKit&&selected==null&&!panelWork&&!exchanging&&!rolling&&!RigMoving&&!toolBelt&&reservoir<0&&GameKeys.Down(KeyCode.F9)){OpenGaps();return;}
        if(frameMode){RackInput();return;}
        if(!testKit&&selected==null&&!panelWork&&!exchanging&&!rolling&&!RigMoving&&!toolBelt&&reservoir<0&&GameKeys.Down(KeyCode.F8)){OpenRack();return;}
        if(!panelWork&&!exchanging&&!rolling&&!RigMoving&&!toolBelt&&reservoir<0&&MeterControls())return;
        if(!exchanging&&!rolling&&!RigMoving&&!toolBelt&&reservoir<0&&PanelControls())return;
        if(!panelWork){
        if(!rolling&&!RigMoving&&!toolBelt&&reservoir<0&&ExchangeInput())return;
        if(!rolling&&!RigMoving&&!toolBelt&&FluidInput())return;
        if(RigInput())return;
        if(!rolling&&JackInput())return;
        toolHint=null;hoverGear=null;focusPin=null;ClearFieldAim();
        if(!rolling){
        if(GameKeys.Down(KeyCode.Tab)){toolBelt=!toolBelt;SetCursorLocked(false);Highlight(null);return;}
        if(toolBelt){if(GameKeys.Down(KeyCode.Escape))toolBelt=false;return;}
        doorHover=false;

        if(onLift.glassPart!=0&&GameKeys.Down(KeyCode.E)){
            OpenGlass(assemblies.Find(a=>a.id==onLift.glassPart));return;
        }
        if(GameKeys.Down(KeyCode.R)){ReturnGear();return;}
        DriverInput();
        if(GameKeys.Down(KeyCode.K)){ReturnGear();StartPit();return;}
        if(GameKeys.Down(KeyCode.F)&&onLift.toolJob!=0){ReturnGear();ResumeTools();return;}
        if(GameKeys.Down(KeyCode.F)){FinishDriveBay(true,false);return;}
        if(GameKeys.Down(KeyCode.T)){ReturnGear();OpenStand();return;}
        if(GameKeys.Down(KeyCode.Escape)){

            if(ghost>=0){ghost=-1;RefreshParts();return;}
            if(roadService)FinishDriveBay(false,false);else CloseShop();return;
        }
        }
        }
        if(selected!=null){SetCursorLocked(false);return;}
        bool looking=FreeShopLook();
        SetCursorLocked(looking);
        float dt=Min(.065f,Time.unscaledDeltaTime);
        var p=MoveInShop(looking,dt);
        if(panelWork){
            var cursor=looking?new Vector2(720,450):BayMouse();
            WorkRay(studio.ViewportPointToRay(BayViewport(cursor)),Input.GetMouseButton(0),dt);
            return;
        }
        if(rolling)return;
        if(p.z<-10.8f){FinishDriveBay(false,true);return;}
        if(GameKeys.Down(KeyCode.Q)){if(ghost>=0){ghost=-1;RefreshParts();}else CycleShelf(1);}
        if(Input.mouseScrollDelta.y!=0)CycleShelf(Input.mouseScrollDelta.y>0?1:-1);
        PoseHand();
        Physics.SyncTransforms();
        var mouse=Input.mousePosition;
        float scale=Min(Screen.width/1440f,Screen.height/900f);
        float x=720+(mouse.x-Screen.width*.5f)/scale,y=450-(mouse.y-Screen.height*.5f)/scale;
        if(looking){x=720;y=450;}
        if(ghost>=0&&x>=994&&x<=1440&&y>=0&&y<145){Highlight(null);return;}
        Ray ray=studio.ViewportPointToRay(BayViewport(new Vector2(x,y)));
        if(!rolling&&ghost<0&&GameKeys.Down(KeyCode.E)){
            var window=PickAssembly(ray);
            if(window!=null&&(window.id==26||window.id==27)){OpenGlass(window);return;}
        }
        if(CompressorControl(ray,Input.GetMouseButtonDown(0))||CordControl(ray,Input.GetMouseButtonDown(0))||LightControl(ray,Input.GetMouseButtonDown(0))||DoorControl(ray,Input.GetMouseButtonDown(0))||ReelControl(ray,Input.GetMouseButtonDown(0))||LiftControl(ray,Input.GetMouseButtonDown(0))||WelderControl(ray,Input.GetMouseButtonDown(0))||GearInput(ray,Input.GetMouseButtonDown(0))){Highlight(null);return;}
        Highlight(PickAssembly(ray));
        if(pointed!=null&&Input.GetMouseButtonDown(0)&&Abs(liftGoal-liftHeight)<.01f){
            var error=Blocked(pointed.id,ghost>=0);
            if(error!=null){ShopNotice(error);return;}
            SelectAssembly(pointed);
        }
    }
    Assembly PickAssembly(Ray ray){
        Assembly target=null;float limit=5.2f;
        if(ghost<0&&frame.Raycast(ray,out var shell,limit))limit=shell.distance+.012f;
        foreach(var a in assemblies){
            if(!a.renderer.gameObject.activeSelf||ghost>=0&&ghost!=a.id)continue;
            if(a.hit.Raycast(ray,out var hit,limit)){target=a;limit=hit.distance;}
        }
        return target;
    }
    void SelectAssembly(Assembly a){
        selected=a;
        StartTool(a.mount,a.id+1,ghost>=0,false);
    }
    void CommitAssembly(){
        int i=selected.id;
        if(ghost>=0)onLift.removed&=~(1<<i);
        else onLift.removed|=1<<i;
        if(i==17){rigged=false;onLift.onHook=ghost<0;if(ghost>=0)transfer=TargetHeight;}
        onLift.inspections|=1<<ServiceParts.Fault(i);
        ShopNotice(PartLabel(i)+(ghost>=0?" installed.":" stored. Q opens the parts rack."));
        Highlight(null);ghost=-1;selected=null;RefreshParts();SaveProgress(false);PlayShopSound();
    }
    void DrawShop(){
        if(panelWork)DrawSprayGuide();
        if(!stand&&!detail&&!toolBelt)DrawShopAim();
        if(glazing!=null){DrawGlass();return;}

        if(detail){
            DrawTools();
            if(pitRun){
                Block(24,91,351,49,Ink);
                TextAt(36,94,335,"PIT STOP   "+(Time.unscaledTime-pitStart).ToString("F1")+"s   /   60s",20,Orange);
            }
            return;
        }
        if(stand){DrawStand();return;}
        if(gapMode){DrawGaps();return;}
        if(frameMode){DrawRack();return;}
        if(testKit){DrawMeter();return;}
        if(panelWork){
            if(spraying)DrawSpray();else DrawPatch();
            if(Time.unscaledTime<panelSaveUntil){
                Block(480,90,480,44,Ink);TextAt(497,94,450,panelSaveMessage,19,Sea);
            }
            return;
        }
        if(exchanging){DrawExchange();return;}
        if(toolBelt){ShowBelt();return;}
        TextAt(30,16,490,(onLift.Type.c?"HEAVY WORKS    /    ":"BAY 01    /    ")+onLift.Name,22,Orange);
        TextAt(538,16,477,ghost<0?"DISASSEMBLY":"FIT    /    "+PartLabel(ghost),20,Sea);
        TextAt(1055,16,360,"Parts rack   "+assemblies.Count(a=>onLift.Off(a.id))+"     /     $"+(int)Data.money,18);
        if(onLift.toolJob>0)TextAt(32,95,565,"F   Resume unfinished part",21,Orange);
        else if(onLift.Off(17))TextAt(32,95,575,"T   Open engine stand",21,Orange);
        if(!onLift.Incomplete&&!onLift.Type.m&&ghost<0){
            Block(24,90,535,53,Ink);
            TextAt(34,94,520,"K   Wheel pit stop   /   "+(Y.lastPitDay==Y.day+1?"Practice":"60s   +$175")+(Y.bestPitTime>0?"   Best "+Y.bestPitTime.ToString("F1")+"s":""),18,Orange);
        }
        Block(984,211,5,190,Orange);Block(990,211,425,46,Ink);TextAt(1002,214,405,RigLabel(),18,Orange);
        Block(990,259,425,46,Ink);TextAt(1002,262,405,jacking?(OnSupports?"Supported    /    J   Lift clear":standsSet?"U   Remove stands    /    N   Settle":"J   Pump    /    U   Stands    /    N   Lower"):"J   Position floor jack",18,Sea);
        Block(990,355,425,46,Ink);TextAt(1002,358,405,"G   Move crane    /    V   Move stand",18,Sea);
        if(ExchangeReady(onLift)){Block(990,403,425,46,Ink);TextAt(1002,406,405,"P   Exchange   /   "+MotorName(onLift),17,Orange);}
        if(Dented||onLift.rust>0||onLift.panelStep>0){Block(990,451,425,46,Ink);TextAt(1002,454,405,NeedsPrimer?"F6   Prime "+Zones[Zone]:onLift.panelStep>0?"B   "+Zones[Zone]+"   "+onLift.panelStep+"/"+PreparedPanel:onLift.dentPulls>0?"B   "+Zones[Zone]+"   "+onLift.dentPulls+"/8 pulls":Dented?"B   Pull body dent":"B   Panel repair    /    Rust "+RoundToInt(onLift.rust*100)+"%",18,Orange);}
        int finishY=ExchangeReady(onLift)?451:403;
        if(Dented||onLift.rust>0||onLift.panelStep>0)finishY=499;
        Block(984,finishY,5,94,Sea);Block(990,finishY,425,46,Ink);TextAt(1002,finishY+3,405,onLift.coatStep>0?"F6   "+Zones[Zone]+"   "+onLift.coatStep+"/48":"F6   Spray booth       F9   Panel gaps",18,Sea);
        Block(990,finishY+48,425,46,Ink);TextAt(1002,finishY+51,405,"F7   Diagnostic kit      F8   Frame rack",18,Sea);
        AirPanel();HandOverlay();DrawFluids();
        if(doorHover||studio.transform.position.z-room.transform.position.z < -5f){
            Block(30,746,468,51,Ink);
            TextAt(45,749,443,"Door buttons    Green up / red down    /    "+RoundToInt(shutterTravel*100/travelMax)+"%",18,Sea);
        }
        string hint=pointed!=null?PartLabel(pointed.id)+"    /    "+(Blocked(pointed.id,ghost>=0)??"Click to work on part"):"Point at a vehicle part";
        if(onLift.glassPart!=0)hint="E   Resume "+PartLabel(onLift.glassPart)+" replacement";
        else if(ghost<0&&pointed!=null&&(pointed.id==26||pointed.id==27))hint=PartLabel(pointed.id)+"   /   E   Replace and seal    /    Click   Remove";
        TextAt(29,817,1280,Time.unscaledTime<notice?instruction:(toolHint??hint),20,Sea);
        TextAt(29,854,1390,"F   Drive   /   Tab   Tools    /    WASD   Walk    /    RMB   Cursor    /    Ctrl   Crouch    /    Shift   Reach    /    Q   Fit    /    Scroll   Rack    /    T   Stand    /    Esc   Back",17,Fog);
        if(ghost>=0){
            int fault=ServiceParts.Fault(ghost);
            if(onLift.issues.Contains(fault)&&!onLift.done.Contains(fault)){
                int cost=Y.FixCost(onLift,fault);
                bool tool=Y.tools[Catalog.problems[fault].tool]>0;
                if(Btn(1001,90,411,tool?"Repair "+Catalog.problems[fault].l+"   $"+cost:"Tool needed   /   "+Catalog.tools[Catalog.problems[fault].tool].n,true,tool&&Data.money>=cost)){
                    Y.Fix(Data,onLift,fault);SaveProgress(false);ShopNotice(Y.message);GUIUtility.ExitGUI();
                }
            }
        }
    }
 }
}







