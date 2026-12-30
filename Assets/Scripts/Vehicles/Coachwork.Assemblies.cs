using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // The same generated triangles are used by the road car and the removable workshop assemblies.
    public Dictionary<int,Mesh> separated;
    readonly Dictionary<int,List<int>> pieces=new Dictionary<int,List<int>>();
    void Part(int id,int start){
        if(start==indices.Count)return;
        int slot=id==16?2:id==22?0:id==23?1:-1;
        if(slot>=0&&car.fitMm?.Length==3&&car.fitMm[slot]!=0){
            V shift=(slot==2?V.right:V.forward)*(car.fitMm[slot]*.001f);
            var moved=new HashSet<int>();
            for(int k=start;k<indices.Count;k++)if(moved.Add(indices[k]))vertices[indices[k]]+=shift;
        }
        if(separated==null&&!car.Off(id))return;
        if(separated!=null){
            if(!pieces.TryGetValue(id,out var list))pieces[id]=list=new List<int>();
            for(int i=start;i<indices.Count;i++)list.Add(indices[i]);
        }
        indices.RemoveRange(start,indices.Count-start);
    }
    void Extract(){
        foreach(var pair in pieces){
            var table=new Dictionary<int,int>();var pts=new List<V>();var ns=new List<V>();
            var cols=new List<Color32>();var shell=new List<int>();var glass=new List<int>();
            foreach(int src in pair.Value){
                if(!table.TryGetValue(src,out int dst)){
                    table[src]=dst=pts.Count;pts.Add(vertices[src]);ns.Add(normals[src]);cols.Add(Film(colors[src]));
                }
                (colors[src].a==228?glass:shell).Add(dst);
            }
            var m=new Mesh{name=ServiceParts.Name[pair.Key],indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(pts);m.SetNormals(ns);m.SetColors(cols);m.subMeshCount=glass.Count>0?2:1;
            m.SetTriangles(shell,0);if(glass.Count>0)m.SetTriangles(glass,1);m.RecalculateBounds();
            separated.Add(pair.Key,m);
        }
    }
    void OutsideCab(float rear,float front,float belt,float sill,float high,float center=0,float half=0){
        int start=vertices.Count;
        float back=SeatBack;
        AddCabin(false,true);
        float sy=(belt-sill)/.88f,upper=Min(1.6f,(high-belt)*1.67f);
        float sx=(half>0?half:w*.794f)/(w*.93f);
        float sz=(front-rear)/(.85f-back);
        for(int i=start;i<vertices.Count;i++){
            V p=vertices[i];float dy=p.y+.223f;
            float k=dy<0?sy:upper;
            vertices[i]=P(center+(p.x+spec.eyeSide)*sx,belt+dy*k,rear+(p.z-back)*sz);
            if(car.model==0||car.model==1||car.model==34){
                V pt=vertices[i];
                if(pt.y<.79f&&Abs(pt.z)>axle-r-.08f)
                    vertices[i]=P(Clamp(pt.x,-.572f,.572f),pt.y,pt.z);
            }
            V n=normals[i];normals[i]=P(n.x/sx,n.y/k,n.z/sz).normalized;
        }
    }
    void Powertrain(float front,float height,float sill){
        float span=l-front;
        float h=height-.104f;
        V E(float x,float y,float z)=>P(x*w,h+y,front+z*span);
        int b=indices.Count;
        Box(E(0,-.305f,.47f),P(w*.79f,.357f,.51f*span),Trim);
        for(int i=0;i<4;i++){
            var a=E(0,-.115f,.276f+i*.126f);
            Tube(a,a+V.up*.025f,.081f,Steel,20);
            Tube(a+V.up*.026f,a+V.up*.03f,.066f,Black,20);
        }
        Tube(E(0,-.28f,.719f),E(0,-.28f,.775f),.103f,Black);
        FitStock(104,E(0,-.386f,.09f),P(.304f,.235f,.38f+.016f*car.transmission),Quaternion.Euler(0,90,0));
        if(car.induction==1){
            var t=E(.56f,-.11f,.34f);
            Tube(t-V.forward*.06f,t+V.forward*.06f,.094f,Chrome,24,.045f);
            Tube(t+V.forward*.061f,t+V.forward*.09f,.057f,Black,16);
            Arc(u=>V.Lerp(t,E(.22f,-.062f,.45f),u)+V.up*.045f*Sin(PI*u),.03f,Steel,10);
        }else if(car.induction==2){
            Box(E(.29f,-.057f,.53f),P(.21f,.12f,.32f*span),Chrome);
            for(int i=-3;i<=3;i++)Box(E(.29f,-.002f,.53f+i*.038f),P(.204f,.025f,.012f),Steel);
            Tube(E(.29f,-.06f,.69f),E(.29f,-.06f,.734f),.059f,Black,18);
        }
        Part(17,b);b=indices.Count;
        for(int s=-1;s<=1;s+=2){
            if(FitStock(112,E(.41f*s,-.29f,.45f),P(.46f*span,.27f,w*.18f),Quaternion.Euler(0,90*s,0)))continue;
            for(int j=0;j<4;j++){
            float t=.28f+j*.109f;
            Tube(E(.33f*s,-.17f,t),E(.474f*s,-.28f,t),.027f,Steel);
            Tube(E(.474f*s,-.28f,t),E(.484f*s,-.421f,.39f),.026f,Steel);
        }
        }
        FitStock(103,E(-.466f,-.177f,.51f),P(.205f,.158f,.175f),Quaternion.identity);
        if(car.pipeSize>0){
            float radius=car.pipeSize==1?.025f:car.pipeSize==2?.0315f:.038f;
            for(int side=-1;side<=(car.pipeRoute==1?1:-1);side+=2){
                bool lateral=car.pipeRoute==2;
                var start=E(.48f*side,-.415f,.39f);
                var mid=P(side*w*.42f,r*.69f,.24f);
                var bend=P(mid.x,mid.y,lateral?-axle*.53f:-l*.87f);
                var end=lateral?P(side*(w+.048f),mid.y,bend.z-.12f):P(side*w*.56f,mid.y,-l-.048f);
                Tube(start,mid,radius,Steel,16);
                Tube(mid,bend,radius,Steel,16);
                Tube(V.Lerp(mid,bend,.36f),V.Lerp(mid,bend,.64f),radius*1.8f,Chrome,18);
                Tube(bend,end,radius*1.15f,Chrome,20,radius*.92f);
            }
        }else FitStock(119,P(-w*.42f,.236f,-axle*.45f),P(l*1.25f,.116f,.145f),Quaternion.Euler(0,90,0));
        Part(28,b);b=indices.Count;
        Tube(E(.468f,-.213f,.583f),E(.468f,-.213f,.703f),.093f,Steel,24);
        Tube(E(.468f,-.213f,.704f),E(.468f,-.213f,.763f),.052f,Rubber);
        for(int j=-2;j<=2;j++)Box(E(.468f,-.123f,.644f+j*.022f),P(.057f,.015f,.009f),Trim);
        Part(29,b);b=indices.Count;
        for(int j=0;j<4;j++){
            float z=.284f+j*.111f;
            Tube(E(-.254f,-.135f,z),E(-.254f,-.079f,z),.032f,White,12);
            Tube(E(-.254f,-.08f,z),E(-.254f,-.057f,z),.026f,Red,12);
            Arc(t=>E(-.254f+.386f*t,-.062f+.042f*Sin(t*PI),Lerp(z,.277f,t)),.009f,Black,9);
        }
        Part(30,b);b=indices.Count;
        Oval(E(0,-.094f,.47f),P(w*.405f,.064f,.265f*span),car.engine>0?body:Steel,.35f);
        for(int i=-3;i<=3;i++)Box(E(i*.086f,-.035f,.47f),P(.026f,.018f,.39f*span),Trim);
        Part(18,b);b=indices.Count;
        Tube(E(0,-.038f,.42f),E(0,.029f,.42f),Min(.195f,span*.19f),Black,32);
        Tube(E(0,.029f,.42f),E(0,.047f,.42f),Min(.194f,span*.19f),Chrome,32);
        Tube(E(0,.047f,.42f),E(0,.056f,.42f),.03f,Trim);
        Part(19,b);b=indices.Count;
        Box(E(-.53f,-.142f,.17f),P(w*.245f,.245f,.235f*span),Black);
        foreach(int s in new[]{-1,1})Box(E(-.53f+s*.073f,-.013f,.17f),P(.055f,.038f,.045f),s==1?Red:Steel);
        Arc(t=>E(-.46f+.17f*t,-.012f-.137f*t+.044f*Sin(PI*t),.17f+.086f*t),.014f,Red);
        Arc(t=>E(-.604f,-.012f-.131f*t,.17f-.135f*t),.012f,Rubber);
        Part(20,b);b=indices.Count;
        if(!FitStock(111,E(0,-.26f,.831f),P(w*.96f,.426f,.087f),Quaternion.identity)){
        Box(E(0,-.26f,.831f),P(w*.96f,.426f,.07f),Black);
        for(int j=-13;j<=13;j++)Box(E(j*.035f,-.26f,.831f),P(.011f,.397f,.084f),Steel);
        Box(E(0,-.045f,.831f),P(w*.97f,.038f,.095f),Steel);
        }
        Arc(t=>E(-.344f-.096f*Sin(PI*t),-.048f-.113f*t,.831f-.249f*t),.026f,Rubber);
        Tube(E(.2f,-.036f,.831f),E(.2f,-.012f,.831f),.036f,Amber);Part(21,b);
        Box(E(0,sill-h+.035f,.45f),P(w*1.42f,.068f,.89f*span),Black);
        foreach(int s in new[]{-1,1})Box(E(.642f*s,-.33f,.448f),P(w*.051f,.52f,.89f*span),Trim);
    }
    void RunningGear(){
        if(!bike)FitStock(105,P(0,r,-axle),P(.55f,.205f,.26f),Quaternion.identity);
        for(int i=0;i<(bike?2:4);i++){
            int side=bike?-1:i%2==0?-1:1;
            V a=P(bike?0:spec.track*side*.5f,r,i<(bike?1:2)?axle:-axle),x=V.right*side;
            int b=indices.Count;
            if(!FitStock(106,a-x*.054f,P(.061f,r*1.08f,r*1.08f),Quaternion.Euler(0,side<0?180:0,0))){
            Tube(a-x*.086f,a-x*.034f,r*.54f,Steel,36,r*.16f);
            Tube(a-x*.077f,a-x*.026f,r*.25f,Trim,24);
            Tube(a-x*.039f,a-x*.032f,r*.523f,Chrome,48,r*.503f);
            for(int j=0;j<32;j++){
                float angle=PI*j/16;
                V d=P(0,Cos(angle),Sin(angle));
                var vent=a+d*r*(j%2==0?.419f:.462f)-x*.034f;
                Tube(vent,vent+x*.002f,r*.016f,Black,8);
            }
            for(int j=0;j<5;j++){
                var p=a-x*.025f+P(0,Cos(j*2*PI/5),Sin(j*2*PI/5))*r*.157f;
                Tube(p,p+x*.004f,.009f,Black,12);
            }
            }
            Part(8+i,b);b=indices.Count;
            if(!FitStock(106,a-x*.055f+V.up*r*.407f,P(.106f,r*.27f,r*.57f),Quaternion.Euler(0,side<0?180:0,0),1)){
            Oval(a-x*.055f+V.up*r*.407f,P(.053f,r*.135f,r*.286f),0xac3625,.46f);
            for(int j=-1;j<=1;j++){
                var p=a-x*.02f+V.up*r*.404f+V.forward*r*j*.147f;
                Tube(p,p+x*.024f,r*.066f,0x8f2018,20);
            }
            Box(a+x*.003f+V.up*r*.428f,P(.009f,.009f,r*.355f),White);
            }
            Part(4+i,b);b=indices.Count;
            Tube(a-x*.025f,a-x*(bike?.14f:.365f),r*.126f,Trim);
            if(!bike){
                V p=a-x*.21f;
                if(!FitStock(107,p+V.up*r*.475f,P(.09f,r*.95f,.09f),Quaternion.identity)){
                Tube(p,p+V.up*r*.95f,.035f,Steel);
                }
                Arc(t=>p+P(.062f*Cos(10*PI*t),r*(.19f+.66f*t),.062f*Sin(10*PI*t)),.009f,0xd99421,64);
                if(!fittedParts.ContainsKey(107))Tube(p+V.up*.016f,p+V.up*r*.37f,.049f,0x22364b);
                Tube(p+V.up*r*.83f,p+V.up*r*.88f,.078f,Black);
            }
            Part(12+i,b);
        }
    }
 }
 public static class ServiceParts {
    public static readonly string[] Name={
        "Front left wheel","Front right wheel","Rear left wheel","Rear right wheel",
        "Front left caliper","Front right caliper","Rear left caliper","Rear right caliper",
        "Front left rotor","Front right rotor","Rear left rotor","Rear right rotor",
        "Front left hub","Front right hub","Rear left hub","Rear right hub",
        "Hood","Engine block","Valve cover","Air cleaner","Battery","Radiator",
        "Left door","Right door","Left seat","Right seat","Windshield","Rear glass","Exhaust headers","Alternator","Plug set"
    };
    public static int Fault(int i)=>i<4?2:i<12?1:i<16?10:i==20||i==29?3:i==28?11:i==30?4:i==21?12:i>=17&&i<=19?4:5;
    public static int Fasteners(int i)=>i<4?5:i==17?6:i==26||i==27?0:i>=22||i==16||i==18?4:2;
    public static int NeedsOff(int i){
        if(i>=4&&i<16)return 1<<(i-4);
        switch(i){
            case 17:return (1<<16)|(1<<18)|(1<<20)|(1<<21)|(1<<28)|(1<<29)|(1<<30);
            case 28:return (1<<18)|(1<<29);
            case 29:return (1<<16)|(1<<20);
            case 30:return 1<<18;
            case 18:return (1<<16)|(1<<19);
            case 19:case 20:case 21:return 1<<16;
            case 24:case 25:return 1<<(i-2);
            default:return 0;
        }
    }
 }
}


