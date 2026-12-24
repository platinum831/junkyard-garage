using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    // Each installed assembly owns its own progress. Tool numbers match the rack.
    const int PipeTool=0,DriverTool=1,PinTool=2,CutTool=3,TrimTool=4,PanelTool=5,SawTool=6,WoodTool=7,DigTool=8,CoolTool=9,GlassTool=10;
    static readonly string[] VehicleActions={
        "Seat coupling","Tighten terminal","Crimp lead","Cut damaged lead","Trim seal","Straighten panel",
        "Saw seized collar","Split trapped timber","Clear packed mud","Cool hot spot","Lift glass"
    };
    static readonly string[] ToolPlaces={
        "Radiator, exhaust, engine or hub","Battery, engine, brakes or trim","Wiring, brakes, wheel or hub",
        "Battery, alternator, wiring or frame","Door, glass, seat or trim","Hood, door, frame, rotor or hub",
        "Exhaust, hub or frame","Wheel or frame","Wheel or frame","Engine, battery, brake or frame","Front or rear glass"
    };
    static readonly string[] Belt={"Ratchet","Impact","Torque","GlassGrip","Wrench","WrenchsOO","WrenchsUO","WrenchsUU","PipeWrench","Screwdriver","Pliers","WireCutters","Scissors","Hammer","Saw","Axe","Shovel","FireExtinguisher"};
    static readonly int[] actionCount={3,3,2,2,3,4,6,3,3,6,2};
    // 31 is the chassis. It includes body panels that don't detach.
    static readonly int[] wheelWork={DigTool,WoodTool,PinTool},brakeWork={CoolTool,PinTool,DriverTool},
        discWork={CoolTool,PanelTool},hubWork={SawTool,PanelTool,PinTool,PipeTool},
        bodyWork={PanelTool,TrimTool,DriverTool},motorWork={CoolTool,PipeTool,DriverTool},
        cableWork={CutTool,PinTool,DriverTool},coolingWork={CoolTool,PipeTool,DriverTool},
        seatWork={TrimTool,DriverTool},sealWork={TrimTool},exhaustWork={SawTool,PipeTool},
        frameWork={DigTool,WoodTool,SawTool,PanelTool};
    static int[] Operations(int part){
        if(part<4)return wheelWork;
        if(part<8)return brakeWork;
        if(part<12)return discWork;
        if(part<16)return hubWork;
        switch(part){
            case 16:case 22:case 23:return bodyWork;
            case 20:case 29:return cableWork;
            case 21:return coolingWork;
            case 24:case 25:return seatWork;
            case 26:case 27:return sealWork;
            case 28:return exhaustWork;
            case 31:return frameWork;
            default:return motorWork;
        }
    }
    static bool Applicable(int part,int op){
        if(op==GlassTool)return part==26||part==27;
        if(part==31&&op!=GlassTool||part==20&&op==CoolTool)return true;
        return System.Array.IndexOf(Operations(part),op)>=0;
    }
    static int RepairGroup(int part)=>part==31?7:ServiceParts.Fault(part);
    string WorkName(int part,int op){
        if(op==GlassTool)return ghost>=0?"Seat glass":"Lift glass";
        if(op==PinTool)return part<4?"Pull embedded nail":part<16?"Fit retaining clip":"Crimp lead";
        if(op==DriverTool&&part!=20&&part!=29)return "Tighten clamp";
        if(op==PanelTool&&part<16)return "Seat assembly";
        if(op==TrimTool&&part>=24&&part<=25)return "Trim upholstery";
        if(op==SawTool&&part==31)return "Saw bent bracket";
        return VehicleActions[op];
    }
    int HeldOperation()=>equipped==null?-1:equipped.id=="GlassGrip"?GlassTool:System.Array.IndexOf(jobs,equipped.id);
    string OpLabel(int op)=>op==GlassTool?"Glass lifter":op==CutTool?"Wire cutters":op==PipeTool?"Pipe wrench":op==CoolTool?"Extinguisher":jobs[op];
    string TargetName(int p)=>p==31?"Chassis":PartLabel(p);
    int CountAt(int part,int op)=>op==GlassTool?(onLift.toolJob==part+1&&onLift.turns!=null?System.Array.FindAll(onLift.turns,x=>x>=1).Length:0):onLift.fieldWork[part*10+op];
    bool toolBelt;
    int aimPart=-1,aimOp=-1,strokePart=-1,strokeOp=-1;
    V aimPoint,strokePoint,strokeNormal;
    float nextContact;
    Transform serviceProp;
    int propOp=-1,propPart=-1;
    bool serviceSwing;
    void InitFieldWork(){
        if(onLift.fieldWork==null||onLift.fieldWork.Length!=320)System.Array.Resize(ref onLift.fieldWork,320);
        aimPart=strokePart=propPart=-1;serviceProp=null;toolBelt=serviceSwing=false;
    }
    void HideFieldProp(){
        if(serviceProp){serviceProp.gameObject.SetActive(false);Destroy(serviceProp.gameObject);}
        serviceProp=null;propPart=-1;
    }
    void ClearFieldAim(){
        aimPart=aimOp=-1;
        if(!Input.GetMouseButton(0))strokePart=-1;
        if(serviceProp&&(equipped==null||HeldOperation()!=propOp||ghost>=0))HideFieldProp();
    }
    void ShowBelt(){
        Block(166,104,1108,675,Ink);
        TextAt(192,119,805,"TOOL BELT    /    Choose a tool",24,Orange);
        if(Btn(970,119,270,"Empty hands")){ReturnGear();toolBelt=false;GUIUtility.ExitGUI();}
        for(int i=0;i<Belt.Length;i++){
            string id=Belt[i];var g=gearRack.Find(x=>x.id==id);
            float x=192+(i%3)*351,y=188+(i/3)*94;
            if(Btn(x,y,336,g==null?id:g.Label,equipped!=null&&equipped.id==id,g!=null)){
                Take(g);toolBelt=false;GUIUtility.ExitGUI();
            }
            int op=id=="GlassGrip"?GlassTool:System.Array.IndexOf(jobs,id);
            TextAt(x+4,y+45,336,op<0?"Turn individual fasteners":ToolPlaces[op],14,Fog,40);
        }
        TextAt(192,731,1010,"Tab   Close    /    R   Return tool    /    Work directly on installed parts",17,Sea);
    }
    bool HitVehicle(Ray ray,out int part,out RaycastHit hit){
        part=-1;hit=default;float limit=3.1f;
        if(ghost<0&&frame.Raycast(ray,out hit,limit)){limit=hit.distance+.005f;part=31;}
        foreach(var a in assemblies){
            if(!a.renderer.gameObject.activeInHierarchy||ghost>=0&&a.id!=ghost)continue;
            if(a.hit.Raycast(ray,out var found,limit)){
                hit=found;limit=hit.distance;part=a.id;
            }
        }
        return part>=0;
    }
    string WorkBlock(int part,int op){
        if(!Applicable(part,op))return "Use on "+ToolPlaces[op].ToLowerInvariant();
        if(ghost>=0&&op!=GlassTool)return "Q   Leave fitting mode to service installed parts.";
        if(onLift.toolJob!=0&&(op!=GlassTool||onLift.toolJob!=part+1||onLift.toolFit!=(ghost>=0)))return "F   Finish the active fasteners first.";
        if(Abs(liftGoal-liftHeight)>.01f)return "Wait for the lift.";
        if(op==GlassTool&&onLift.toolJob==0)return Blocked(part,ghost>=0);
        if(CountAt(part,op)>=actionCount[op])return "Complete   /   "+NextWork(part);
        return null;
    }
    string NextWork(int part){
        foreach(int op in Operations(part))if(CountAt(part,op)<actionCount[op])return "Next   "+OpLabel(op)+"   /   "+WorkName(part,op);
        return "Service complete";
    }
    void FinishFieldTask(int part,int op){
        int fault=RepairGroup(part);
        onLift.inspections|=1<<fault;
        bool complete=true;
        foreach(int step in Operations(part))if(CountAt(part,step)<actionCount[step])complete=false;
        if(complete&&onLift.issues.Contains(fault)&&!onLift.done.Contains(fault)){
            Y.Fix(Data,onLift,fault,true);ShopNotice(Y.message);
        }else ShopNotice(WorkName(part,op)+" done. "+NextWork(part));
    }
    void GlassStroke(int part){
        var a=assemblies.Find(x=>x.id==part);
        if(onLift.toolJob==0){
            onLift.toolJob=part+1;onLift.toolFit=ghost>=0;
            onLift.turns=new float[a.mount.pins.Length];
        }
        int step=System.Array.FindIndex(onLift.turns,v=>v<1);
        if(step>=0)onLift.turns[step]=1;
        if(System.Array.TrueForAll(onLift.turns,v=>v>=1)){
            onLift.turns=null;onLift.toolJob=0;selected=a;CommitAssembly();aimPart=strokePart=-1;
        }else ShopNotice("Grip attached. Click again to "+(ghost>=0?"seat":"lift")+" the glass.");
    }
    void FieldContact(int p,int op,V where,V normal){
        if(WorkBlock(p,op)!=null)return;
        swingStart=Time.unscaledTime;workingBolt=false;serviceSwing=true;
        swingPoint=where;driverAxis=normal;
        nextContact=swingStart+(op==CoolTool?.14f:op==SawTool?.22f:.32f);
        if(op==CoolTool&&hydraulic){
            if(CountAt(p,op)==0){shopAudio.pitch=1.33f;shopAudio.PlayOneShot(hydraulic,.29f);}
        }else ClickPawl(op==PanelTool||op==WoodTool?.46f:op==SawTool?.69f:1.08f);
        if(op==GlassTool){GlassStroke(p);SaveProgress(false);return;}
        int value=++onLift.fieldWork[p*10+op];
        VisualizeService(p,op,where,normal);
        if(value==actionCount[op]){FinishFieldTask(p,op);strokePart=-1;}
        SaveProgress(false);
    }
    bool TryFieldAction(Ray ray,bool click,bool held){
        int op=HeldOperation();if(op<0)return false;
        if(!HitVehicle(ray,out var part,out var hit))return false;
        aimPoint=hit.point;aimOp=op;aimPart=part;
        string block=WorkBlock(part,op);
        string move=op==PanelTool||op==WoodTool?"Click to strike":op==GlassTool?"Click to grip":"Hold to work";
        toolHint=TargetName(part)+"   /   "+(block??(WorkName(part,op)+"   /   "+move));
        if(click){
            notice=0;strokePart=-1;
            if(block!=null){ShopNotice(block);return true;}
            strokePart=part;strokeOp=op;strokePoint=hit.point;strokeNormal=hit.normal;
        }
        if(block==null&&strokePart==part&&strokeOp==op&&(click||held&&op!=PanelTool&&op!=WoodTool&&op!=GlassTool)
            &&Time.unscaledTime>=nextContact&&V.Distance(hit.point,strokePoint)<.26f){
            FieldContact(part,op,strokePoint,strokeNormal);
        }
        return true;
    }
    void VisualizeService(int part,int op,V where,V normal){
        HideFieldProp();
        float left=1f-(float)CountAt(part,op)/actionCount[op];
        if(left<=0)return;
        propPart=part;propOp=op;
        var node=new GameObject("Vehicle service point").transform;serviceProp=node;
        node.SetParent(part==31?frame.transform:assemblies.Find(a=>a.id==part).hit.transform,false);
        node.SetPositionAndRotation(where+normal*.004f,Quaternion.LookRotation(normal,Abs(normal.y)>.9f?V.forward:V.up));
        void Bit(float x,float y,float z,float width,float height,float depth,int col,bool glow=false,float rotation=0){
            var o=Piece(node,new V(x,y,z),new V(width,height,depth),col,glow);
            o.transform.localRotation=Quaternion.Euler(0,0,rotation);
        }
        switch(op){
            case DigTool:
                for(int i=0;i<9*left;i++)Bit(Sin(i*3)*.094f,Cos(i*7)*.067f,.014f,.082f,.064f,.048f,i%2==0?0x634431:0x865d36,false,i*31);break;
            case WoodTool:
                for(int i=-1;i<=1;i+=2)Bit(i*.052f,0,.023f,.093f,.055f,.043f,0xad7344,false,i*(1-left)*48);break;
            case CoolTool:
                for(int i=-1;i<=1;i++)Bit(.042f*i,.015f,.03f,.032f,.17f*left,.022f,i==0?0xffd04b:0xf9672a,true,i*18);break;
            case TrimTool:Bit(0,0,.006f,.21f*left,.034f,.016f,0x2a2728);break;
            case CutTool:case PinTool:
                for(int s=-1;s<=1;s+=2)Bit(.052f*s,0,.009f,.088f,.016f,.018f,s>0?0xca4624:0x232528,false,s*18);break;
            case PanelTool:
                for(int k=0;k<6;k++)Bit(.029f*Cos(k*PI/3),.029f*Sin(k*PI/3),.003f,.042f,.024f,.009f*left,0x65646a,false,k*60);break;
            default:
                Bit(0,0,.012f,.075f,.071f,.025f,0x6b787e);
                Bit(0,0,.029f,.062f,.009f,.015f,op==SawTool?0xd68d41:0x222830,false,op==SawTool?35:left*230);break;
        }
    }
    void ServicePose(float elapsed){
        int op=HeldOperation();
        float phase=Clamp01(elapsed/.32f);
        float blend=Clamp01(Min(phase,1-phase)*5);
        var cam=studio.transform;
        V side=V.Cross(cam.up,driverAxis).normalized;
        if(side.sqrMagnitude<.01f)side=cam.right;
        var tip=swingPoint;
        float twist=0;
        if(op==PipeTool||op==DriverTool)twist=110*(phase-.5f);
        if(op==SawTool||op==TrimTool)tip+=side*((phase-.5f)*.13f);
        if(op==PanelTool||op==WoodTool)tip+=driverAxis*Abs(phase-.5f)*.29f;
        if(op==DigTool||op==PinTool||op==GlassTool)tip+=driverAxis*phase*.145f;
        V direction=(-driverAxis+cam.up*(op==DriverTool?.12f:.53f)).normalized;
        if(op==GlassTool)direction=-driverAxis;
        var rot=Quaternion.AngleAxis(twist,direction)*Quaternion.FromToRotation(cam.up,direction)*cam.rotation;
        float length=op==DigTool?.38f:.23f;
        if(op==GlassTool){
            rot=Quaternion.LookRotation(driverAxis,cam.up);direction=rot*V.up;
            tip-=rot*equipped.item.localPosition;length=0;
        }
        palm.SetPositionAndRotation(V.Lerp(palm.position,tip-direction*length,blend),Quaternion.Slerp(palm.rotation,rot,blend));
    }
    void DrawFieldWork(){
        if(aimPart<0||aimOp<0||equipped==null||toolBelt)return;
        V uv=studio.WorldToViewportPoint(aimPoint);
        var pin=BayPoint(uv);float x=pin.x,y=pin.y;
        bool valid=Applicable(aimPart,aimOp);
        for(int i=-1;i<=1;i+=2)Block(x+i*14-1,y-8,3,16,valid?Sea:Orange);
        if(!valid)return;
        int total=actionCount[aimOp],count=CountAt(aimPart,aimOp);
        Block(x-39,y+20,78,6,Ink);Block(x-39,y+20,78f*count/total,6,Sea);
        Block(926,157,482,92,Ink);
        TextAt(941,162,450,WorkName(aimPart,aimOp)+"    "+count+" / "+total,18,Sea);
        TextAt(941,201,450,aimOp==GlassTool?"Work both grips":NextWork(aimPart),16,Ivory);
    }
 }
}
