using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // Keep local Store geometry out of source control. Missing art falls back to native coachwork.
    bool StoreShell(){
        int id=car.model==13?1:car.model==15?2:0;
        if(id==0)return false;
        var data=Resources.Load<TextAsset>("LocalFleet/Shell"+id);
        if(!data)return false;
        float wheelZ=id==1?1.345f:1.32f, end=id==1?2.29f:2.32f;
        float height=Shape.height/1.31f;
        V Fit(V v){
            float z=Abs(v.z);
            z=z<=wheelZ?z*axle/wheelZ:axle+(z-wheelZ)*(l-axle)/(end-wheelZ);
            return P(v.x*w/(id==1?.95f:.96f),v.y*height,Sign(v.z)*z);
        }
        using(var reader=new BinaryReader(new MemoryStream(data.bytes))){
            V Read()=>P(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            while(reader.BaseStream.Position<reader.BaseStream.Length){
                string node=reader.ReadString(),material=reader.ReadString();
                int count=reader.ReadInt32();
                for(int i=0;i<count;i++){
                    int rgb=reader.ReadInt32();
                    V a=Read(),b=Read(),c=Read(),mid=(a+b+c)/3;
                    if(node=="Seats"||node=="SteeringWheel")continue;
                    int part=node=="DoorL"?22:node=="DoorR"?23:node=="Windshield"?26:node=="RearWindow"?27:-1;
                    bool glazed=material=="WindowsMaterial",lamp=material=="LightsMaterial";
                    bool paint=rgb==0xb14a50||rgb==0x007fff;
                    bool hood=node=="Body"&&!lamp&&mid.z>.81f&&mid.z<2.09f&&Abs(mid.x)<.59f&&mid.y>.66f;
                    if(hood)part=16;
                    int side=mid.x>0?1:0;
                    int zone=part==22?0:part==23?1:hood?2:mid.y>1.17f?9:
                        mid.z>1.98f?7:mid.z<-2?8:mid.z<-.54f?3+side:mid.z>.55f?5+side:-1;
                    int tint=glazed?Glass:lamp?(mid.z>0?Lamp:Red):paint?(zone==9?roof:body):rgb==0?Trim:rgb;
                    if(paint&&zone>=0&&car.panelColors!=null&&zone<car.panelColors.Length&&car.panelColors[zone]>0)
                        tint=car.panelColors[zone]-1;
                    Color32 color=ColorOf(tint);
                    if(paint)color.a=(byte)(zone>=0?140+zone:158);
                    V u=Fit(a),v=Fit(b),q=Fit(c);
                    var normal=V.Cross(v-u,q-u).normalized;
                    int first=indices.Count;
                    void Add(V p){indices.Add(vertices.Count);vertices.Add(p);normals.Add(normal);colors.Add(color);}
                    Add(u);Add(v);Add(q);
                    if(part>=0)Part(part,first);
                }
            }
        }
        float front=Fit(V.forward*.81f).z,back=Fit(V.back*1.25f).z,belt=.9f*height;
        Powertrain(front,.82f*height,.16f);
        OutsideCab(back,front,belt,.155f,Shape.height);
        Cage(back,front,back+.45f,front-.63f,belt,Shape.height);
        if(car.graphics!=0)foreach(int s in new[]{-1,1}){
            int start=indices.Count;
            Graphics(s,axle-r-.06f,.155f,belt);
            Part(s<0?22:23,start);
        }
        Details(back,front,back+.45f,front-.63f,belt,Shape.height,false,true,false);
        return true;
    }
 }
}
