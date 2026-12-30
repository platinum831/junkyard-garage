using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    sealed class Carry {
        public string id;
        public Transform item;
        public Bounds home;
        public Quaternion pose;
        public V origin,scale;
        public bool Spanner=>id=="Impact"||id=="Torque"||id.StartsWith("Wrench")||id=="Ratchet";
        public string Label=>id=="Impact"?"Impact wrench":id=="Torque"?"Torque wrench":id=="WrenchsOO"?"Ring spanner":id=="WrenchsUO"?"Combination wrench":id=="WrenchsUU"?"Open wrench":id=="FireExtinguisher"?"Fire extinguisher":id=="WireCutters"?"Wire cutters":id=="PipeWrench"?"Pipe wrench":id=="GlassGrip"?"Glass lifter":id;
    }
    readonly List<Carry> gearRack=new List<Carry>();
    Carry equipped,hoverGear;
    Transform palm,arm,sleeve;
    float swingStart=-10;
    string toolHint;
    static Bounds ToolBox(Transform tr){
        var meshes=tr.GetComponentsInChildren<Renderer>();
        var bounds=meshes[0].bounds;
        foreach(var m in meshes)bounds.Encapsulate(m.bounds);
        return bounds;
    }
    void RegisterGear(Transform tr,string id){
        if(id=="WoodenWorkbench"||id=="DesktopToolStand")return;
        var b=ToolBox(tr);b.Expand(.036f);
        gearRack.Add(new Carry{id=id,item=tr,home=b,origin=tr.localPosition,pose=tr.localRotation,scale=tr.localScale});
    }
    static readonly int[] socketsMM={0,10,12,14,16,17,18,19};
    static readonly int[] limits={10,25,45,80,110,150};
    int sizeIndex,limitIndex=4;
    bool extension;
    float nextStroke;
    Transform extensionModel;
    bool Driver=>equipped!=null&&(equipped.id=="Ratchet"||equipped.id=="Impact"||equipped.id=="Torque");
    static int TargetNm(int id)=>id<4?110:id<8?80:id<16?110:id==17?150:id==30?25:id==20||id==19?10:45;
    void DriverInput(){
        string pick=GameKeys.Down(KeyCode.Alpha1)?"Ratchet":GameKeys.Down(KeyCode.Alpha2)?"Impact":GameKeys.Down(KeyCode.Alpha3)?"Torque":GameKeys.Down(KeyCode.Alpha4)?"GlassGrip":null;
        if(pick!=null){
            var found=gearRack.Find(g=>g.id==pick);
            if(found!=null)Take(found);
        }
        if(!Driver)return;
        if(GameKeys.Down(KeyCode.Y)){extension=!extension;ClickPawl(.8f);}
        if(GameKeys.Down(KeyCode.X)){sizeIndex=(sizeIndex+1)%socketsMM.Length;ClickPawl(1.25f);}
        if(GameKeys.Down(KeyCode.V)){limitIndex=(limitIndex+1)%limits.Length;ClickPawl(1.13f);}
        extensionModel.gameObject.SetActive(extension);
    }
    void RadioTools(Transform root){
        foreach(bool gun in new[]{false,true}){
            var t=new GameObject(gun?"Impact":"Torque").transform;t.SetParent(root,false);
            t.localPosition=new V(7.55f,1.175f,gun?2.25f:1.42f);
            void Part(V p,V s,int col)=>Piece(t,p,s,col);
            if(gun){
                if(!Fixture(t,"ScoutProp90",new V(0,0,.057f),0)){
                Part(new V(0,.043f,0),new V(.14f,.08f,.15f),0x252932);
                Part(new V(0,.147f,0),new V(.073f,.18f,.075f),0xdc5726);
                Part(new V(0,.236f,0),new V(.106f,.117f,.204f),0xd7451a);
                Part(new V(0,.236f,-.102f),new V(.11f,.121f,.042f),0x23242a);
                Part(new V(0,.236f,.136f),new V(.071f,.077f,.075f),0xa7acb0);
                Part(new V(0,.236f,.2f),new V(.047f,.047f,.074f),0x24292c);
                for(int n=0;n<4;n++)Part(new V(0,.25f,-.067f+n*.017f),new V(.111f,.046f,.008f),0x252a33);
                }
            }else{
                var metal=ToolObject(t,handMesh);metal.localScale=V.one*.023f;metal.localPosition=new V(0,.42f,-.12f);
                Part(new V(0,.12f,0),new V(.054f,.13f,.055f),0x147b87);
                Part(new V(0,.16f,-.03f),new V(.042f,.039f,.008f),0x10181c);
            }
            RegisterGear(t,t.name);
        }
        extensionModel=Piece(palm,V.zero,new V(.024f,.024f,.145f),0xb6c1cb).transform;
        extensionModel.gameObject.SetActive(false);
        if(!workshopAtlas){
            for(int i=0;i<jobs.Length;i++){
                var t=new GameObject(jobs[i]).transform;t.SetParent(root,false);
                t.localPosition=new V(7.6f,1.3f,-3.44f+i*.41f);
                Piece(t,V.zero,new V(.035f,.27f,.04f),0xe89531);
                Piece(t,V.up*.16f,new V(.046f,.06f,.125f),0x9ca9aa);
                RegisterGear(t,t.name);
            }
        }
    }
    string FitError(Assembly a,bool fit){
        if(equipped!=null&&equipped.id=="Impact"&&!AirReady)return !CompressorLive?NeedAirPower:Connected?"Low pressure. Use the compressor switch.":ConnectHint;
        if(a.id==30&&(!Driver||!extension||equipped.id=="Impact"))return "Plug socket needs ratchet or torque wrench + Y extension.";
        if(!Driver)return null;
        if(sizeIndex!=0&&socketsMM[sizeIndex]!=a.mount.mm)return "Wrong socket. X cycles sizes. Need "+a.mount.mm+" mm.";
        if(fit&&equipped.id=="Torque"&&limits[limitIndex]!=TargetNm(a.id))return "V sets torque. Target "+TargetNm(a.id)+" Nm.";
        if(fit&&equipped.id=="Impact"&&TargetNm(a.id)<80)return "Use a hand tool for low torque fittings.";
        return null;
    }
    void SetupHands(){
        var root=room.transform;
        void Rack(string id,Mesh mesh,V pos,float size){
            if(id=="Ratchet"){
                var replacement=Fixture(root,"ScoutProp86",pos,0);
                if(replacement){replacement.localRotation=Quaternion.Euler(90,0,0);RegisterGear(replacement,id);return;}
            }
            var tr=ToolObject(root,mesh);
            tr.localScale=V.one*size;tr.localRotation=Quaternion.Euler(0,-90,0);
            tr.localPosition=pos;RegisterGear(tr,id);
        }
        Rack("Ratchet",handMesh,new V(7.97f,1.88f,3.52f),.029f);
        Rack("GlassGrip",gripMesh,new V(7.95f,1.55f,3.8f),.039f);
        palm=new GameObject("Tool grip").transform;palm.SetParent(root,false);
        arm=new GameObject("Work glove").transform;arm.SetParent(root,false);
        void Round(V p,V size,int color){
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            o.GetComponent<Collider>().enabled=false;
            o.transform.SetParent(arm,false);o.transform.localPosition=p;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(color));
        }
        sleeve=GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        sleeve.name="Mechanic sleeve";sleeve.SetParent(arm,false);
        sleeve.GetComponent<Collider>().enabled=false;
        sleeve.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(0x263d50));
        Round(new V(.025f,-.051f,-.031f),new V(.107f,.083f,.11f),0x182732);
        Round(new V(.01f,-.015f,-.015f),new V(.104f,.143f,.105f),0x302d29);
        for(int i=0;i<4;i++)Round(new V(-.02f,.033f-i*.023f,-.023f),new V(.092f,.028f,.06f),0xb2682e);
        Round(new V(.018f,.026f,-.053f),new V(.044f,.078f,.05f),0xd28b47);
        arm.gameObject.SetActive(false);
        RadioTools(root);
        if(practicing)MakeTasks(root);
        spray=new GameObject("Dry powder").transform;spray.SetParent(root,false);
        for(int i=0;i<18;i++){
            var foam=GameObject.CreatePrimitive(PrimitiveType.Sphere);foam.GetComponent<Collider>().enabled=false;
            foam.transform.SetParent(spray,false);foam.transform.localScale=V.one*(.018f+i*.005f);
            foam.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(0xd9ded8));
        }
        spray.gameObject.SetActive(false);
    }
    void ReturnGear(){
        if(equipped==null)return;
        serviceSwing=false;strokePart=-1;HideFieldProp();workingBolt=false;spray.gameObject.SetActive(false);
        var tr=equipped.item;tr.SetParent(room.transform,false);
        tr.localPosition=equipped.origin;tr.localRotation=equipped.pose;tr.localScale=equipped.scale;
        extensionModel.gameObject.SetActive(false);arm.gameObject.SetActive(false);equipped=null;toolHint=null;
    }
    void Take(Carry g){
        ReturnGear();equipped=g;hoverGear=null;Highlight(null);
        palm.SetPositionAndRotation(room.transform.position,Quaternion.identity);
        var tr=g.item;tr.SetParent(palm,false);tr.localPosition=V.zero;
        var s=ToolBox(tr).size;
        var axis=s.z>s.x&&s.z>s.y?V.forward:s.x>s.y?V.right:V.up;
        tr.localRotation=Quaternion.FromToRotation(axis,V.up)*tr.localRotation;
        if(g.id=="Ratchet"||g.id=="GlassGrip"||g.id=="Torque"||g.id=="Impact")tr.localRotation=Quaternion.identity;
        if(g.id=="Axe"||g.id=="Shovel"||g.id=="FireExtinguisher")tr.localRotation=g.pose;
        var b=ToolBox(tr);
        float h=g.id=="Impact"?.26f:g.id=="Shovel"?.72f:g.id=="FireExtinguisher"?.41f:.34f;
        tr.localScale*=h/Max(.01f,b.size.x,b.size.y,b.size.z);
        b=ToolBox(tr);tr.position+=palm.position-b.center+V.up*(g.id=="Shovel"?.05f:h*.23f);
        driverTip=tr.localPosition;
        if(g.id=="Impact")driverTip+=new V(0,.236f,.237f)*tr.localScale.x;
        else if(g.id=="Torque")driverTip+=new V(0,.42f,-.12f)*tr.localScale.x;
        else if(g.id!="Ratchet")driverTip=new V(0,.21f,0);
        extensionModel.localPosition=driverTip+V.forward*(g.id=="Impact"?.066f:-.066f);
        extensionModel.gameObject.SetActive(Driver&&extension);
        swingStart=-10;PoseHand();
        ShopNotice(g.Label+" equipped. "+Usage(g));ClickPawl(1.1f);
    }
    void PoseHand(){
        if(equipped==null)return;
        float a=Sin(PI*Clamp01((Time.unscaledTime-swingStart)/.32f));
        var cam=studio.transform;
        palm.SetPositionAndRotation(cam.TransformPoint(new V(.275f-a*.115f,-.167f+a*.064f,.49f+a*.17f)),
             cam.rotation*Quaternion.Euler(12+55*a,-22,22+12*a));
        float elapsed=Time.unscaledTime-swingStart;
        spray.gameObject.SetActive(equipped.id=="FireExtinguisher"&&a>0);
        if(spray.gameObject.activeSelf){
            for(int i=0;i<spray.childCount;i++){
                float t=Mathf.Repeat(i/18f+elapsed*3,1);
                spray.GetChild(i).position=V.Lerp(palm.position+palm.up*.16f,swingPoint,t)+cam.right*(Sin(i*7)*.11f*t)+V.up*(Cos(i*13)*.09f*t);
            }
        }
        if(workingBolt&&a>0){
            float contact=Clamp01(Min(elapsed,.32f-elapsed)*17);
            bool gun=equipped.id=="Impact";
            float travel=gun?Sin(elapsed*224)*2:(driverFit?-1:1)*Mathf.Lerp(-27,27,Clamp01((elapsed-.05f)*4.6f));
            var aligned=Quaternion.AngleAxis(travel,driverAxis)*Quaternion.LookRotation(gun?-driverAxis:driverAxis,cam.up);
            V tip=driverTip+(Driver&&extension?V.forward*(gun?.14f:-.14f):V.zero);
            palm.SetPositionAndRotation(V.Lerp(palm.position,swingPoint+driverAxis*.008f-aligned*tip,contact),Quaternion.Slerp(palm.rotation,aligned,contact));
        }else if(serviceSwing&&a>0&&equipped.id!="FireExtinguisher"){
            ServicePose(elapsed);
        }else if(a>0&&equipped.id!="FireExtinguisher"){
            var to=swingPoint-palm.position;
            palm.position+=V.ClampMagnitude(to,Max(.01f,to.magnitude-.21f))*a;
            palm.rotation=Quaternion.Slerp(palm.rotation,Quaternion.FromToRotation(palm.up,to.normalized)*palm.rotation,a*.85f);
        }
        arm.gameObject.SetActive(true);
        arm.SetPositionAndRotation(palm.position,cam.rotation*Quaternion.Euler(-22,-15,16));
        V wrist=arm.TransformPoint(new V(.025f,-.051f,-.031f));
        V elbow=cam.TransformPoint(new V(.392f,-.425f,.24f));
        sleeve.position=(wrist+elbow)*.5f;
        sleeve.rotation=Quaternion.FromToRotation(V.up,wrist-elbow);
        sleeve.localScale=new V(.106f,(wrist-elbow).magnitude*.5f,.106f);
    }
    Carry FindGear(Ray ray){
        Carry found=null;float near=2.65f;
        foreach(var g in gearRack)if(g!=equipped&&g.home.IntersectRay(ray,out var d)&&d<near){near=d;found=g;}
        return found;
    }
    sealed class Chore {
        public string tool,title;
        public int steps;
        public Transform subject;
        public Bounds zone;
        public V initial,baseScale;
    }
    readonly List<Chore> chores=new List<Chore>();
    static readonly string[] jobs={"PipeWrench","Screwdriver","Pliers","WireCutters","Scissors","Hammer","Saw","Axe","Shovel","FireExtinguisher"};
    static readonly string[] tasks={"Tighten coupling","Seat screw","Pull retaining pin","Cut old cable","Trim gasket","Drive nail","Saw off plank","Split firewood","Clear spill","Put out training fire"};
    string Usage(Carry g){
        if(g.Spanner)return "Click a vehicle bolt to turn it.";
        if(g.id=="GlassGrip")return "Select a windshield or rear glass.";
        int j=System.Array.IndexOf(jobs,g.id);
        return j>=0?ToolPlaces[j]+". Tab for tools.":"";
    }
    void MakeTasks(Transform root){
        // A continuous bench under the seven tabletop tasks, clear of the floor tasks.
        Piece(root,new V(-1.89f,.91f,9.27f),new V(8.82f,.12f,.94f),0x644735);
        for(int i=0;i<4;i++)
            Piece(root,new V(-6.18f+i*2.86f,.425f,9.27f),new V(.11f,.85f,.84f),0x28363b);
        if(Y.choreDay!=Y.day+1||Y.choreSteps==null||Y.choreSteps.Length!=jobs.Length){
            Y.choreDay=Y.day+1;Y.choreSteps=new int[jobs.Length];
        }
        for(int i=0;i<jobs.Length;i++){
            float x=(i-4.5f)*1.26f;
            bool ground=i>=7;
            float h=ground?.03f:.97f;
            Transform Part(float dx,float y,float z,float w,float ht,float d,int c,bool glow=false)=>
                Piece(root,new V(x+dx,h+y,9.27f+z),new V(w,ht,d),c,glow).transform;
            if(!ground)Part(0,.03f,0,1.03f,.06f,.66f,0x27363e);
            Transform obj;
            switch(i){
                case 0:
                    Part(0,.27f,0,.94f,.11f,.11f,0x81979a);obj=Part(0,.27f,0,.24f,.22f,.23f,0xd1853d);break;
                case 1:case 5:
                    Part(0,.13f,0,.62f,.16f,.39f,i==1?0x51727c:0xb37b46);
                    obj=Part(0,.31f,0,.039f,.2f,.039f,0xa9b9bd);
                    var cap=Part(0,.41f,0,.104f,.035f,.104f,0xc8c8c4);cap.SetParent(obj,true);
                    if(i==1)Part(0,.43f,0,.085f,.006f,.015f,0x252626).SetParent(cap,true);break;
                case 2:
                    Part(0,.19f,0,.48f,.26f,.28f,0x567485);
                    obj=Part(0,.32f,-.12f,.045f,.24f,.055f,0xd3b266);break;
                case 3:
                    for(int s=-1;s<=1;s+=2)Part(s*.32f,.16f,0,.15f,.22f,.2f,0x5b6d77);
                    obj=Part(0,.22f,0,.58f,.046f,.054f,0xe64d2d);break;
                case 4:
                    Part(0,.106f,0,.6f,.09f,.36f,0x95a9ab);
                    obj=Part(.23f,.16f,0,.49f,.024f,.31f,0xc36141);break;
                case 6:
                    Part(-.25f,.16f,0,.36f,.2f,.32f,0x68818c);
                    obj=Part(.18f,.28f,0,.71f,.115f,.25f,0xd8a35b);break;
                case 7:
                    Part(0,.12f,0,.73f,.24f,.65f,0x704528);obj=Part(0,.48f,0,.31f,.48f,.3f,0xb47636);break;
                case 8:
                    obj=Part(0,.105f,0,.81f,.21f,.61f,0x8b6635);
                    Part(.075f,.25f,0,.48f,.1f,.42f,0xaf844a).SetParent(obj,true);break;
                default:
                    Part(0,.15f,0,.8f,.3f,.61f,0x222b30);obj=Part(0,.46f,0,.32f,.36f,.29f,0xff641d,true);
                    for(int s=-1;s<=1;s+=2){
                        var flare=Part(.18f*s,.51f,0,.14f,.5f,.16f,0xffb932,true);
                        flare.localRotation=Quaternion.Euler(0,0,16*s);flare.SetParent(obj,true);
                    }
                    break;
            }
            var job=new Chore{tool=jobs[i],title=tasks[i],steps=i==3||i==4?2:i==6||i==9?5:3,subject=obj,initial=obj.localPosition,baseScale=obj.localScale,
                zone=new Bounds(root.position+new V(x,h+.32f,9.27f),new V(1.06f,.84f,.82f))};
            chores.Add(job);UpdateJob(i);
            var board=Part(0,1.04f,.29f,1.16f,.31f,.046f,0x15222c);
            var text=new GameObject("Station label").AddComponent<TextMesh>();
            text.transform.SetParent(root,false);
            text.transform.localPosition=board.localPosition-V.forward*.031f;
            text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.fontSize=60;text.characterSize=.021f;text.color=Orange;
            text.text=tasks[i]+"\n"+jobs[i];
            WallText.Fit(text,1.04f,.26f);
        }
    }
    void UpdateJob(int i){
        var j=chores[i];float f=Clamp01((float)Y.choreSteps[i]/j.steps);
        var obj=j.subject;
        if(i==0)obj.localRotation=Quaternion.Euler(130*f,0,0);
        else if(i==1||i==5){
            obj.localPosition=j.initial-V.up*(.18f*f);
            if(i==1)obj.localRotation=Quaternion.Euler(0,300*f,0);
        }else if(i==2)obj.localPosition=j.initial+V.up*(.16f*f);
        else if(i==6)obj.localRotation=Quaternion.Euler(0,0,-22*f);
        else if(i==7)obj.localRotation=Quaternion.Euler(0,0,40*f);
        else obj.localScale=j.baseScale*(1-.85f*f);
        if(i>=2&&i!=5&&f>=1)obj.gameObject.SetActive(false);
        if(f>=1&&i==7)for(int s=-1;s<=1;s+=2)
            Piece(room.transform,j.initial+new V(.2f*s,-.13f,0),new V(.15f,.15f,.47f),0xb47636);
    }
    void WorkJob(int i){
        var j=chores[i];
        if(Y.choreSteps[i]>=j.steps||equipped==null||equipped.id!=j.tool)return;
        swingStart=Time.unscaledTime;
        if(i==9&&hydraulic){shopAudio.pitch=1.4f;shopAudio.PlayOneShot(hydraulic,.28f);}
        else ClickPawl(i==5||i==7?.48f:.96f);
        Y.choreSteps[i]++;UpdateJob(i);
        toolHint=j.title+"  /  "+(Y.choreSteps[i]==j.steps?"Complete":Y.choreSteps[i]+" of "+j.steps);
    }
    V swingPoint,driverAxis,driverTip;
    bool workingBolt,driverFit;
    Transform spray;
    void BoltAction(Assembly a,int index,bool fit){
        string reason=FitError(a,fit);if(reason!=null){ShopNotice(reason);return;}
        if(onLift.toolJob==0){
            string problem=Blocked(a.id,fit);
            if(problem!=null){ShopNotice(problem);return;}
            onLift.toolJob=a.id+1;onLift.toolFit=fit;onLift.turns=new float[a.hardware.Count];
        }
        if(onLift.toolJob!=a.id+1||fit!=onLift.toolFit){ShopNotice("Finish this part first. F resumes close-up.");return;}
        if(index<0||index>=onLift.turns.Length||onLift.turns[index]>=1)return;
        if(onLift.failedBolt!=0){ShopNotice("F   Resume damaged bolt extraction.");return;}
        if(fit&&a.mount.mm>0&&index!=NextFastener(onLift.turns)){ShopNotice("Next bolt #"+(NextFastener(onLift.turns)+1)+"   /   F for numbered view");return;}
        if(equipped.id=="Impact")psi=Max(0,psi-7);
        workingBolt=true;driverFit=fit;driverAxis=a.mount.axis;
        swingPoint=a.hardware[index].position;swingStart=Time.unscaledTime;
        if(fit&&a.mount.mm>0&&equipped.id!="Torque"&&onLift.turns[index]>=.8f){
            ShopNotice("Finish with the torque wrench at "+TargetNm(a.id)+" Nm or press F.");return;
        }
        onLift.turns[index]=Min(fit&&a.mount.mm>0&&equipped.id!="Torque"?.8f:1,onLift.turns[index]+(equipped.id=="Impact"?.51f:.34f));
        ClickPawl(equipped.id=="Impact"?.57f:fit?1.18f:.81f);
        if(fit&&equipped.id=="Torque"&&onLift.turns[index]>=1){ClickPawl(1.55f);ShopNotice("Torque limit reached   "+limits[limitIndex]+" Nm");}
        SyncHardware(a);
        if(onLift.turns.All(x=>x>=1)){
            onLift.toolJob=0;onLift.turns=null;selected=a;ghost=fit?a.id:-1;
            CommitAssembly();
        }else SaveProgress(false);
    }
    bool PracticeStation(Ray ray,bool click){
        for(int i=0;i<chores.Count;i++){
            var j=chores[i];
            if(!j.zone.IntersectRay(ray,out float d)||d>2.55f)continue;
            bool done=Y.choreSteps[i]>=j.steps;
            toolHint=j.title+"  /  "+(done?"Complete":j.tool+"   "+Y.choreSteps[i]+" of "+j.steps);
            if(click&&!done){
                if(equipped==null||equipped.id!=j.tool)ShopNotice("Pick up "+j.tool+" from the bench or wall.");
                else {serviceSwing=false;workingBolt=false;swingPoint=j.subject.position;WorkJob(i);}
            }
            return true;
        }
        return false;
    }
    bool GearInput(Ray ray,bool click){
        hoverGear=FindGear(ray);
        if(hoverGear!=null){
            toolHint="Pick up "+hoverGear.Label;
            if(click)Take(hoverGear);
            return true;
        }
        if(PracticeStation(ray,click))return true;
        if(equipped==null)return false;
        if(!equipped.Spanner&&TryFieldAction(ray,click,Input.GetMouseButton(0)))return true;
        if(equipped.Spanner){
            Assembly best=null;int index=-1;float score=10;
            foreach(var a in assemblies){
                if(!a.renderer.gameObject.activeSelf||ghost>=0&&a.id!=ghost)continue;
                if(onLift.toolJob!=0&&onLift.toolJob!=a.id+1)continue;
                for(int k=0;k<a.hardware.Count;k++){
                    if(onLift.toolJob!=0&&onLift.turns[k]>=1)continue;
                    V v=a.hardware[k].position-ray.origin;
                    float dist=V.Dot(v,ray.direction);
                    if(dist<.06f||dist>2.6f)continue;
                    float error=(v-dist*ray.direction).magnitude;
                    if(error>Max(.035f,dist*.03f)||error+dist*.017f>=score)continue;
                    if(V.Dot(ray.direction,a.mount.axis)>.05f)continue;
                    var testRay=new Ray(ray.origin,v.normalized);
                    if(frame.Raycast(testRay,out var occlusion,v.magnitude-.055f))continue;
                    if(assemblies.Any(o=>o!=a&&o.renderer.gameObject.activeSelf&&o.hit.Raycast(testRay,out var _,v.magnitude-.055f)))continue;
                    score=error+dist*.017f;best=a;index=k;
                }
            }
            if(best!=null){
                float fraction=onLift.toolJob==0?0:onLift.turns[index];
                toolHint=(ghost>=0?"Tighten ":"Loosen ")+PartLabel(best.id)+"   /   "+best.mount.mm+" mm   /   "+RoundToInt(fraction*100)+"%";
                focusPin=best.hardware[index];
                if(ghost>=0)toolHint+="   /   "+TargetNm(best.id)+" Nm";
                bool power=equipped.id=="Impact";
                if((click||Driver&&Input.GetMouseButton(0)&&Time.unscaledTime>=nextStroke)&&Abs(liftGoal-liftHeight)<.01f){
                    nextStroke=Time.unscaledTime+(power?.12f:.34f);
                    BoltAction(best,index,ghost>=0);
                }
                return true;
            }
        }
        toolHint=Usage(equipped);
        if(click)ShopNotice(toolHint+"   R returns tool.");
        return true;
    }
    Transform focusPin;
    void HandOverlay(){
        DrawFieldWork();
        if(equipped!=null&&!equipped.Spanner&&equipped.id!="GlassGrip"){
            int job=System.Array.IndexOf(jobs,equipped.id);
            if(job>=0&&job<chores.Count&&aimPart<0){
                var pos=studio.WorldToViewportPoint(chores[job].zone.center);
                if(pos.z>0&&pos.x>.07f&&pos.x<.93f&&pos.y>.14f&&pos.y<.89f){
                    var marker=BayPoint(pos);float xx=marker.x,yy=marker.y;
                    Block(xx-35,yy-46,70,5,Slate);Block(xx-35,yy-46,70*Y.choreSteps[job]/chores[job].steps,5,Sea);
                    Block(xx-4,yy-34,8,8,Orange);
                }
            }
        }
        if(Driver){
            Block(900,150,508,77,Ink);
            TextAt(915,151,487,"X   Socket  "+(sizeIndex==0?"Auto":socketsMM[sizeIndex]+" mm")+"     Y   Extension  "+(extension?"On":"Off"),17,Ivory);
            TextAt(915,182,487,equipped.id=="Torque"?"V   Limit  "+limits[limitIndex]+" Nm   /   Hold to turn":"Hold left mouse on each bolt to turn",17,Sea);
        }
        if(focusPin){
            V uv=studio.WorldToViewportPoint(focusPin.position);
            var pin=BayPoint(uv);float x=pin.x,y=pin.y;
            for(int side=-1;side<=1;side+=2)Block(x+side*13,y-8,3,16,Orange);
        }
        if(equipped!=null||hoverGear!=null){
            Block(933,92,475,53,Ink);
            TextAt(947,97,452,equipped==null?"Click to take "+hoverGear.Label:equipped.Label+"   /   R  Return   /   Click to use",18,Sea);
        }else if(!onLift.Incomplete&&ghost<0){
            Block(935,92,480,53,Ink);TextAt(949,97,450,"Tab   Tool belt    /    1–4   Quick tools",17,Fog);
        }
    }
 }
}
