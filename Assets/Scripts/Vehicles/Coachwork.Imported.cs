using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    public bool importedBody;
    public float extraAxle;
    // Locally baked GLB surfaces. Keep the game's selectable rims, service hardware
    // and driveline. Each material run has one mechanical owner and one paint mask.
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
            Powertrain(front,belt-.055f,floor);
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