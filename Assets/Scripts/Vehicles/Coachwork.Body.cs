using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // Cross sections run from the rocker to the center seam. Keep the axle stations fixed.
    void CityBumper(int end,float height,int finish){
        int first=vertices.Count;
        Box(P(0,height,end*(l+.038f)),P(w*1.86f,.184f,.218f),finish);
        for(int side=-1;side<=1;side+=2){
            Box(P(side*w*.914f,height,end*(l-.057f)),P(.14f,.184f,.363f),finish,Quaternion.Euler(0,-side*end*12,0));
            Box(P(side*w*.66f,height,end*(l+.15f)),P(.167f,.052f,.019f),end>0?Amber:Red);
        }
        FinishPanel(first,end>0?7:8,finish);
    }
    void Automobile(){
        bool compact=car.model==0,spider=car.model==1;
        bool bed=Is("Pickup|Truck|Hauler|Mule|Semi|Carrier|Logger|Flatbed|Plow|Sweeper|Mixer|Van")&&!Is("Panel Van|Camper");
        bool open=Is("Roadster|Convertible|Dune");
        bool rally=Is("Rally|Rocket|Stock Car|Track Car");
        bool performance=Is("GT|Muscle|Lowrider|Track Car|Roadster|Stock Car|Hot Rod");
        bool longRoof=Is("Hatch|Compact|Wagon|Panel Van|Camper|Jeep|Limousine");
        bool retro=Is("Vintage|Old Pickup|Hot Rod|Copper|Classic|Lowrider|Cruiser|Farm Truck");
        bool trail=Is("Jeep|Dune|Plow|Monster|Farm");
        bool tall=heavy||bed||trail||Is("Panel Van|Camper");
        bool forward=heavy&&Shape.front>.68f;
        float sill=heavy?.45f:trail?.36f:bed?.29f:performance?.145f:.204f;
        float waist=heavy?1.41f:tall?1.135f:performance?.86f:longRoof?1.04f:.965f;
        float top=Max(waist+.34f,Shape.height+(longRoof?.09f:performance?-.055f:.035f));
        float back=Clamp(Shape.rear*l+(longRoof?-.09f:.06f),-l+.12f,.22f);
        float front=Min(l-.49f,Shape.front*l+(forward?.19f:performance?-.06f:.105f));
        float rb=back+Min((front-back)*.46f,Shape.rake*(longRoof?.52f:performance?1.13f:.81f));
        float rf=Max(rb+.26f,front-Shape.slope*(forward?.58f:performance?1.12f:.88f));
        if(compact){
            waist=1.035f;top=1.525f;back=-1.93f;rb=-1.64f;front=.85f;rf=.14f;
            sill=.195f;
        }
        if(spider){
            waist=.917f;top=1.337f;back=-1.062f;front=.683f;rb=-.978f;rf=.124f;
            sill=.166f;
        }
        bool city=compact||spider;
        float arch=r+(trail?.108f:.055f);
        float doorMin=Max(back,-axle+arch+.02f),doorMax=Min(front,axle-arch-.02f);
        float slope=spider?.137f:compact?.152f:forward?.018f:performance?.184f:retro?.06f:.107f;
        float Deck(float z)=>waist-slope*Clamp01((z-front)/(l-front))-(longRoof?0:.045f)*Clamp01((back-z)/(l+back));
        float Width(float z)=>w*(1-(spider?.115f:compact?.09f:tall?.086f:retro?.14f:.19f)*Clamp01((Abs(z)-l+.35f)/.35f));
        var stations=new System.Collections.Generic.SortedSet<float>{-l,-l+.35f,back,doorMin,doorMax,0,front,l-.35f,l};
        for(int end=-1;end<=1;end+=2){
            if(city){
                for(int k=0;k<=12;k++)stations.Add(end*axle+arch*Cos(PI*k/12));
            }else for(int k=-4;k<=4;k++)stations.Add(end*axle+arch*k*.25f);
        }
        float Edge(float z){
            float d=Abs(Abs(z)-axle)/arch;
            if(city){
                // Polygonal wheel opening clears the widest tread, including its shoulders.
                if(d>=1)return sill;
                return r+arch*Sqrt(1-d*d);
            }
            return d>=1?sill:Max(sill,r+arch*Min(1,1.27f-1.05f*d*d));
        }
        V Section(float z,int side,int k){
            float x=side*Width(z),low=Edge(z),h=Deck(z);
            float crest=Max(h,low+.048f)+(spider?.088f:.052f)*Clamp01(1-Abs(Abs(z)-axle)/arch);
            switch(k){
                case 0:return P(x*.96f,low,z);
                case 1:return P(x,Lerp(low,crest,.18f),z);
                case 2:return P(x,Max(crest-.17f,city?Lerp(low,crest,.45f):low+.025f),z);
                case 3:return P(x*1.018f,Max(crest-.124f,city?Lerp(low,crest,.72f):low+.03f),z);
                case 4:return P(x*.91f,crest,z);
                case 5:return P(side*w*.69f,h+.024f,z);
                default:return P(0,h+.024f,z);
            }
        }
        Box(P(0,sill+.014f,0),P(1.31f*w,.035f,1.9f*l),Black);
        foreach(int side in new[]{-1,1}){
            int door=side<0?22:23,sz=side<0?0:1;
            V outDir=V.right*side;
            float prev=-l;
            foreach(float z in stations){
                if(z<=prev+.0001f||z>l)continue;
                float mid=(prev+z)*.5f;
                for(int k=0;k<6;k++){
                    if(k>=5&&mid>back&&mid<front)continue;
                    bool hood=k==5&&mid>front;
                    bool removable=k<5&&mid>doorMin&&mid<doorMax;
                    int zone=hood?2:removable?sz:mid<doorMin?3+sz:5+sz;
                    int start=indices.Count,first=vertices.Count;
                    Face(Section(prev,side,k),Section(z,side,k),Section(z,side,k+1),Section(prev,side,k+1),body,k>=4?V.up:outDir);
                    FinishPanel(first,zone,body);
                    if(k==5&&(car.graphics%2==1||rally)){
                        V Stripe(float t,float u)=>P(side*w*u,Deck(t)+.029f,t);
                        Face(Stripe(prev,.04f),Stripe(z,.04f),Stripe(z,.21f),Stripe(prev,.21f),car.graphics==0?White:accent,V.up);
                    }
                    if(hood||removable)Part(hood?16:door,start);
                }
                if(Abs(Abs(mid)-axle)<arch){
                    V a=Section(prev,side,0),b=Section(z,side,0);
                    if(city){
                        V ia=P(side*.58f,a.y,a.z),ib=P(side*.58f,b.y,b.z);
                        Face(a,b,ib,ia,Black,V.down);
                        Face(ia,ib,P(ib.x,sill,b.z),P(ia.x,sill,a.z),Trim,outDir);
                        Face(a,b,ib,ia,Trim,V.up);
                    }else Face(a,b,b-outDir*.32f,a-outDir*.32f,Black,V.down);
                    Line(a+outDir*.045f,b+outDir*.045f,trail?.102f:.052f,retro?Chrome:Trim);
                }
                if(city&&(mid>front||mid<back)){
                    V a=Section(prev,side,5),b=Section(z,side,5);
                    Face(a,b,P(side*.58f,sill,z),P(side*.58f,sill,prev),Trim,-outDir);
                }
                prev=z;
            }
            float span=doorMax-doorMin;
            int begin=indices.Count;
            foreach(float z in new[]{doorMin,doorMax})Line(P(w*side,sill+.055f,z),P(w*side,waist-.09f,z),.014f,Black);
            if(span>1.32f&&!performance&&!bed){
                float center=(doorMin+doorMax)*.5f;
                if(compact)center=0;
                Line(P(side*w,sill+.08f,center),P(side*w,waist-.13f,center),.014f,Black);
                Box(P(side*(w+.017f),waist-.195f,center+.16f),P(.045f,.034f,.17f),Chrome);
            }
            Box(P(side*(w+.017f),waist-.195f,doorMin+.18f),P(.046f,.038f,.18f),retro?Chrome:Black);
            V mirror=P(side*(w+(tall?.19f:.117f)),waist+.134f,doorMax-.12f);
            Line(P(side*w*.895f,waist-.04f,doorMax),mirror,.039f,Trim);
            if(spider)Oval(mirror,P(.104f,.059f,.072f),body,.55f);
            else Box(mirror,P(.186f,heavy?.31f:.098f,.115f),tall?Trim:body);
            if(spider)Oval(mirror-V.forward*.065f,P(.084f,.042f,.012f),Steel,.5f);
            else Box(mirror-V.forward*.061f,P(.16f,heavy?.27f:.076f,.012f),Steel);
            if(car.graphics!=0)Graphics(side,Min(doorMax,-doorMin),sill,waist);
            Part(door,begin);
            Box(P(side*w,sill+.033f,0),P(tall?.21f:.083f,.075f,(axle-arch)*2),car.kit[3]>0?body:tall?Steel:Trim);
            if(performance&&!open)for(int j=0;j<3;j++)
                Box(P(side*(w+.023f),waist-.26f,-axle+.09f*j),P(.043f,.11f,.036f),Black,Quaternion.Euler(25,0,0));
        }
        // Planar glass and a chamfered roof, with panes owned by their service assemblies.
        float half=w*(compact?.768f:tall?.836f:retro?.74f:.69f);
        V GlassPoint(int s,bool rear,bool high)=>P(s*(high?half:w*.9f),high?top:waist+.012f,rear?(high?rb:back):(high?rf:front));
        foreach(int s in new[]{-1,1}){
            bool rear=s<0;
            if(open&&rear)continue;
            V a=GlassPoint(-1,rear,false),b=GlassPoint(1,rear,false),c=GlassPoint(1,rear,true),d=GlassPoint(-1,rear,true);
            int start=indices.Count;
            Face(a,b,c,d,Glass,V.forward*s);
            Part(rear?27:26,start);
            Line(a,d,.072f,body);Line(b,c,.072f,body);Line(c,d,.066f,roof);Line(a,b,.05f,Trim);
            if(!rear)for(int k=0;k<2;k++)Line(V.Lerp(a,b,.09f+k*.44f)+V.forward*.028f,V.Lerp(a,b,.43f+k*.44f)+P(0,.05f,.02f),.017f,Black);
        }
        if(spider){
            // The wind deflector occupies the rear glass service slot on the open body.
            int screen=indices.Count;
            Face(P(-.53f,waist,back),P(.53f,waist,back),P(.53f,1.16f,back),P(-.53f,1.16f,back),Glass,V.back);
            Line(P(-.53f,1.16f,back),P(.53f,1.16f,back),.023f,Trim);
            Part(27,screen);
            Box(P(0,waist,back-.052f),P(1.36f,.091f,.17f),Trim);
            for(int side=-1;side<=1;side+=2){
                V foot=P(side*.41f,waist,back-.046f);
                V last=foot-V.right*.174f;
                for(int k=0;k<=8;k++){
                    float t=k*PI/8;
                    V next=foot+P(-.174f*Cos(t),.172f+.173f*Sin(t),0);
                    Tube(last,next,.033f,Trim,8);last=next;
                }
                Tube(last,foot+V.right*.174f,.033f,Trim,8);
                Oval(P(side*.414f,waist-.013f,back-.28f),P(.244f,.099f,.372f),body,.69f);
                int trim=indices.Count;
                Line(P(side*w*.89f,waist+.018f,back),P(side*w*.89f,waist+.018f,front),.045f,Trim);
                Part(side<0?22:23,trim);
            }
        }
        if(!open){
            int first=vertices.Count;
            if(compact){
                foreach(int side in new[]{-1,1}){
                    V A(float x,float y,float z)=>P(side*x,top+y,z);
                    Face(A(0,.075f,rb),A(half-.08f,.061f,rb),A(half-.08f,.061f,rf),A(0,.075f,rf),roof,V.up);
                    Face(A(half-.08f,.061f,rb),A(half+.018f,0,rb),A(half+.018f,0,rf),A(half-.08f,.061f,rf),roof,V.up);
                    foreach(float z in new[]{rb,rf})
                        Face(A(0,0,z),A(0,.075f,z),A(half-.08f,.061f,z),A(half+.018f,0,z),roof,V.forward*(z==rb?-1:1));
                }
                Box(P(0,top+.012f,rb-.062f),P(half*2.07f,.052f,.168f),roof);
                Box(P(0,top-.02f,rb-.141f),P(.41f,.032f,.02f),Red);
            }else Box(P(0,top+.018f,(rb+rf)*.5f),P(half*2+.064f,.074f,rf-rb+.04f),roof);
            FinishPanel(first,9,roof);
            foreach(int s in new[]{-1,1}){
                V a=GlassPoint(s,true,false),b=GlassPoint(s,false,false),c=GlassPoint(s,false,true),d=GlassPoint(s,true,true);
                int start=indices.Count;
                Face(a,b,c,d,Glass,V.right*s);
                Line(a,b,.043f,Trim);Line(d,c,.052f,roof);
                if(compact)Line(V.Lerp(a,b,InverseLerp(back,front,0)),V.Lerp(d,c,InverseLerp(rb,rf,0)),.075f,Trim);
                else if(longRoof||!performance&&!bed)Line(V.Lerp(a,b,.45f),V.Lerp(d,c,.45f),.083f,Trim);
                if(compact){
                    int pillar=indices.Count;
                    Face(a+V.right*s*.013f,V.Lerp(a,b,.116f)+V.right*s*.013f,V.Lerp(d,c,.107f)+V.right*s*.013f,d+V.right*s*.013f,body,V.right*s);
                    Part(s<0?22:23,pillar);
                }
                else if(longRoof)Line(V.Lerp(a,b,.21f),V.Lerp(d,c,.19f),.064f,body);
                Part(s<0?22:23,start);
            }
        }
        foreach(int end in new[]{-1,1}){
            float z=l*end,h=Deck(z)+.024f;
            for(int side=-1;side<=1;side+=2)for(int k=0;k<6;k++){
                V a=Section(z,side,k),b=Section(z,side,k+1);
                Face(a,b,P(b.x,sill,z),P(a.x,sill,z),body,V.forward*end);
            }
            float depth=end*(l+.036f);
            float y=h-(heavy?.264f:.166f);
            if(spider){
                V outward=V.forward*end;
                int bumper=vertices.Count;
                Oval(P(0,.344f,end*(l-.069f)),P(.849f,.17f,.203f),body,.36f);
                Oval(P(0,.191f,end*(l-.057f)),P(.824f,.047f,.216f),Trim,.34f);
                FinishPanel(bumper,end>0?7:8,body);
                if(end>0){
                    Oval(P(0,.447f,l+.081f),P(.498f,.13f,.07f),Black,.54f);
                    for(int n=-1;n<=1;n++)
                        Box(P(0,.444f+.054f*n,l+.153f),P(.79f-.09f*Abs(n),.018f,.012f),Trim);
                    Box(P(0,.684f,l+.016f),P(.086f,.047f,.036f),Chrome);
                }else{
                    Box(P(0,.572f,-l-.02f),P(.45f,.142f,.06f),Black);
                    Box(P(0,.572f,-l-.054f),P(.384f,.108f,.015f),White);
                    Box(P(0,h-.017f,-l+.035f),P(1.29f,.039f,.19f),roof);
                }
                foreach(int side in new[]{-1,1}){
                    V lens=P(side*.582f,end>0?.642f:.678f,l*end);
                    Tube(lens,lens+outward*.046f,.124f,Trim,12);
                    Tube(lens+outward*.047f,lens+outward*.062f,.102f,end>0?Chrome:Black,12);
                    Tube(lens+outward*.063f,lens+outward*.066f,.084f,end>0?Lamp:Red,12);
                    V small=lens+P(-side*.182f,-.015f,0);
                    Tube(small,small+outward*.035f,.049f,Trim,10);
                    Tube(small+outward*.036f,small+outward*.042f,.038f,Amber,10);
                    if(end<0)Tube(P(side*.58f,.2f,-l+.12f),P(side*.58f,.2f,-l-.163f),.054f,Chrome,12,.042f);
                }
                continue;
            }
            if(compact){
                Box(P(0,y,depth),P(w*1.79f,.215f,.088f),Trim);
                if(end>0){
                    for(int i=-1;i<=1;i++)Box(P(0,y+i*.049f,l+.085f),P(.77f,.022f,.02f),Black);
                    Box(P(0,y,l+.109f),P(.088f,.072f,.027f),Chrome,Quaternion.Euler(0,0,45));
                    Box(P(0,.477f,l+.045f),P(1.33f,.133f,.105f),Trim);
                }else{
                    Box(P(0,y,-l-.089f),P(.46f,.133f,.022f),White);
                    Box(P(0,y+.103f,-l-.093f),P(.17f,.036f,.041f),Black);
                }
                foreach(int side in new[]{-1,1}){
                    V lamp=P(side*.584f,y,depth+end*.048f);
                    Box(lamp,P(.354f,.177f,.041f),Black);
                    Box(lamp+V.forward*end*.023f,P(.312f,.14f,.026f),end>0?Lamp:Red);
                    Box(lamp+P(side*.134f,0,end*.04f),P(.054f,.135f,.018f),Amber);
                    Box(lamp+P(-side*.109f,0,end*.04f),P(.017f,.144f,.015f),Trim);
                    if(end<0&&side==-1)Tube(P(-.57f,.2f,-l+.09f),P(-.57f,.2f,-l-.16f),.044f,Steel,10,.035f);
                }
                CityBumper(end,.324f,Trim);
                if(end>0)Box(P(0,.33f,l+.16f),P(.39f,.114f,.022f),White);
                continue;
            }
            Box(P(0,y,depth),P(w*1.62f,heavy?.4f:.207f,.078f),Trim);
            if(end>0){
                bool bars=tall||retro;
                for(int i=-3;i<=3;i++)Box(P(bars?i*w*.115f:0,y+(bars?0:i*.024f),l+.082f),bars?P(.024f,heavy?.37f:.185f,.024f):P(w*.86f,.011f,.02f),bars?Chrome:Steel);
                Box(P(0,y,l+.099f),P(.12f,.061f,.025f),accent);
            }
            foreach(int side in new[]{-1,1}){
                V p=P(side*w*.64f,y,depth+end*.054f);
                if((retro||trail)&&end>0){
                    Tube(p,p+V.forward*.056f,.132f,Chrome,8);
                    Tube(p+V.forward*.057f,p+V.forward*.071f,.107f,Lamp,8);
                }else{
                    int units=performance?3:heavy?2:1;
                    for(int j=0;j<units;j++)
                        Box(p+V.right*side*w*.34f*((j+.5f)/units-.5f),P(.315f*w/units,performance?.071f:tall?.164f:.11f,.035f),end>0?Lamp:Red);
                }
                Box(p+P(side*w*.18f,-.074f,0),P(.05f,.04f,.035f),Amber);
                if(end<0)Tube(P(side*w*.56f,sill,-l+.16f),P(side*w*.56f,sill,-l-.18f),.061f,Chrome,8,.044f);
            }
            BumperSkin(end,sill+.096f,retro?Chrome:Trim);
            Box(P(0,sill+.092f,end*(l+.153f)),P(.39f,.114f,.022f),White);
        }
        if(trail||rally)for(int j=-1;j<=1;j+=2){
            V p=P(j*.29f,sill+.245f,l+.126f);
            Tube(p,p+V.forward*.081f,.11f,Black,8);
            Tube(p+V.forward*.082f,p+V.forward*.088f,.082f,Lamp,8);
        }
        Powertrain(front,Deck(l),sill);
        OutsideCab(back,front,waist,sill,top);
        Cage(back,front,rb,rf,waist,top);
        Details(back,front,rb,rf,waist,top,bed,performance,false);
    }
 }
}
