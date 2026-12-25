using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    const int Steel=0x313e46, Rubber=0x171b20, Brass=0xd39a45, AirBlue=0x168fcb;
    Transform Node(Transform parent,string label,V position,float degrees=0){
        var node=RigNode(label,parent);
        node.localPosition=position;
        node.localRotation=Quaternion.Euler(0,degrees,0);
        return node;
    }
    Transform Rod(Transform root,V a,V b,float diameter,int color){
        var rod=AirShape(root,PrimitiveType.Cylinder,(a+b)*.5f,new V(diameter,(b-a).magnitude*.5f,diameter),color);
        rod.localRotation=Quaternion.FromToRotation(V.up,b-a);
        return rod;
    }
    LineRenderer Lead(Transform root,string label,float diameter,int color,params V[] points){
        var line=Node(root,label,V.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace=false;line.widthMultiplier=diameter;
        line.numCornerVertices=4;line.numCapVertices=3;
        line.sharedMaterial=Mat.Unlit(YardFleet.Tint(color));
        line.positionCount=points.Length;line.SetPositions(points);
        return line;
    }
    void Outlet(Transform root,V p,float angle,bool exterior){
        var box=Node(root,exterior?"Weatherproof outlet":"Duplex outlet",p,angle);
        Piece(box,V.zero,new V(.23f,.34f,.1f),Steel);
        Piece(box,V.back*.057f,new V(.195f,.3f,.022f),0xe2dfce);
        for(int i=-1;i<=1;i+=2){
            V face=new V(0,.071f*i,-.072f);
            foreach(int s in new[]{-1,1})Piece(box,face+new V(s*.025f,.012f,0),new V(.011f,.042f,.012f),Rubber);
            Piece(box,face+V.down*.033f,new V(.018f,.016f,.012f),Rubber);
        }
        if(exterior)Piece(box,new V(0,.19f,-.045f),new V(.29f,.044f,.23f),0xd9912a);
    }
    void Electrical(Transform root){
        for(int s=-1;s<=1;s+=2){
            foreach(float z in new[]{-5.2f,1.9f,6.8f}){
                float oz=s<0&&z>0?(z>5?8.04f:z-.76f):z;
                Outlet(root,new V(8.2f*s,1.52f,oz),90*s,false);
                Rod(root,new V(8.21f*s,1.65f,oz),new V(8.21f*s,3.03f,oz),.039f,Steel);
            }
            Outlet(root,new V(5.12f*s,1.18f,-10.2f),0,true);
            Outlet(root,new V(8.61f*s,1.18f,-4.5f),-90*s,true);
        }
        var w=Node(root,"Bench MIG welder",new V(-7.54f,1.16f,1.9f),-90);
        Piece(w,new V(0,.23f,0),new V(.71f,.46f,.67f),0xcb4622);
        Piece(w,new V(0,.23f,-.342f),new V(.66f,.39f,.038f),Rubber);
        var display=Piece(w,new V(-.12f,.32f,-.365f),new V(.29f,.104f,.02f),0x52e1ba,true);
        var panel=Node(root,"Compressor connections",new V(-7.45f,0,8.96f));
        var lamp=Piece(panel,new V(-.06f,1.49f,-.2025f),new V(.058f,.018f,.058f),0x52e1ba,true);
        Piece(panel,new V(.037f,1.54f,-.2025f),new V(.16f,.19f,.145f),Steel);
        currentBay.compressorRocker=Node(panel,"Compressor rocker",new V(.125f,1.54f,-.2025f));
        Piece(currentBay.compressorRocker,V.up*.035f,new V(.04f,.068f,.096f),0x23b875);
        Piece(currentBay.compressorRocker,V.down*.035f,new V(.04f,.068f,.096f),0xcd4334);
        currentBay.runLamp=Piece(panel,new V(.12f,1.624f,-.2025f),new V(.022f,.018f,.095f),0x57ff99,true).transform;
        currentBay.runLamp.gameObject.SetActive(false);
        // Cable gland and storage clip fasten to the control box and tank respectively.
        Rod(panel,new V(.06f,1.31f,-.2025f),new V(.18f,1.31f,-.2025f),.062f,Rubber);
        Rod(panel,new V(.13f,1.31f,-.2025f),new V(.15f,1.31f,-.2025f),.072f,Brass);
        Piece(panel,new V(.25f,.95f,0),new V(.22f,.058f,.11f),Steel);
        Piece(panel,new V(.35f,1.01f,0),new V(.04f,.16f,.11f),Steel);
        SupplyCord(currentBay,0,new V(-7.85f,1.37f,1.9f),new V(-7.3f,1.23f,1.29f),new V(-8.04f,1.591f,1.14f),display.transform);
        SupplyCord(currentBay,1,new V(-7.27f,1.31f,8.7575f),new V(-6.99f,1.04f,8.96f),new V(-8.04f,1.591f,8.04f),lamp.transform);
        for(int i=0;i<6;i++)Piece(w,new V(.18f,.13f+i*.04f,-.366f),new V(.2f,.013f,.02f),Steel);
        foreach(float x in new[]{-.21f,-.055f}){
            Rod(w,new V(x,.186f,-.35f),new V(x,.186f,-.412f),.094f,0xb4bdbe);
            Rod(w,new V(x,.08f,-.35f),new V(x,.08f,-.424f),.056f,Brass);
            Piece(w,new V(x,.51f,0),new V(.04f,.12f,.046f),Rubber);
        }
        Piece(w,new V(-.132f,.57f,0),new V(.2f,.04f,.046f),Rubber);
        Lead(w,"Ground clamp",.034f,Rubber,new V(-.055f,.08f,-.42f),new V(.1f,-.34f,-.57f),new V(.47f,-.55f,-.57f),new V(.7f,0,-.59f));
        Piece(w,new V(.7f,0,-.59f),new V(.09f,.08f,.24f),0xb5bec4);
    }
    bool WelderControl(Ray ray,bool click){
        var box=new Bounds(room.transform.position+new V(-7.54f,1.43f,1.9f),new V(.87f,.6f,.79f));
        if(!box.IntersectRay(ray,out float distance)||distance>2.6f)return false;
        toolHint="Bench MIG   /   Click to start or resume panel work";
        if(!MigLive){toolHint=NeedMigPower;if(click)ShopNotice(toolHint);return true;}
        if(click)OpenPanelWork();
        return true;
    }
    void TwoPost(Transform root,int side){
        var post=Node(root,"Two-post column",new V(side*2.23f,0,-1.05f));
        Piece(post,new V(0,.053f,0),new V(.64f,.106f,.71f),Steel);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            Rod(post,new V(.25f*x,.101f,.28f*z),new V(.25f*x,.142f,.28f*z),.072f,0xacb7ba);
        Piece(post,new V(0,2,0),new V(.33f,4,.43f),0x185489);
        for(int s=-1;s<=1;s+=2)
            Piece(post,new V(-side*.165f,2,.19f*s),new V(.084f,3.9f,.061f),0xa4b7c5);
        Rod(post,new V(-side*.197f,.17f,0),new V(-side*.197f,3.94f,0),.082f,Steel);
        for(int n=0;n<12;n++)Piece(post,new V(0,.41f+.16f*n,-.22f),new V(.22f,.052f,.026f),0xf1a21e);
        var control=Node(post,"Lift controls",new V(0,1.35f,.27f));
        Piece(control,V.zero,new V(.27f,.48f,.13f),0xe5a62c);
        for(int k=-1;k<=1;k+=2)
            Rod(control,new V(0,k*.09f,.06f),new V(0,k*.09f,.11f),.095f,k>0?0x31bb76:0xd74c2c);
    }
    void InstallLift(VehicleSpec spec){
        carriage=Node(room.transform,"Hydraulic carriages",V.zero);
        for(int side=-1;side<=1;side+=2){
            Piece(carriage,new V(side*1.97f,.43f,-1.05f),new V(.21f,.72f,.58f),0x2866a9);
            for(int end=-1;end<=1;end+=2){
                V pivot=new V(side*1.92f,.095f,-1.05f+end*.21f);
                V pad=new V(side*Min(1.42f,spec.width*.345f),.095f,end*spec.wheelBase*.32f);
                Strut(carriage,pivot,V.Lerp(pivot,pad,.69f),.129f,0xf0ac26);
                Strut(carriage,V.Lerp(pivot,pad,.65f),pad,.093f,Steel);
                Rod(carriage,pivot-V.up*.07f,pivot+V.up*.12f,.163f,Brass);
                Rod(carriage,pad,pad+V.up*.06f,.115f,0xbbc6cc);
                Rod(carriage,pad+V.up*.06f,pad+V.up*.097f,.22f,Rubber).name="Lift pad";
            }
        }
    }
    void CycleLift(){
        if(jacking||standsSet||rigged||Suspended||rolling||RigMoving){ShopNotice("Clear the jack, stands and engine rig first.");return;}
        if(liftGoal>0&&assemblies.Exists(a=>a.id<4&&onLift.Off(a.id))){ShopNotice("Fit the wheels before lowering.");return;}
        liftGoal=liftGoal==0?1.27f:0;
        if(hydraulic){shopAudio.pitch=1;shopAudio.PlayOneShot(hydraulic,.28f);}
    }
    bool LiftControl(Ray ray,bool click){
        foreach(int side in new[]{-1,1}){
            var bounds=new Bounds(currentBay.Center+new V(side*2.23f,1.35f,-.78f),new V(.34f,.54f,.24f));
            if(!bounds.IntersectRay(ray,out float d)||d>2.65f)continue;
            bool up=currentBay.Local(ray.GetPoint(d)).y>=1.35f;
            toolHint=up?"Click to raise lift":"Click to lower lift";
            if(click&&up!=(liftGoal>0))CycleLift();
            return true;
        }
        return false;
    }
    // Fixed headers belong to the building. The retractable whip belongs to one repair session.
    static readonly V[] Outlets={
        new V(-2.23f,1.96f,-.48f),new V(2.23f,1.96f,-.48f),
        new V(-7.86f,1.96f,4.52f),new V(7.86f,1.96f,-4.74f)
    };
    int airSocket=-1;
    LineRenderer whip,migLead;
    bool Connected=>airSocket>=0&&whip;
    bool AirReady=>CompressorLive&&Connected&&psi>=45;
    string ConnectHint=>!CompressorLive?NeedAirPower:GameKeys.Name(GameKeys.Bound(2,KeyCode.Alpha0))+" near a blue reel to connect air";
    void AirNetwork(Transform root){
        var header=Node(root,"Compressor manifold",V.zero);
        void Pipe(V a,V b){
            Rod(header,a,b,.064f,AirBlue);
            AirShape(header,PrimitiveType.Sphere,b,V.one*.096f,Brass);
        }
        V feed=new V(-8.08f,3.18f,8.96f),left=new V(-8.08f,3.18f,-1.05f),right=new V(8.08f,3.18f,-1.05f);
        var tankBend=new V(-8.08f,.8f,8.96f);
        var port=new V(-7.82f,.42f,8.96f);
        Rod(header,new V(-7.56f,.42f,8.96f),port,.088f,Brass);
        Rod(header,port,port+V.right*.045f,.114f,Steel);
        Pipe(port,new V(-7.82f,.8f,8.96f));
        Pipe(new V(-7.82f,.8f,8.96f),tankBend);
        Pipe(tankBend,feed);
        Pipe(feed,left);
        V high=new V(-8.08f,4.25f,-1.05f);
        Pipe(left,high);Pipe(high,new V(8.08f,4.25f,-1.05f));Pipe(new V(8.08f,4.25f,-1.05f),right);
        Pipe(right,new V(right.x,right.y,Outlets[3].z));
        for(int i=0;i<Outlets.Length;i++){
            V p=Outlets[i];
            bool wall=i>=2;
            V elbow=wall?new V(Mathf.Sign(p.x)*8.08f,3.18f,p.z):new V(p.x,4.25f,p.z);
            if(!wall)Pipe(new V(p.x,4.25f,-1.05f),elbow);
            Pipe(elbow,new V(elbow.x,2.56f,p.z));
            Pipe(new V(elbow.x,2.56f,p.z),p+V.up*.49f);
            var reel=Node(root,wall?"Wall hose reel":"Post hose reel",p+V.up*.49f,wall?-90*Mathf.Sign(p.x):0);
            Piece(reel,new V(0,0,-.26f),new V(.19f,.19f,.32f),Steel);
            Rod(reel,V.left*.21f,V.right*.21f,.31f,Rubber);
            foreach(int s in new[]{-1,1}){
                Rod(reel,V.right*(.16f*s),V.right*(.196f*s),.53f,0xdc7923);
                Rod(reel,V.right*(.196f*s),V.right*(.23f*s),.14f,Steel);
            }
            var winding=new V[113];
            for(int k=0;k<winding.Length;k++){
                float a=k*PI/8;
                winding[k]=new V(-.14f+.28f*k/112,.184f*Sin(a),.184f*Cos(a));
            }
            Lead(reel,"Coiled hose",.039f,AirBlue,winding);
            Lead(reel,"Quick coupling",.038f,AirBlue,winding[112],new V(.14f,-.27f,.18f),new V(0,-.38f,0),V.down*.45f);
            Rod(reel,V.down*.4f,V.down*.51f,.081f,Brass);
            Rod(reel,V.down*.51f,V.down*.558f,.06f,Steel);
        }
    }
    void ConnectAir(int socket){
        if(socket<0||socket>=Outlets.Length)return;
        V pos=studio.transform.position-room.transform.position;
        if(V.Distance(pos,Outlets[socket])>2.85f){ShopNotice("Walk closer to the blue hose reel.");return;}
        airSocket=airSocket==socket?-1:socket;
        UpdateLeads();
        ShopNotice(Connected?"Air connected. Select an air tool.":"Hose retracted.");
    }
    void NearestReel(){
        int nearest=0;
        V pos=studio.transform.position-room.transform.position;
        for(int i=1;i<Outlets.Length;i++)if((Outlets[i]-pos).sqrMagnitude<(Outlets[nearest]-pos).sqrMagnitude)nearest=i;
        ConnectAir(nearest);
    }
    bool ReelControl(Ray ray,bool click){
        for(int i=0;i<Outlets.Length;i++){
            var b=new Bounds(room.transform.position+Outlets[i]+V.up*.26f,new V(.54f,.72f,.55f));
            if(!b.IntersectRay(ray,out float dist)||dist>2.85f)continue;
            toolHint=airSocket==i?"Click to retract air hose":"Click to connect air hose";
            if(click)ConnectAir(i);
            return true;
        }
        return false;
    }
    void Drape(LineRenderer line,V from,V to){
        float slack=Min(1.8f,V.Distance(from,to)*.3f);
        for(int i=0;i<line.positionCount;i++){
            float t=i/(line.positionCount-1f);
            V p=V.Lerp(from,to,t);
            p.y=Max(.028f,p.y-4*t*(1-t)*slack);
            line.SetPosition(i,p);
        }
    }
    void UpdateLeads(){
        if(!whip||!room)return;
        CarryCord();
        bool metal=panelWork&&!pulling&&bodyTool&&bodyTool.gameObject.activeInHierarchy;
        migLead.enabled=MigLive&&metal&&!spraying&&PanelPhase==3;
        if(migLead.enabled)Drape(migLead,new V(-7.117f,1.24f,1.69f),bodyTool.position-room.transform.position);
        whip.enabled=Connected;
        if(!Connected)return;
        V tip=studio.transform.TransformPoint(new V(.32f,-.64f,.18f));
        if(detail&&impactGun&&impactGun.gameObject.activeInHierarchy)tip=impactGun.position;
        else if(metal&&(spraying||PanelPhase<2||PanelPhase==5))tip=bodyTool.position;
        else if(equipped!=null&&equipped.id=="Impact")tip=equipped.item.position;
        Drape(whip,Outlets[airSocket]-V.up*.068f,tip-room.transform.position);
    }
 }
}
