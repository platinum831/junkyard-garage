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
                Outlet(root,new V(8.2f*s,1.52f,z),90*s,false);
                Rod(root,new V(8.21f*s,1.65f,z),new V(8.21f*s,3.03f,z),.039f,Steel);
            }
            Outlet(root,new V(5.12f*s,1.18f,-10.2f),0,true);
            Outlet(root,new V(8.61f*s,1.18f,-4.5f),-90*s,true);
        }
        Lead(root,"Compressor power",.028f,Rubber,new V(-8.13f,1.59f,6.8f),new V(-8,1.59f,6.8f),new V(-7.94f,.36f,6.8f),new V(-7.46f,.48f,6.8f));
        var w=Node(root,"Bench MIG welder",new V(-7.54f,1.16f,1.9f),-90);
        Piece(w,new V(0,.23f,0),new V(.71f,.46f,.67f),0xcb4622);
        Piece(w,new V(0,.23f,-.342f),new V(.66f,.39f,.038f),Rubber);
        Piece(w,new V(-.12f,.32f,-.365f),new V(.29f,.104f,.02f),0x52e1ba,true);
        for(int i=0;i<6;i++)Piece(w,new V(.18f,.13f+i*.04f,-.366f),new V(.2f,.013f,.02f),Steel);
        foreach(float x in new[]{-.21f,-.055f}){
            Rod(w,new V(x,.186f,-.35f),new V(x,.186f,-.412f),.094f,0xb4bdbe);
            Rod(w,new V(x,.08f,-.35f),new V(x,.08f,-.424f),.056f,Brass);
            Piece(w,new V(x,.51f,0),new V(.04f,.12f,.046f),Rubber);
        }
        Piece(w,new V(-.132f,.57f,0),new V(.2f,.04f,.046f),Rubber);
        Lead(w,"Welder plug",.036f,Rubber,new V(0,.17f,.3f),new V(0,.18f,.47f),new V(0,.431f,.47f),new V(0,.431f,.6f));
        Lead(w,"Ground clamp",.034f,Rubber,new V(-.055f,.08f,-.42f),new V(.1f,-.34f,-.57f),new V(.47f,-.55f,-.57f),new V(.7f,0,-.59f));
        Piece(w,new V(.7f,0,-.59f),new V(.09f,.08f,.24f),0xb5bec4);
    }
    bool WelderControl(Ray ray,bool click){
        var box=new Bounds(room.transform.position+new V(-7.54f,1.43f,1.9f),new V(.87f,.6f,.79f));
        if(!box.IntersectRay(ray,out float distance)||distance>2.6f)return false;
        toolHint="Bench MIG   /   Click to start or resume panel work";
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
            var bounds=new Bounds(room.transform.position+new V(side*2.23f,1.35f,-.78f),new V(.34f,.54f,.24f));
            if(!bounds.IntersectRay(ray,out float d)||d>2.65f)continue;
            toolHint=liftGoal==0?"Click to raise lift":"Click to lower lift";
            if(click)CycleLift();
            return true;
        }
        return false;
    }
 }
}
