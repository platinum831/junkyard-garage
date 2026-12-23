using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        void Automobile(){
            bool sports=Is("Sport|GT|Rocket|Muscle|Interceptor|Roadster|Lowrider|Stock Car|Convertible|Hot Rod|Track Car|Thunderbolt");
            bool van=Is("Van|Camper|Ice Cream|Food Truck|Mail Truck");
            bool pickup=Is("Pickup|Hauler|Farm Truck|Monster|Snow Plow|Utility Truck");
            
            bool open=Is("Roadster|Convertible|Dune");
            bool classic=Is("Classic|Compact|Vintage|Old Pickup|Cruiser|Hot Rod|Rusty|Farm|Lowrider");
            bool utility=heavy||van||pickup;
            bool machine=Is("Excavator|Backhoe|Skid Steer|Cement Mixer");
            bool fast=Is("Sport Coupe|Super GT|Thunderbolt|Rally Rocket|Track Car|Roadster|Interceptor");
            bool rounded=Shape.face==0;
            float belt=heavy?1.37f:pickup||van?1.12f:sports?.88f:.995f;
            float roofY=Max(Shape.height,belt+(open?.418f:.469f));
            float sill=heavy?.43f:pickup?.32f:sports?.155f:.225f;
            float rear=l*Shape.rear,front=l*Shape.front;
            float rearTop=rear+Shape.rake,frontTop=front-Shape.slope;
            float rz=Max(.18f,r+.065f);
            float Haunch(float z)=>Exp(-Pow((Abs(z)-axle)/.49f,2));
            float Side(float z)=>w*(1-.148f*Pow(Abs(z/l),9))+(pickup?.11f:fast?.069f:.043f)*Haunch(z);
            float Deck(float z)=>belt-(z>front?(fast?.209f:rounded?.113f:.074f)*Pow((z-front)/(l-front),1.7f):.055f*Pow(Max(0,-z/l),6));
            float Cut(float z){
                float d=Abs(Abs(z)-axle);
                return d>=rz?sill:r+Sqrt(Max(0,rz*rz-d*d));
            }
            V[] Ring(float z,int side){
                float x=Side(z)*side,h=Deck(z),low=Cut(z);
                float bump=(pickup?.118f:fast?.116f:.044f)*Haunch(z)+(rounded?.085f:0)*Pow(Max(0,z/l),4);
                float shoulder=h+bump;
                float cut=Max(low+.018f,shoulder-.2f);
                return new[]{P(x*.962f,low,z),P(x*.992f,Lerp(low,cut,.34f),z),P(x,cut,z),
                    P(x*.996f,shoulder-.144f,z),P(x*.972f,shoulder-.086f,z),P(x*.931f,shoulder-.043f,z),
                    P(x*.873f,shoulder-.014f,z),P(x*.80f,shoulder,z),P(x*.68f,h+.012f+bump*.54f,z),
                    P(x*.52f,h+.026f,z),P(x*.27f,h+.04f,z),P(0,h+.046f,z)};
            }
            Box(P(0,sill+.025f,0),P(w*1.29f,.048f,l*1.90f),Black);
            float doorRear=Max(rear,-axle+rz+.02f),doorFront=Min(front,axle-rz-.02f);
            bool bonnet=true;
            int bodyStart=vertices.Count;
            foreach(int side in new[]{-1,1}){
                var outDir=V.right*side;
                var zs=new System.Collections.Generic.List<float>{-l,-l+.09f,-l+.27f,0,l-.27f,l-.09f,l,front,rear,doorRear,doorFront};
                for(int j=1;j<64;j++)zs.Add(l*(j/32f-1));
                for(int a=-1;a<=1;a+=2){
                    float z0=a*axle;
                    for(int j=0;j<=18;j++)zs.Add(z0+Clamp(Cos(PI*j/18),-.9999f,.9999f)*rz);
                    zs.Add(z0+rz+.002f);zs.Add(z0-rz-.002f);
                    for(int j=0;j<18;j++){
                        float a1=j*PI/18,a2=(j+1)*PI/18;
                        V Arch(float angle,float radius,float extra){
                            float z=z0+Cos(angle)*radius;
                            return P(side*(Side(z)+extra),r+Sin(angle)*radius,z);
                        }
                        float flare=car.kit[7]>0?.09f:.018f;
                        Face(Arch(a1,rz,flare),Arch(a2,rz,flare),Arch(a2,rz+.039f,flare),Arch(a1,rz+.039f,flare),utility?Trim:Mix(body,White,.12f),outDir);
                        Face(Arch(a1,rz,flare),Arch(a2,rz,flare),Arch(a2,rz,-.31f),Arch(a1,rz,-.31f),Black,P(0,-Sin(a1),-Cos(a1)));
                    }
                }
                int startSkin=vertices.Count;zs.Sort();for(int j=1;j<zs.Count;j++){
                    float from=zs[j-1],to=zs[j];if(to-from<.00001f)continue;
                    var a=Ring(from,side);var b=Ring(to,side);
                    float mid=(from+to)*.5f;
                    bool cabin=mid>=rear&&mid<=front;
                    for(int k=0;k<a.Length-1;k++){
                        if(cabin&&k>=7)continue;
                        int begin=indices.Count;
                        int col=body;
                        Face(a[k],b[k],b[k+1],a[k+1],col,outDir+V.up);
                        int zone=bonnet&&mid>=front&&k>=8?2:mid>=doorRear&&mid<=doorFront&&k>0?(side<0?0:1):mid<doorRear&&k>0&&k<=7?(side<0?3:4):mid>doorFront&&k<=7?(side<0?5:6):-1;
                        if(zone>=0&&indices.Count>begin){
                            int mix=car.panelColors!=null&&zone<car.panelColors.Length?car.panelColors[zone]:0;
                            Color32 coat=ColorOf(mix==0?body:mix-1);
                            coat.a=(byte)(140+zone);
                            for(int v=begin;v<indices.Count;v++)colors[indices[v]]=coat;
                        }
                        if(bonnet&&mid>=front&&k>=8)Part(16,begin);
                        else if(mid>=doorRear&&mid<=doorFront&&k>0)Part(side<0?22:23,begin);
                    }
                    if(!cabin&&((car.graphics&1)!=0||Is("Stock Car|Rally|Track Car"))){
                        int stripe=indices.Count;
                        V Stripe(float z,float t)=>V.Lerp(Ring(z,side)[11],Ring(z,side)[10],t)+V.up*.006f;
                        Face(Stripe(from,.09f),Stripe(to,.09f),Stripe(to,.78f),Stripe(from,.78f),accent,V.up);
                        if(bonnet&&mid>=front)Part(16,stripe);
                    }
                }
                Smooth(startSkin);
                for(int end=-1;end<=1;end+=2){
                    var face=Ring(l*end,side);
                    int cap=vertices.Count;
                    for(int k=0;k<face.Length-1;k++){
                        V q=face[k],p=face[k+1];
                        for(int j=0;j<10;j++){
                            V Layer(V v,float t)=>P(v.x,Lerp(sill,v.y,t),v.z);
                            Face(Layer(q,j*.1f),Layer(p,j*.1f),Layer(p,(j+1)*.1f),Layer(q,(j+1)*.1f),body,V.forward*end);
                        }
                    }
                    Smooth(cap);
                }
                float rocker=axle-rz-.03f;
                Box(P(w*side,sill+.042f,0),P(.06f,.085f,rocker*2),car.kit[3]>0?body:Trim);
                if(utility)Box(P((w+.07f)*side,sill-.01f,0),P(.19f,.05f,rocker*1.8f),Steel);
                int trimStart=indices.Count;
                float frontDoor=Min(front-.03f,rocker);
                float backDoor=Max(rear+.04f,-rocker);
                float split=Lerp(backDoor,frontDoor,.46f);
                bool single=(sports||pickup||heavy||Is("Compact|Rusty Hatch|Pocket|Jeep"))&&!Is("Crew|Wagon|Interceptor");
                foreach(float z in single?new[]{frontDoor,backDoor}:new[]{frontDoor,backDoor,split}){
                    Line(P(side*Side(z)*.977f,sill+.08f,z),P(side*Side(z),belt-.20f,z),.013f,Trim);
                    Line(P(side*Side(z),belt-.2f,z),P(side*Side(z),belt-.10f,z),.013f,Trim);
                }
                foreach(float z in single?new[]{backDoor+.16f}:new[]{backDoor+.16f,split+.16f}){
                    Oval(P(side*Side(z),belt-.162f,z),P(.026f,.038f,.115f),Trim,.67f);
                    Oval(P(side*(Side(z)+.029f),belt-.15f,z),P(.019f,.014f,.086f),classic||utility?Chrome:body,.45f);
                }
                // The stem, cap, bezel and mirror all travel with the removable door.
                V mirror=P(side*(w+(utility?.215f:.151f)),belt+(utility?.212f:.154f),front-.25f);
                V foot=P(side*w*.875f,belt+.026f,front-.15f);
                float mw=classic?.086f:.132f,mh=utility?.14f:classic?.086f:.073f;
                float shape=classic?1f:utility?.42f:.65f;
                Oval(foot,P(.062f,.04f,.095f),Trim,.52f);
                Tube(foot,mirror,.021f,classic?Chrome:Black,10);
                if(utility)Tube(foot-V.forward*.093f,mirror-V.up*.079f,.016f,Trim,10);
                Oval(mirror,P(mw,mh,.083f),classic?Chrome:utility?Trim:body,shape);
                Oval(mirror-V.forward*.054f,P(mw*.99f,mh*.99f,.04f),Black,shape);
                Oval(mirror-V.forward*.081f,P(mw*.9f,mh*.87f,.019f),Steel,shape);
                if(!classic)Oval(mirror+P(side*mw*.44f,0,.073f),P(mw*.44f,.008f,.012f),0xd8e3df,.54f);
                if(classic||utility)Line(P(side*w*1.01f,belt-.233f,-rocker),P(side*w*1.01f,belt-.233f,rocker),.025f,Chrome);
                if(car.graphics!=0)Graphics(side,rocker,sill,belt);
                Part(side<0?22:23,trimStart);
            }
            // Sweep panel ends around the lamps and tuck the lower valance under the chassis.
            for(int i=bodyStart;i<vertices.Count;i++){
                V p=vertices[i];float u=Clamp01((Abs(p.z)-l+.36f)/.36f);
                float x=p.x/w,low=Clamp01((sill+.18f-p.y)/.18f);
                float curve=.018f-.26f*Pow(x,4)-.117f*low*low;
                p.z+=Sign(p.z)*curve*u*u;
                vertices[i]=p;
                var n=normals[i];
                if(Abs(n.z)>.72f)normals[i]=(n+P(x*x*x*1.06f,-low,0)).normalized;
            }
            // Fine shut lines around the hood. Follow its crowned surface.
            foreach(int side in new[]{-1,1}){
                V Seam(float t){
                    float z=Lerp(front+.094f,l-.094f,t);float x=side*Side(z)*.519f;
                    return P(x,Deck(z)+.027f,z);
                }
                if(!heavy)Arc(Seam,.004f,Trim,22);
            }
            OutsideCab(rear,front,belt,sill,roofY);
            if(l-front>.47f)Powertrain(front,Min(Deck(l),belt),sill);
            else{
                int startMotor=indices.Count;
                Box(P(0,belt-.303f,l-.274f),P(w*.95f,.41f,.436f),Steel);
                for(int j=-4;j<=4;j++)Box(P(j*.086f,belt-.098f,l-.19f),P(.043f,.05f,.156f),Trim);
                Part(17,startMotor);
            }
            Greenhouse(rear,front,rearTop,frontTop,belt,roofY,open,classic);
            Cage(rear,front,rearTop,frontTop,belt,roofY);
            if(!rounded)Signature(Deck(l),sill);
            if(rounded)SoftNose(Deck(l),sill,pickup,classic,fast);
            RearLights(belt,sill,sports);
            Details(rear,front,rearTop,frontTop,belt,roofY,pickup,sports,machine);
        }
        void RearLights(float belt,float sill,bool sport){
            for(int a=-1;a<=1;a+=2){
                float tailY=belt-.207f;
                V Tail(float t,float depth)=>P(a*w*t,tailY,-l-.038f+.26f*Pow(t,4)-depth);
                for(int j=0;j<12;j++){
                    float t=.37f+j*.041f;
                    Line(Tail(t,0),Tail(t+.043f,0),.139f,Trim);
                }
                for(int j=0;j<3;j++){
                    float t=.401f+j*.151f;
                    if(sport){
                        foreach(float y in new[]{-.025f,.025f})
                            Arc(u=>Tail(t+u*.131f,.075f)+V.up*y,.016f,j==2&&y<0?Amber:Red,6);
                    }else{
                        for(int k=0;k<5;k++){
                            V start=Tail(t+k*.026f,.076f);
                            Line(start-V.up*.035f,start+V.up*.035f,.016f,j==2?Amber:Red);
                        }
                    }
                }
                if(a==1||sport){
                    var p=P(w*.61f*a,sill+.018f,-l);
                    Tube(p,p+V.back*.14f,.054f,Steel,24);
                    Tube(p+V.back*.14f,p+V.back*.175f,.061f,Chrome,32,.052f);
                    Tube(p+V.back*.141f,p+V.back*.144f,.052f,Black,24);
                }
            }
            Box(P(0,belt-.207f,-l-.027f),P(w*.715f,.128f,.043f),Trim);
            Box(P(0,belt-.207f,-l-.053f),P(.198f,.047f,.018f),Chrome);
        }
    }
}




