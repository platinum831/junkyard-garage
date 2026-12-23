using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed class BenchPart {
    public Mesh mesh;
    public V axis;
    public V[] points;
    public int size;
    public string tool;
    public int slot;
    public Mesh piston;
 }
 internal sealed partial class Coachwork {
    struct FittedFace {
        public V a,b,c;
        public Color32 tint;
        public byte section;
    }
    static readonly Dictionary<int,FittedFace[]> fittedParts=new Dictionary<int,FittedFace[]>();
    bool FitStock(int id,V center,V dimensions,Quaternion rotation,int section=0){
        if(!fittedParts.TryGetValue(id,out var faces)){
            var file=Resources.Load<TextAsset>("ScoutProp"+id);
            if(!file||file.bytes.Length%40!=0)return false;
            using(var rd=new System.IO.BinaryReader(new System.IO.MemoryStream(file.bytes))){
                V Point()=>new V(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                faces=new FittedFace[file.bytes.Length/40];
                for(int i=0;i<faces.Length;i++){
                    byte group=rd.ReadByte();
                    int rgb=rd.ReadByte()<<16|rd.ReadByte()<<8|rd.ReadByte();
                    faces[i]=new FittedFace{section=group,tint=ColorOf(rgb),a=Point(),b=Point(),c=Point()};
                }
            }
            fittedParts.Add(id,faces);
        }
        V Place(V point)=>center+rotation*V.Scale(point,dimensions);
        int first=indices.Count;
        foreach(var face in faces){
            if(face.section!=section)continue;
            V a=Place(face.a),b=Place(face.b),c=Place(face.c);
            V normal=V.Cross(b-a,c-a).normalized;
            int start=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            for(int j=0;j<3;j++){indices.Add(start+j);normals.Add(normal);colors.Add(face.tint);}
        }
        return indices.Count>first;
    }
    // The Z axis is the crank centerline. Dimensions are in metres.
    public List<BenchPart> Motor(out Mesh casting){
        var list=new List<BenchPart>();
        int banks=car.engine>=2?2:1, n=bike?2:4;
        float pitch=.143f,len=pitch*n;
        float Z(int j)=>(j-(n-1)*.5f)*pitch;
        int iron=0x485562,alloy=0x98a1a5,copper=0xbb7346;
        var front=V.forward;
        Quaternion q=Quaternion.identity;
        V A(float x,float y,float z)=>q*P(x,y,z);
        void FinishPart(string name,V axis,int size,List<V> pts,string tool="Ratchet",int slot=0){
            list.Add(new BenchPart{mesh=Finish(name),axis=axis,points=pts.ToArray(),size=size,tool=tool,slot=slot});
        }
        List<V> Ends(V p,V v)=>new List<V>{p-v,p+v};
        List<V> Circle(V p,float radius,int num){
            var pts=new List<V>();
            for(int i=0;i<num;i++)pts.Add(p+P(Cos(i*2*PI/num),Sin(i*2*PI/num),0)*radius);
            return pts;
        }
        List<V> Flange(float half,float y,int count){
            var pts=new List<V>();
            for(int s=-1;s<=1;s+=2)for(int j=0;j<count;j++)pts.Add(A(s*half,y,Lerp(-len*.46f,len*.46f,j/(float)(count-1))));
            return pts;
        }
        float nose=len/2+.034f;
        Tube(front*nose,front*(nose+.042f),.098f,Trim,40);
        Tube(front*(nose+.042f),front*(nose+.053f),.091f,Steel,40,.059f);
        Tube(front*(nose+.042f),front*(nose+.054f),.04f,iron,24);
        for(int i=0;i<4;i++)Tube(front*(nose+.006f+i*.009f),front*(nose+.009f+i*.009f),.099f,Steel,48,.094f);
        for(int i=0;i<6;i++){
            var d=P(Cos(i*PI/3),Sin(i*PI/3),0);
            Line(front*(nose+.045f)+d*.033f,front*(nose+.045f)+d*.063f,.01f,Steel);
        }
        FinishPart("Crank pulley",front,22,new List<V>{front*(nose+.054f)});
        for(int bank=0;bank<banks;bank++){
            q=Quaternion.Euler(0,0,banks==1?0:bank==0?38:-38);
            string tag=banks==1?"":bank==0?"Left bank • ":"Right bank • ";
            var up=q*V.up;
            var cam=A(0,.377f,0);
            var sprocket=cam+front*nose;
            for(int s=-1;s<=1;s+=2)Line(P(.068f*s,0,nose),sprocket+V.right*.068f*s,.016f,Rubber);
            Tube(sprocket-front*.01f,sprocket+front*.017f,.072f,Steel,40);
            Tube(sprocket+front*.017f,sprocket+front*.018f,.052f,Trim,32);
            for(int i=0;i<28;i++){
                float a=i*2*PI/28;
                Box(sprocket+P(.073f*Cos(a),.073f*Sin(a),0),P(.008f,.009f,.023f),Chrome,Quaternion.Euler(0,0,a*Rad2Deg));
            }
            for(int i=0;i<5;i++){
                var d=P(Cos(i*2*PI/5),Sin(i*2*PI/5),0);
                Tube(sprocket+front*.018f+d*.038f,sprocket+front*.02f+d*.038f,.008f,Black);
            }
            FinishPart(tag+"Timing drive",front,14,Circle(sprocket+front*.018f,.031f,3));
            for(int j=0;j<=n;j++)Box(A(0,.404f,Z(j)-pitch*.5f),P(.128f,.024f,.023f),alloy,q);
            var caps=new List<V>();
            for(int j=0;j<=n;j++)caps.AddRange(Ends(A(0,.416f,Z(j)-pitch*.5f),q*V.right*.045f));
            FinishPart(tag+"Cam bearing caps",up,10,caps);
            if(!FitStock(101,cam,P(nose*2,.054f,.054f),q*Quaternion.Euler(0,90,0))){
            Tube(cam-front*nose,cam+front*nose,.017f,Chrome,24);
            for(int j=0;j<n;j++)for(int s=-1;s<=1;s+=2){
                var d=A(.006f*s,.377f,Z(j)+s*.031f);
                Tube(d-front*.011f,d+front*.011f,.026f,Steel,24);
            }
            }
            FinishPart(tag+"Camshaft",up,0,new List<V>{cam+up*.017f},"Lifting clamp");
            for(int j=0;j<n;j++)for(int s=-1;s<=1;s+=2){
                var d=A(s*.052f,.273f,Z(j));
                Tube(d,d+up*.094f,.006f,Chrome);
                Tube(d,d+up*.01f,.022f,iron);
                for(int k=0;k<5;k++)Tube(d+up*(.054f+.009f*k),d+up*(.059f+.009f*k),.016f,Steel,16,.012f);
            }
            FinishPart(tag+"Valves and springs",up,0,Ends(A(0,.36f,0),front*len*.31f),"Spring clamp");
            Box(A(0,.301f,0),P(.225f,.084f,len+.024f),alloy,q);
            for(int j=0;j<n;j++)for(int s=-1;s<=1;s+=2){
                var port=A(.111f*s,.306f,Z(j));var side=q*V.right*s;
                Tube(port,port+side*.019f,.033f,iron,24,.026f);
                Tube(port,port+side*.001f,.026f,Black);
            }
            for(int i=0;i<n;i++){
                Tube(A(0,.343f,Z(i)),A(0,.348f,Z(i)),.033f,iron,24,.019f);
                Tube(A(0,.343f,Z(i)),A(0,.344f,Z(i)),.019f,Black,24);
                foreach(int s in new[]{-1,1}){
                    Box(A(.064f*s,.346f,Z(i)),P(.039f,.006f,.084f),Steel,q);
                    Tube(A(.064f*s,.349f,Z(i)),A(.064f*s,.35f,Z(i)),.012f,Trim,20);
                }
            }
            FinishPart(tag+"Cylinder head",up,16,Flange(.088f,.343f,n+1));
            for(int j=0;j<n;j++)Tube(A(0,.248f,Z(j)),A(0,.257f,Z(j)),.071f,copper,40,.054f);
            FinishPart(tag+"Head gasket",up,0,new List<V>{A(.061f,.257f,Z(0))},"Gasket pick");
            // A square-to-round deck with open bores, including the lower skirt.
        }
        q=Quaternion.identity;
        Tube(-front*(nose+.041f),-front*nose,.164f,iron,60);
        Tube(-front*(nose+.046f),-front*(nose+.041f),.16f,Chrome,48,.107f);
        for(int i=0;i<64;i++){
            float t=i*2*PI/64;
            Box(P(.165f*Cos(t),.165f*Sin(t),-nose-.022f),P(.009f,.01f,.028f),Steel,Quaternion.Euler(0,0,t*Rad2Deg));
        }
        FitStock(118,-front*(nose+.055f),P(.225f,.033f,.225f),Quaternion.Euler(90,0,0));
        FinishPart("Flywheel",-front,17,Circle(-front*(nose+.041f),.069f,6));
        Box(P(0,-.16f,0),P(.296f,.023f,len+.03f),iron);
        Oval(P(0,-.216f,.025f),P(.124f,.064f,len*.404f),Trim,.34f);
        for(int i=-5;i<=5;i++)Box(P(0,-.276f,.022f+i*.034f),P(.214f,.012f,.008f),iron);
        FinishPart("Oil pan",V.down,10,Flange(.136f,-.172f,n+1));
        Tube(P(.082f,-.09f,-.13f),P(.082f,-.159f,.085f),.017f,Chrome);
        Tube(P(.082f,-.159f,.085f),P(.082f,-.179f,.085f),.048f,Steel);
        FinishPart("Oil pickup",V.down,10,Ends(P(.082f,-.179f,.085f),V.right*.027f));
        float Offset(int i)=>i==0||i==3?.03f:-.03f;
        for(int i=0;i<n;i++){
            var p=P(0,Offset(i)-.043f,Z(i));
            Box(p,P(.112f,.022f,.055f),alloy);
            FinishPart("Rod cap "+(i+1),V.down,12,Ends(p-V.up*.011f,V.right*.043f));
        }
        for(int bank=0;bank<banks;bank++){
            q=Quaternion.Euler(0,0,banks==1?0:bank==0?38:-38);
            V up=q*V.up;
            for(int j=0;j<n;j++){
                int number=1+bank*n+j;
                V crown=A(0,.201f+Offset(j),Z(j));
                V pin=crown-up*.045f,big=P(0,Offset(j),Z(j)+(bank==0?-.012f:.012f));
                // The rod and piston are extracted together, then separated in the vise.
                Tube(big-front*.014f,big+front*.014f,.042f,Steel,28,.027f);
                Line(big,pin,.03f,alloy);
                Tube(pin-front*.023f,pin+front*.023f,.022f,iron,24,.012f);
                Tube(crown-up*.078f,crown,.052f,alloy,44);
                for(int k=0;k<3;k++)Tube(crown-up*(.011f+k*.009f),crown-up*(.008f+k*.009f),.053f,Trim,40,.049f);
                Tube(crown,crown+up*.001f,.035f,0x66737a,32);
                for(int sign=-1;sign<=1;sign+=2){
                    var p=crown+front*.022f*sign;
                    Tube(p,p+up*.0018f,.012f,iron,24);
                }
                Tube(crown,crown+up*.002f,.049f,Chrome,44,.047f);
                FinishPart("Piston and rod "+number,up,0,new List<V>{crown+up*.001f},"Piston puller");
            }
        }
        q=Quaternion.identity;
        for(int j=0;j<=n;j++){
            var a=P(0,-.067f,Z(j)-pitch*.5f);
            Box(a,P(.232f,.044f,.044f),iron);
            Tube(a+V.up*.065f-front*.019f,a+V.up*.065f+front*.019f,.05f,Steel,32,.031f);
            FinishPart("Main cap "+(j+1),V.down,17,Ends(a-.022f*V.up,V.right*.09f));
        }
        for(int j=0;j<n;j++){
            var d=P(0,Offset(j),Z(j));
            Tube(d-front*.04f,d+front*.04f,.025f,Chrome,28);
            Tube(d+V.down*.024f,d+V.down*.026f,.004f,Black,16);
            for(int side=-1;side<=1;side+=2)Tube(d+front*side*.025f,d+front*side*.031f,.026f,Steel,24,.022f);
            foreach(int s in new[]{-1,1}){
                var a=front*(Z(j)+s*.043f);
                Tube(a-front*.012f,a+front*.012f,.054f,iron,28);
                Tube(a-P(0,Offset(j),.012f),a-P(0,Offset(j),-.012f),.043f,Steel,24);
            }
        }
        for(int j=0;j<=n;j++){
            var a=front*(Z(j)-pitch*.5f);
            Tube(a-front*.021f,a+front*.021f,.029f,Chrome,32);
        }
        Tube(-front*nose,-front*(nose-.035f),.054f,Steel,32);
        Tube(front*nose,front*(nose-.035f),.038f,Steel,32);
        FinishPart("Crankshaft",V.down,0,Ends(V.down*.054f,front*(len*.5f-pitch)),"Lifting sling");
        for(int bank=0;bank<banks;bank++){
            q=Quaternion.Euler(0,0,banks==1?0:bank==0?38:-38);
            for(int j=0;j<n;j++) {
                float z=Z(j);
                Tube(A(0,.079f,z),A(0,.248f,z),.065f,Steel,40,.054f);
                for(int k=0;k<40;k++){
                    V Rim(int m,bool outer){
                        float a=m*PI/20,dx=Cos(a),dz=Sin(a);
                        float radius=outer?Min(.111f/Max(.0001f,Abs(dx)),pitch*.5f/Max(.0001f,Abs(dz))):.054f;
                        return A(dx*radius,.248f,z+dz*radius);
                    }
                    Face(Rim(k,false),Rim(k,true),Rim(k+1,true),Rim(k+1,false),alloy,q*V.up);
                }
            }
            foreach(int s in new[]{-1,1}){
                Box(A(s*.099f,.162f,0),P(.023f,.171f,len),iron,q);
                Box(A(0,.162f,s*(len*.5f+.005f)),P(.22f,.17f,.011f),iron,q);
                for(int j=0;j<=n;j++)Box(A(s*.114f,.156f,Z(j)-pitch*.5f),P(.012f,.162f,.012f),Steel,q);
            }
        }
        foreach(int s in new[]{-1,1})Box(P(s*.129f,-.032f,0),P(.034f,.235f,len+.03f),iron);
        for(int i=0;i<=n;i++)foreach(int s in new[]{-1,1}){
            float z=Z(i)-pitch*.5f;
            Box(P(s*.145f,-.036f,z),P(.02f,.183f,.021f),Steel);
            Tube(P(s*.146f,.031f,z),P(s*.161f,.031f,z),.015f,copper,16);
        }
        foreach(int s in new[]{-1,1})for(int i=0;i<n;i++){
            Tube(P(s*.142f,-.035f,Z(i)),P(s*.15f,-.035f,Z(i)),.036f,Steel,24);
            Tube(P(s*.15f,-.035f,Z(i)),P(s*.151f,-.035f,Z(i)),.028f,iron,24);
        }
        casting=Finish("Bare block");
        for(int j=1;j<=n*banks;j++){
            // Each extracted assembly moves to the soft jaws for final separation.
            Tube(P(0,-.075f,0),P(0,.005f,0),.052f,alloy,40,.041f);
            Tube(V.zero,P(0,.006f,0),.052f,Steel,40);
            Mesh piston=Finish("Piston "+j);
            for(int i=0;i<3;i++)Tube(P(0,-.022f+i*.009f,0),P(0,-.018f+i*.009f,0),.054f,Trim,40,.051f);
            FinishPart("Piston "+j+" • Ring pack",V.up,0,Ends(V.zero,V.right*.052f),"Ring expander",j);
            list[list.Count-1].piston=piston;
            Tube(P(0,-.046f,-.055f),P(0,-.046f,.055f),.014f,Chrome,32,.006f);
            FinishPart("Piston "+j+" • Wrist pin",front,0,new List<V>{P(0,-.046f,.055f)},"Pin press",j);
            Tube(P(0,-.046f,-.02f),P(0,-.046f,.02f),.023f,alloy,28,.014f);
            Line(P(0,-.065f,0),P(0,-.184f,0),.027f,iron);
            Tube(P(0,-.214f,-.017f),P(0,-.214f,.017f),.042f,Steel,36,.03f);
            FinishPart("Piston "+j+" • Connecting rod",front,0,new List<V>{P(0,-.14f,.015f)},"Rod clamp",j);
        }
        return list;
    }
 }
}

