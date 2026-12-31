using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    sealed class Mount {
        public V axis;
        public V[] pins;
        public int mm;
        public string tool;
        public Mesh mesh;
        public string name;
    }
    sealed class Seat {
        public Transform head;
        public V start;
        public float travel;
    }
    readonly List<Seat> sockets=new List<Seat>();
    Mount targetMount;
    GameObject detail;
    Transform handle;
    Mesh boltMesh,handMesh,padMesh,gripMesh;
    AudioClip pawl;
    int torqueDial=40;
    int SpecTorque=>!fromMotor&&onLift.toolJob>0?TargetNm(onLift.toolJob-1):targetMount.name.StartsWith("Main cap")?75:targetMount.name.StartsWith("Rod cap")?45:
        targetMount.mm>=19?110:targetMount.mm>=16?85:targetMount.mm>=13?55:targetMount.mm>=11?35:15;
    static int NextFastener(float[] turns){
        // Alternate outward from the middle of the fastener list.
        int mid=(turns.Length-1)/2;
        for(int k=0;k<turns.Length;k++){
            int i=mid+(k%2==0?-k/2:(k+1)/2);
            if(turns[i]<1)return i;
        }
        return -1;
    }
    bool Tightening=>installing&&targetMount.mm>0;
    float TightenLimit(int index){
        if(!Tightening)return 1;
        if(index!=NextFastener(onLift.turns))return onLift.turns[index];
        return !impact&&torqueDial==SpecTorque?1:Max(.8f,onLift.turns[index]);
    }
    int latched=-1;
    float sweep,radius;
    bool swinging,installing,fromMotor;
    V returnEye;
    Quaternion returnLook;
    float returnFov;
    Vector2 ScreenPoint(V p){
        var uv=studio.WorldToViewportPoint(p);return BayPoint(uv);
    }
    // The camera fills the display. Only HUD coordinates use the centered 1440 x 900 design grid.
    void FullBayCamera(bool active){
        studio.targetTexture=active?null:image;
        studio.rect=new Rect(0,0,1,1);
        studio.depth=active?camComponent.depth+1:0;
        studio.ResetAspect();
    }
    static Vector2 BaySize=>new Vector2(Screen.width,Screen.height)/Min(Screen.width/1440f,Screen.height/900f);
    static Vector2 BayPoint(Vector3 uv){
        return new Vector2(720,450)+Vector2.Scale(BaySize,new Vector2(uv.x-.5f,.5f-uv.y));
    }
    static Vector3 BayViewport(Vector2 point){
        var size=BaySize;
        return new Vector3(.5f+(point.x-720)/size.x,.5f-(point.y-450)/size.y,0);
    }
    Vector2 BayMouse(){
        float k=Min(Screen.width/1440f,Screen.height/900f);
        return new Vector2(720+(Input.mousePosition.x-Screen.width*.5f)/k,450-(Input.mousePosition.y-Screen.height*.5f)/k);
    }
    void ToolKit(){
        if(boltMesh)return;
        var b=new Coachwork(onLift,VehicleCatalog.Get(YardFleet.Class(onLift)));
        boltMesh=b.Hardware(true);handMesh=b.SocketTool(true);
        padMesh=b.Hardware(false);gripMesh=b.SocketTool(false);
        var rng=new System.Random(138);var sound=new float[1080];
        for(int i=0;i<sound.Length;i++)sound[i]=Exp(-i*.007f)*(.35f*Sin(i*1.31f)+(float)rng.NextDouble()-.5f);
        pawl=AudioClip.Create("Ratchet pawl",sound.Length,1,24000,false);pawl.SetData(sound,0);
    }
    void ReleaseTools(){
        if(detail)Destroy(detail);if(stand)Destroy(stand);
        if(boltMesh){Destroy(boltMesh);Destroy(handMesh);Destroy(padMesh);Destroy(gripMesh);Destroy(pawl);}
        DisposeMotor();
    }
    void ClickPawl(float pitch){
        AudioSetup();shopAudio.pitch=pitch;shopAudio.PlayOneShot(gearTick?gearTick:pawl,.42f);
    }
    Transform ToolObject(Transform parent,Mesh mesh){
        var o=new GameObject(mesh.name);o.transform.SetParent(parent,false);
        YardFleet.WorkMesh(o,mesh);return o.transform;
    }
    static Quaternion FaceTool(V axis)=>Quaternion.LookRotation(-axis,Abs(axis.y)>.95f?V.back:V.up);
    Mount Layout(Assembly a){
        int id=a.id;
        bool glass=id==26||id==27;
        int n=glass?2:ServiceParts.Fasteners(id);
        int size=glass?0:id<4?19:id<8?14:id==17?18:id==30?16:id==19||id==20?10:id<16?17:12;
        V axis=id<16?V.right*(onLift.Type.m?-1:id%2==0?-1:1):
            id==22?V.left:id==23?V.right:id==26?V.forward:id==27?V.back:V.up;
        if(id==17&&onLift.Type.m)axis=V.left;
        var t=a.hit.transform;var b=a.hit.sharedMesh.bounds;
        var rot=FaceTool(axis);V right=rot*V.right,up=rot*V.up;
        float w=Abs(V.Dot(right,b.extents)),h=Abs(V.Dot(up,b.extents));
        float reach=b.size.magnitude+.1f;
        var points=new V[n];
        for(int j=0;j<n;j++){
            float angle=j*PI*2/n;
            float u=Cos(angle)*.67f,v=Sin(angle)*.67f;
            if(id<4){u=Sin(angle)*.158f;v=Cos(angle)*.158f;}
            else if(n==4||n==6){
                u=j%2==0?-.65f:.65f;v=Lerp(-.69f,.69f,(float)(j/2)/(n/2-1));
            }else if(n==2){u=j==0?-.59f:.59f;v=0;}
            if(id==30){u=Lerp(-.72f,.72f,j/3f);v=0;if(h>w){v=u;u=-.62f;}}
            if(id==22||id==23){u=id==22?.79f:-.79f;u+=j%2==0?-.09f:.09f;v=j<2?-.6f:-.12f;}
            float best=float.MaxValue;
            V chosen=b.center;
            for(int k=0;k<90;k++){
                float x=u+Cos(k*2.4f)*.068f*Sqrt(k),y=v+Sin(k*2.4f)*.068f*Sqrt(k);
                V q=b.center+right*(x*w)+up*(y*h);
                var ray=new Ray(t.TransformPoint(q+axis*reach),-t.TransformDirection(axis));
                if(!a.hit.Raycast(ray,out var hit,reach*2))continue;
                V local=t.InverseTransformPoint(hit.point);
                float penalty=k;
                for(int r=0;r<j;r++)if(V.ProjectOnPlane(local-points[r],axis).magnitude<Max(w,h)*.15f)penalty+=200;
                if(penalty<best){chosen=local;best=penalty;}
                if(best<100)break;
            }
            points[j]=chosen;
        }
        return new Mount{axis=axis,pins=points,mm=size,tool=glass?"Glass lifter":id==30?"Plug socket":"Ratchet",mesh=a.hit.sharedMesh,name=PartLabel(id)};
    }
    void PrepareMounts(){
        ToolKit();
        foreach(var a in assemblies){
            bool disabled=!a.renderer.gameObject.activeSelf;
            if(disabled)a.renderer.gameObject.SetActive(true);
            a.mount=Layout(a);
            if(a.mount.mm!=0){
                foreach(var point in a.mount.pins){
                    var head=ToolObject(a.renderer.transform,boltMesh);
                    head.localPosition=point;head.localRotation=Quaternion.LookRotation(a.mount.axis);
                    head.localScale=V.one*(a.mount.mm*.00067f);
                    a.hardware.Add(head);
                }
            }
            if(disabled)a.renderer.gameObject.SetActive(false);
        }
    }
    void SyncHardware(Assembly a){
        for(int i=0;i<a.hardware.Count;i++){
            bool partial=onLift.toolJob==a.id+1;
            float f=partial?onLift.turns[i]:0;
            bool off=onLift.Off(a.id);
            a.hardware[i].gameObject.SetActive(off?f>0||ghost==a.id:f<1);
            a.hardware[i].localRotation=Quaternion.AngleAxis((off?1-f:f)*310,a.mount.axis)*Quaternion.LookRotation(a.mount.axis);
            a.hardware[i].localPosition=a.mount.pins[i]+a.mount.axis*((off?1-f:f)*a.mount.mm*.0015f);
        }
    }
    void StartTool(Mount m,int key,bool fit,bool engine){
        drillProgress=0;extractorSelected=false;
        ToolKit();targetMount=m;installing=fit;fromMotor=engine;
        returnEye=studio.transform.position;returnLook=studio.transform.rotation;returnFov=studio.fieldOfView;
        latched=-1;swinging=false;sweep=0;
        if(onLift.toolJob!=key||onLift.turns==null||onLift.turns.Length!=m.pins.Length){
            onLift.turns=new float[m.pins.Length];onLift.toolJob=key;onLift.toolFit=fit;
        }
        detail=new GameObject("Fastener close-up");
        detail.transform.position=V.up*674;
        Transform unit=ToolObject(detail.transform,m.mesh);
        var bounds=m.mesh.bounds;
        V center=detail.transform.position+bounds.center;
        var rot=FaceTool(m.axis);
        // Fit the projected mesh including angled cylinder banks. Favor a horizontal long axis.
        var plane=new Bounds(V.zero,V.zero);
        var inverse=Quaternion.Inverse(rot);
        foreach(var p in m.mesh.vertices)plane.Encapsulate(inverse*(p-bounds.center));
        foreach(var p in m.pins)plane.Encapsulate(inverse*(p-bounds.center));
        center+=rot*plane.center;
        float halfX=plane.extents.x,halfY=plane.extents.y;
        if(halfY>halfX*1.25f){
            rot*=Quaternion.Euler(0,0,90);
            float temp=halfX;halfX=halfY;halfY=temp;
        }
        float zoom=Max(.085f,halfX*.87f,halfY*1.54f);
        studio.orthographic=true;studio.orthographicSize=zoom;
        studio.transform.SetPositionAndRotation(center+m.axis*(bounds.size.magnitude+1.1f),rot);
        var pad=Piece(detail.transform,bounds.center-m.axis*(bounds.size.magnitude*.55f+.03f),new V(zoom*5,zoom*3,.02f),0x263039);
        pad.transform.rotation=rot;
        // Grooved, non-slip bench mat and a raised perimeter lip.
        for(int i=-28;i<=28;i++){
            var bar=Piece(detail.transform,V.zero,new V(zoom*3.75f,.004f*zoom,.004f*zoom),0x36444e);
            bar.transform.position=pad.transform.position+rot*new V(0,i*.039f*zoom,.011f);
            bar.transform.rotation=rot;
        }
        radius=Clamp(m.mm==0?.021f:m.mm*.00074f,.038f*zoom,.084f*zoom);
        for(int i=0;i<m.pins.Length;i++){
            var h=ToolObject(detail.transform,m.mm>0?boltMesh:padMesh);
            h.localScale=V.one*radius;sockets.Add(new Seat{head=h,start=m.pins[i],travel=onLift.turns[i]});
            PositionBolt(i);
        }
        BuildImpact();
        handle=ToolObject(detail.transform,m.mm>0?handMesh:gripMesh);
        handle.localScale=V.one*radius;handle.gameObject.SetActive(false);
        SetCursorLocked(false);notice=0;
    }
    void PositionBolt(int i){
        Seat b=sockets[i];
        float phase=installing?1-b.travel:b.travel;
        b.head.localPosition=b.start+targetMount.axis*(radius*(.025f+phase*2.44f));
        b.head.localRotation=Quaternion.AngleAxis(phase*310,targetMount.axis)*Quaternion.LookRotation(targetMount.axis);
        b.head.gameObject.SetActive(b.travel<1||(installing&&targetMount.mm>0));
    }
    int Remaining(){
        int count=0;foreach(var b in sockets)if(b.travel<1)count++;return count;
    }
    void EndTool(){
        studio.orthographic=false;studio.fieldOfView=returnFov;studio.transform.SetPositionAndRotation(returnEye,returnLook);
        detail.SetActive(false);Destroy(detail);detail=null;latched=-1;targetMount=null;sockets.Clear();
    }
    void CancelTool(){
        pitRun=false;
        bool progress=System.Array.Exists(onLift.turns,v=>v>0);
        if(!progress)onLift.toolJob=0;
        EndTool();selected=null;Highlight(null);RefreshParts();SaveProgress(false);
        ShopNotice(progress?"Progress saved. Press F to resume this part.":"Tool put away.");
    }
    void Stroke(int index,float delta,bool release){
        var seat=sockets[index];
        float prior=sweep;
        float move=targetMount.mm==0?delta:installing?delta:-delta;
        sweep=Clamp(sweep+move,0,105);
        if(sweep>prior){
            seat.travel=Min(TightenLimit(index),seat.travel+(sweep-prior)/(targetMount.mm==0?100:310));
            onLift.turns[index]=seat.travel;PositionBolt(index);
            if(Tightening&&onLift.OverTorque(index,torqueDial-SpecTorque)){
                latched=-1;swinging=false;handle.gameObject.SetActive(false);SaveProgress(false);return;
            }
        }
        if((int)(sweep/22)!=(int)(prior/22))ClickPawl(sweep>prior?.84f:1.27f);
        if(seat.travel>=1){
            ClickPawl(.66f);latched=-1;handle.gameObject.SetActive(false);sweep=0;swinging=false;
            SaveProgress(false);
        }else if(release){sweep=0;if(seat.travel>0)SaveProgress(false);}
    }

    Vector2 prevTool;
    float psi {get=>currentBay.pressure;set=>currentBay.pressure=value;}
    bool impact;
    bool airPower {get=>currentBay.pump;set=>currentBay.pump=value;}
    bool charging {get=>currentBay.charging;set=>currentBay.charging=value;}
    Transform impactGun;
    Transform AirShape(Transform parent,PrimitiveType kind,V pos,V dims,int color){
        var obj=GameObject.CreatePrimitive(kind);
        obj.GetComponent<Collider>().enabled=false;
        obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;obj.transform.localScale=dims;
        obj.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(color));
        return obj.transform;
    }
    void BuildAir(){
        airSocket=-1;ShowAirSwitch();
        whip=Lead(room.transform,"Retractable service hose",.038f,AirBlue,new V[21]);
        migLead=Lead(room.transform,"MIG torch lead",.029f,Rubber,new V[21]);
        whip.enabled=migLead.enabled=false;
        UpdateAir(0);
    }
    void BuildGauge(DriveBay b){
        var tank=Node(b.root,"Compressor gauge",new V(-7.329f,1.39f,8.7575f),-90);
        AirShape(tank,PrimitiveType.Cylinder,V.zero,new V(.114f,.006f,.114f),0xf3f1de).localRotation=Quaternion.Euler(90,0,0);
        var gaugeNeedle=b.needle=RigNode("PSI",tank);gaugeNeedle.localPosition=new V(0,0,-.009f);
        Piece(gaugeNeedle,new V(0,.021f,0),new V(.005f,.047f,.004f),0xd03322);
        gaugeNeedle.localRotation=Quaternion.Euler(0,0,120);
    }
    void UpdateAir(float dt){
        if(!CompressorLive)airPower=false;
        charging=airPower&&(psi<90||charging&&psi<125);
        if(charging)psi=Min(125,psi+dt*10);
        if(compressor&&compressor.clip&&charging!=compressor.isPlaying){if(charging)compressor.Play();else compressor.Stop();}
        currentBay.needle.localRotation=Quaternion.Euler(0,0,120-psi*1.92f);
    }
    void AirPanel(){
        Block(990,159,425,46,Ink);
        Block(990,307,425,46,Ink);
        TextAt(1002,310,405,Connected?"Hose connected   /   "+(airSocket<2?"Lift":"Wall"):ConnectHint,17,Connected?Sea:Orange);
        TextAt(1002,162,405,!CompressorLive?"Compressor unplugged   /   Back left":"Compressor "+(!airPower?"off":charging?"charging":"ready")+"    /    "+FloorToInt(psi)+" PSI",18,psi<45?Orange:Sea);
    }
    void BuildImpact(){
        impact=false;
        impactGun=RigNode("Pneumatic impact wrench",detail.transform);
        for(int i=0;i<3;i++){
            float w=i==0?1.32f:i==1?2.1f:3.5f;
            AirShape(impactGun,PrimitiveType.Cylinder,V.forward*(1+i*1.6f),new V(w,.85f,w),i==2?0xe69c24:0x465159).localRotation=Quaternion.Euler(90,0,0);
        }
        Piece(impactGun,new V(0,-2.6f,4),new V(1.25f,3.5f,1.3f),0x273440);
        Piece(impactGun,new V(0,-2,3.17f),new V(.85f,.79f,.46f),0xd95b25);
        Strut(impactGun,new V(0,-4,4),new V(1,-7,4),.37f,0x2993ac);
        impactGun.localScale=V.one*radius;impactGun.gameObject.SetActive(false);
    }
    void AirStroke(float dt){
        if(!AirReady)return;
        var b=sockets[latched];
        impactGun.position=b.head.position;impactGun.rotation=Quaternion.LookRotation(targetMount.axis,studio.transform.up);
        impactGun.gameObject.SetActive(true);
        float prior=b.travel;
        b.travel=Min(TightenLimit(latched),prior+dt*1.85f);
        psi=Max(0,psi-(b.travel-prior)*14);
        onLift.turns[latched]=b.travel;PositionBolt(latched);
        if((int)(prior*7)!=(int)(b.travel*7))ClickPawl(.8f+b.travel*.28f);
        if(b.travel>=1){latched=-1;impactGun.gameObject.SetActive(false);SaveProgress(false);}
    }
    float drillProgress;
    bool extractorSelected;
    void ExtractInput(){
        int i=onLift.failedBolt-1;
        bool drill=onLift.extractionStep==1;
        if(GameKeys.Down(KeyCode.Y)){extractorSelected=!extractorSelected;drillProgress=0;}
        if(!Input.GetMouseButton(0)||extractorSelected==drill||
           Vector2.Distance(BayMouse(),ScreenPoint(sockets[i].head.position))>32){drillProgress=0;return;}
        drillProgress+=Time.unscaledDeltaTime;
        if(drillProgress<1.2f)return;
        drillProgress=0;onLift.ExtractStep();
        if(onLift.failedBolt==0){sockets[i].travel=0;PositionBolt(i);torqueDial=SpecTorque;impact=false;}
        ClickPawl(.63f);SaveProgress(false);
    }
    void ToolInput(){
        if(onLift.failedBolt!=0){
            if(GameKeys.Down(KeyCode.Escape))CancelTool();else ExtractInput();
            return;
        }
        if(targetMount.mm>0&&GameKeys.Down(KeyCode.Y)){impact=!impact;latched=-1;swinging=false;handle.gameObject.SetActive(false);impactGun.gameObject.SetActive(false);}
        if(GameKeys.Down(KeyCode.Escape)){CancelTool();return;}
        if(impact)DriveTool(BayMouse(),Input.GetMouseButtonDown(0),Input.GetMouseButton(0));
        else if(!swinging)DriveTool(BayMouse(),false,false);
        else if(!Application.isFocused){swinging=false;sweep=0;latched=-1;handle.gameObject.SetActive(false);}
    }
    // A press, several drags and release can all arrive between two Updates.
    // IMGUI delivers the original positions in the same coordinates as the bolt markers.
    void RatchetPointer(EventType kind,Vector2 point){
        if(kind==EventType.MouseDown)DriveTool(point,true,true);
        else if(swinging&&(kind==EventType.MouseDrag||kind==EventType.MouseUp))
            DriveTool(point,false,kind==EventType.MouseDrag);
    }
    void DriveTool(Vector2 mouse,bool down,bool held){
        if(down){
            float best=Max(20,1.4f*radius*BaySize.y*.5f/studio.orthographicSize);
            int nearest=-1;
            for(int i=0;i<sockets.Count;i++){
                float d=Vector2.Distance(ScreenPoint(sockets[i].head.position),mouse);
                if(sockets[i].travel<1&&d<best){nearest=i;best=d;}
            }
            if(Tightening&&nearest!=NextFastener(onLift.turns))nearest=-1;
            if(nearest>=0){latched=nearest;sweep=0;ClickPawl(1.07f);}
            swinging=nearest>=0;prevTool=mouse;
        }
        if(latched<0)return;
        if(!impact&&!held&&!down&&!swinging){
            var strokeKey=targetMount.mm==0?KeyCode.DownArrow:installing?KeyCode.RightArrow:KeyCode.LeftArrow;
            if(GameKeys.Down(strokeKey)){
                Stroke(latched,strokeKey==KeyCode.LeftArrow?-105:105,true);
                if(latched<0)return;
            }
        }
        if(impact){
            if(held)AirStroke(Time.unscaledDeltaTime);
            else {latched=-1;impactGun.gameObject.SetActive(false);SaveProgress(false);}
            return;
        }
        if(swinging){
            bool up=!held;
            Stroke(latched,targetMount.mm==0?mouse.y-prevTool.y:mouse.x-prevTool.x,up);
            prevTool=mouse;if(up)swinging=false;
        }
        if(latched<0)return;
        var axis=targetMount.axis;
        handle.gameObject.SetActive(true);
        handle.position=sockets[latched].head.position;
        var pin=ScreenPoint(handle.position);
        float inward=Atan2(pin.x-720,450-pin.y)*Mathf.Rad2Deg;
        float angle=targetMount.mm==0?0:inward+(installing?-1:1)*(sweep-52);
        handle.rotation=Quaternion.AngleAxis(angle,axis)*Quaternion.LookRotation(axis,studio.transform.up);
        float length=Min(1,.062f*studio.orthographicSize/radius);
        handle.localScale=new V(radius,radius*length,radius);
    }
    void DrawTools(){
        var pointer=Event.current;
        if(!impact&&onLift.failedBolt==0&&pointer.button==0)
            RatchetPointer(pointer.rawType,pointer.mousePosition);
        if(onLift.failedBolt>0){
            int i=onLift.failedBolt-1;
            var point=ScreenPoint(sockets[i].head.position);
            Block(point.x-31,point.y-32,62,4,Orange);
            Block(point.x-31,point.y+29,62*Clamp01(drillProgress/1.2f),5,Sea);
            TextAt(32,16,1300,"Bolt #"+(i+1)+(onLift.extractionStep==1?" snapped   /   Drill a pilot hole":" damaged   /   Extract and replace"),22,Orange);
            TextAt(32,824,1330,(extractorSelected?"Extractor":"Drill")+"   /   Y   Change tool     Hold LMB on the marked bolt    /    Esc   Save",20,Sea);
            return;
        }
        int left=Remaining();bool threaded=targetMount.mm>0;
        TextAt(32,16,510,targetMount.name,22,Orange);
        TextAt(570,16,500,(impact?"Impact wrench":targetMount.tool)+(threaded?"   /   "+targetMount.mm+" mm":"")+"   /   "+(installing?"INSTALL":"REMOVE"),19,Sea);
        TextAt(1155,16,274,left+" of "+sockets.Count+" remaining",18);
        for(int i=0;i<sockets.Count;i++){
            var seat=sockets[i];if(seat.travel>=1)continue;
            var p=ScreenPoint(seat.head.position);
            float d=Max(16,radius*BaySize.y*.5f/studio.orthographicSize*1.39f);
            Color color=i==latched?Sea:Orange;
            if(Tightening){
                bool next=i==NextFastener(onLift.turns);
                color=next?Sea:Fog;
                TextAt(p.x-20,p.y-d-36,88,"#"+(i+1),16,color);
            }
            foreach(int s in new[]{-1,1})Block(p.x+d*s-1,p.y-5,2,10,color);
            Block(p.x-d,p.y+d,2*d,3,Slate);
            Block(p.x-d,p.y+d,2*d*seat.travel,3,Sea);
        }
        string help=threaded?"Select bolt, drag or tap "+(installing?"RIGHT":"LEFT")+" arrow. Repeat.":"Select grip, drag down or tap Down arrow.";
        AirPanel();
        if(Tightening&&left>0){
            Block(24,703,944,91,Ink);
            TextAt(39,710,615,"Next #"+(NextFastener(onLift.turns)+1)+"   /   Target "+SpecTorque+" Nm   /   Set "+torqueDial+" Nm",20,torqueDial==SpecTorque?Sea:Orange);
            TextAt(39,750,655,"Impact seats to 80%. Finish by hand at target torque.",17,Fog);
            if(Btn(705,722,115,"−5 Nm"))torqueDial=Max(5,torqueDial-5);
            if(Btn(833,722,115,"+5 Nm"))torqueDial=Min(190,torqueDial+5);
        }
        if(threaded)help=impact?(!CompressorLive?NeedAirPower:!Connected?"Esc to leave, then "+ConnectHint:psi<45?"Low pressure. Use the compressor switch. Y selects hand tool.":"Hold each bolt to run the impact wrench. Y selects hand tool."):"Y   Impact    /    "+help;
        TextAt(30,819,1000,left==0?"All fasteners complete":help,20,Sea);
        TextAt(30,857,967,"Esc   Put tool away    /    F   Resume saved work    /    Return strokes do not reverse the fastener",16,Fog);
        if(left==0&&Btn(1020,834,382,installing?"Install part":"Remove to rack",true)){
            CompleteTool();GUIUtility.ExitGUI();
        }
    }
    void CompleteTool(){
        if(Remaining()!=0)return;
        onLift.toolJob=0;onLift.turns=null;EndTool();
        if(fromMotor)FinishMotorStep();else {CommitAssembly();if(pitRun)PitNext();}
    }
 }
}


