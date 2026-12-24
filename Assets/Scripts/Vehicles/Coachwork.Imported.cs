using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    public bool importedBody;
    public float extraAxle;
    // Locally baked GLB surfaces. Keep the game's selectable rims, service hardware
    // and driveline. Each material run has one mechanical owner and one paint mask.
    // Keep the GT cabin and windshield frame. Replace the donor nose and
    // solid intake insert with panels fitted to the playable axle and engine.
    static bool GtNoseTriangle(int owner,V a,V b,V c){
        if(owner==16)return true;
        if(owner>=0)return false;
        float far=Mathf.Max(a.z,b.z,c.z);
        if(far<=.81f)return false;
        if(Mathf.Min(a.y,b.y,c.y)>.645f&&Mathf.Max(Mathf.Abs(a.x),Mathf.Abs(b.x),Mathf.Abs(c.x))>.87f)return true;
        return far>1.33f||Mathf.Min(a.y,b.y,c.y)<.65f;
    }
    void ThunderboltNose(){
        const float half=.565f;
        float Height(float z)=>.748f-.165f*Mathf.Clamp01((z-1.31f)/.68f);
        foreach(int side in new[]{-1,1}){
            V X=V.right*side;
            int mirror=indices.Count;
            V mount=P(side*.934f,.787f,.66f);
            Line(P(side*.773f,.674f,.604f),mount,.037f,Trim);
            Oval(mount,P(.105f,.054f,.07f),body,.52f);
            Oval(mount-V.forward*.064f,P(.083f,.039f,.013f),Steel,.46f);
            Part(side<0?22:23,mirror);
            int first=vertices.Count;
            V last=V.zero,lip=V.zero,shoulder=V.zero,rail=V.zero;
            for(int k=-1;k<=15;k++){
                float t=Mathf.Clamp(k,0,12)*Mathf.PI/12;
                float z=k<0?.805f:k==13?1.67f:k==14?1.84f:k==15?1.99f:axle-.404f*Mathf.Cos(t);
                float y=k<0||k>12?.212f:r+.404f*Mathf.Sin(t);
                float flare=Mathf.Sin(t);
                float x=k<0?.82f:k==15?.768f:k==14?.874f:.926f;
                V a=P(side*x,y,z);
                float high=Mathf.Max(Height(z)+.055f*flare,y+.065f);
                V b=P(side*x,k<0?.566f:high-.052f,z);
                V c=P(side*(x-.095f),high,z);
                V e=P(side*half,Mathf.Min(Height(z),.689f+.12f*(z-.805f)),z);
                if(k>=0){
                    Face(last,a,b,lip,body,X);
                    Face(lip,b,c,shoulder,body,X+V.up);
                    Face(shoulder,c,e,rail,body,V.up);
                }
                last=a;lip=b;shoulder=c;rail=e;
            }
            FinishPanel(first,side<0?5:6,body);
            for(int k=0;k<12;k++){
                V Arch(int i,float width){
                    float angle=i*Mathf.PI/12;
                    return P(side*width,r+.404f*Mathf.Sin(angle),axle-.404f*Mathf.Cos(angle));
                }
                V a=Arch(k,.927f),b=Arch(k+1,.927f);
                Face(a,b,Arch(k+1,.575f),Arch(k,.575f),Black,V.down);
                Line(a,b,.029f,Trim);
            }
            Face(P(side*half,.178f,.81f),P(side*half,.178f,1.99f),rail,P(side*half,.748f,1.31f),Trim,-X);
            Face(P(side*half,.178f,.81f),P(side*half,.748f,1.31f),P(side*half,.748f,.81f),P(side*half,.178f,.81f),Trim,-X);
            int start=indices.Count;first=vertices.Count;
            Face(P(0,.748f,1.31f),P(side*half,.748f,1.31f),rail,P(0,.583f,1.99f),body,V.up);
            FinishPanel(first,2,body);
            Line(P(side*half,.748f,1.31f),rail,.009f,Trim);
            if(car.kit[8]>0){
                for(int i=0;i<3;i++){
                    float z=1.435f+i*.072f;
                    Box(P(side*.394f,Height(z)+.005f,z),P(.18f,.012f,.04f),Trim,Quaternion.Euler(13.64f,0,0));
                }
            }
            Part(16,start);
            first=vertices.Count;
            Face(P(0,.583f,1.99f),rail,P(side*half,.15f,1.99f),P(0,.15f,1.99f),body,V.forward);
            Face(rail,shoulder,lip,last,body,V.forward);
            Face(rail,last,P(side*half,.15f,1.99f),rail,body,V.forward);
            FinishPanel(first,7,body);
            V lamp=P(side*.574f,.464f,2.002f);
            Box(lamp,P(.375f,.118f,.04f),Black);
            Box(lamp+V.forward*.022f,P(.312f,.045f,.012f),Lamp);
            Box(lamp+P(side*.161f,0,.024f),P(.024f,.084f,.014f),Amber);
            Box(P(side*.626f,.29f,2.004f),P(.247f,.138f,.045f),Trim);
            for(int i=-1;i<=1;i++)Box(P(side*.626f,.29f+i*.037f,2.031f),P(.221f,.013f,.018f),Black);
        }
        Box(P(0,.718f,1.259f),P(half*2,.052f,.102f),Trim);
        Box(P(0,.482f,1.219f),P(half*2,.46f,.036f),Trim);
        Box(P(0,.298f,2.006f),P(.891f,.188f,.051f),Black);
        for(int i=-2;i<=2;i++)Box(P(0,.298f+i*.033f,2.034f),P(.853f,.012f,.012f),Trim);
        Oval(P(0,.162f,1.883f),P(.846f,.042f,.197f),Trim,.28f);
        Box(P(0,.488f,2.004f),P(.075f,.042f,.025f),Chrome);
    }
    bool DownloadedShell(){
        var asset=car.siteTruck?null:Resources.Load<TextAsset>("ScoutShell"+car.model);
        if(!asset)asset=Resources.Load<TextAsset>("LocalFleet/Online"+(car.siteTruck?"Site":car.model.ToString()));
        if(!asset)return false;
        importedBody=true;
        using(var rd=new BinaryReader(new MemoryStream(asset.bytes))){
            float back=rd.ReadSingle(),front=rd.ReadSingle(),belt=rd.ReadSingle(),top=rd.ReadSingle(),floor=rd.ReadSingle(),span=rd.ReadSingle();
            extraAxle=rd.ReadSingle();
            int groups=rd.ReadInt32();
            bool wind=false,rear=false;
            V Point()=>P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
            for(int group=0;group<groups;group++){
                int owner=rd.ReadSByte(),mask=rd.ReadSByte(),col=rd.ReadInt32(),count=rd.ReadInt32();
                int begin=indices.Count,first=vertices.Count;
                wind|=owner==26;rear|=owner==27;
                int rgb=col==-1?body:col==-2?roof:col==-3?Glass:col==-5?(car.bike[0]==2?Black:Steel):col;
                if(owner==24&&bike&&car.kit[17]!=0)rgb=0x86242c;
                var tint=ColorOf(rgb);
                if(col==-1)tint.a=158;
                for(int j=0;j<count;j++){
                    V a=Point(),b=Point(),c=Point();
                    if(car.model==23&&GtNoseTriangle(owner,a,b,c))continue;
                    V normal=V.Cross(b-a,c-a).normalized;
                    int start=vertices.Count;
                    vertices.Add(a);vertices.Add(b);vertices.Add(c);
                    for(int k=0;k<3;k++){indices.Add(start+k);normals.Add(normal);colors.Add(tint);}
                }
                if(mask>=0)FinishPanel(first,mask,rgb);
                if(owner>=0)Part(owner,begin);
            }
            if(bike){
                int trim=car.bike[0]==2?Black:car.bike[2]>0?Chrome:Steel;
                V a=P(.155f,.32f,.08f),b=P(.207f,.273f,-.22f),c=P(.21f,.427f,-axle-.105f);
                Tube(a,b,.035f,trim,10);
                Tube(b,c,car.bike[0]>0?.079f:.046f,trim,10,.026f);
                if(car.bike[1]>0)foreach(int s in new[]{-1,1})Box(P(s*.158f,.625f,-.39f),P(.023f,.048f,.22f),accent);
                return true;
            }
            float rb=back+.21f,rf=front-.32f;
            void Pane(float z,float upper,int id){
                int start=indices.Count;
                Face(P(-span*.75f,belt,z),P(span*.75f,belt,z),P(span*.67f,top-.045f,upper),P(-span*.67f,top-.045f,upper),Glass,id==26?V.forward:V.back);
                Part(id,start);
            }
            if(!wind)Pane(front,rf,26);
            if(!rear&&car.model==14)Pane(back,rb,27);
            if(car.model==23){
                ThunderboltNose();
                Powertrain(1.28f,.611f,.164f);
            }else Powertrain(front,belt-.055f,floor);
            OutsideCab(back,front,belt,floor,top,0,car.model==5||car.model==10||car.model==9?.55f:0);
            Cage(back,front,rb,rf,belt,top);
            if(car.graphics!=0)foreach(int s in new[]{-1,1}){
                int start=indices.Count;
                Graphics(s,axle-r-.06f,floor,belt);Part(s<0?22:23,start);
            }
            if(car.model==14){
                foreach(int s in new[]{-1,1}){
                    V shoulder=P(s*1.075f,1.28f,.32f),elbow=P(s*1.12f,1.72f,2.75f),tip=P(s*1.12f,.55f,3.52f);
                    Hydraulic(shoulder,elbow,body);Hydraulic(elbow,tip,body);
                }
                Bucket(P(0,.435f,3.754f),2.68f);
            }
            if(car.model==64){
                foreach(int s in new[]{-1,1}){
                    Line(P(.9f*s,.42f,-1.6f),P(.9f*s,.42f,1.6f),.124f,Steel);
                    Line(P(.9f*s,.57f,-1.2f),P(.9f*s,.57f,1.2f),.116f,Trim);
                }
            }
            if(car.model==68||car.model==49){
                foreach(int s in new[]{-1,1}){
                    V hub=P(s*1.07f,.072f,3.07f);
                    Tube(hub,hub+V.up*.13f,.38f,Black,18);
                    Tube(hub+V.up*.13f,hub+V.up*.18f,.327f,Steel,18);
                    Line(hub+V.up*.18f,P(s*.75f,.62f,2.90f),.08f,Trim);
                }
            }
            bool cargo=car.model==48||car.model==50||car.model==51||car.model==66||car.model==67||car.model==69;
            float deck=cargo?UnityEngine.Mathf.Min(belt,2*r+.08f):belt;
            if(cargo)foreach(int s in new[]{-1,1})
                Box(P(s*w*.42f,deck-.135f,(-l+UnityEngine.Mathf.Min(back-.06f,-.05f))*.5f),P(.16f,.27f,l+UnityEngine.Mathf.Min(back-.06f,-.05f)),Steel);
            Details(back,front,rb,rf,deck,top,cargo,false,false,true);
            return true;
        }
    }
 }
}