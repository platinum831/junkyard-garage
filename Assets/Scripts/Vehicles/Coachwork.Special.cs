using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        internal Mesh TipBody(bool tail){
            if(tail)Box(P(0,-.33f,0),P(2.13f,.66f,.1f),body);
            else{
                Box(P(0,.035f,1.61f),P(2.15f,.085f,3.22f),Steel);
                Box(P(0,.35f,3.18f),P(2.18f,.7f,.1f),body);
                foreach(int side in new[]{-1,1}){
                    Box(P(side*1.07f,.35f,1.61f),P(.115f,.7f,3.22f),body);
                    for(int j=0;j<6;j++)Box(P(side*1.14f,.36f,.1f+j*.6f),P(.05f,.7f,.064f),Steel);
                }
            }
            return Finish(tail?"Tailgate":"Hydraulic tipping body");
        }
        void Graphics(int side,float half,float sill,float belt){
            for(int k=0;k<10;k++){
                if((car.graphics&(1<<k))==0)continue;
                for(int j=0;j<16;j++){
                    float t=j/15f,z=Lerp(-half,half,t),y=Lerp(sill,belt,.39f);
                    float h=.075f;int color=accent;
                    switch(k){
                        case 1:case 7:h=.03f+t*(.08f+.18f*Abs(Sin(t*11)));color=j>10?Amber:Red;break;
                        case 2:y+=j%2*.092f;color=j%2==0?White:Black;break;
                        case 3:case 6:y+=.103f*Sin(j*46);color=k==3?0x4c2c1b:j%2==0?0x344738:0xa5a275;break;
                        case 4:color=j<6?OrangePaint:j<12?Amber:White;break;
                        case 5:y+=.18f*(t*2-Floor(t*2));break;
                        case 8:if(j%3!=0)continue;h=.123f;break;
                        case 9:y+=.088f*Sin(t*PI*2);break;
                    }
                    Box(P(side*((car.model==5?.754f:w)+.009f+.002f*k),y,z),P(.019f,h,2*half/15),color);
                }
            }
        }
        const int OrangePaint=0xee5429;
        void Details(float back,float front,float bt,float ft,float belt,float high,bool pickup,bool sport,bool machine,bool imported=false){
            bool Kit(int i)=>car.kit[i]>0;
            if((pickup||heavy&&!imported)&&!car.siteTruck&&car.model!=14&&car.model!=8&&car.model!=38&&car.model!=37){
                float end=Min(back-.06f,-.05f);
                float len=l+end,mid=-l+len*.5f;
                Box(P(0,belt+.027f,mid),P(w*1.7f,.066f,len),Trim);
                for(int i=-5;i<=5;i++)Box(P(i*w*.14f,belt+.066f,mid),P(.042f,.029f,len),Steel);
                foreach(int side in new[]{-1,1})Box(P(side*w*.85f,belt+.1f,mid),P(.13f,.2f,len),body);
                Box(P(0,belt+.1f,-l+.045f),P(w*1.75f,.2f,.11f),body);
                if(Kit(14))Box(P(0,belt+.34f,end-.39f),P(w*1.5f,.55f,.62f),Steel);
                if(Kit(15)||Kit(16))foreach(int s in new[]{-1,1}){
                    Line(P(s*w*.8f,belt,end),P(s*w*.8f,high,end),.065f,Trim);
                    Box(P(0,high,end),P(w*1.7f,.08f,.08f),Kit(16)?Lamp:Trim);
                }
                if(car.model==31){
                    for(int side=-1;side<=1;side+=2){
                        Box(P(side*(w-.09f),belt+.34f,mid),P(.12f,.68f,len),body);
                        for(int j=0;j<6;j++)Box(P(side*(w-.016f),belt+.34f,-l+.12f+j*(len-.24f)/5),P(.046f,.68f,.067f),Steel);
                    }
                    foreach(float z in new[]{-l+.065f,end-.065f})
                        Box(P(0,belt+.34f,z),P(2*w-.16f,.68f,.12f),body);
                }else if(Is("Logging|Logger")){
                    for(int s=-1;s<=1;s+=2)foreach(float z in new[]{-l+.22f,end-.21f})
                        Box(P(s*w*.84f,belt+.76f,z),P(.092f,1.53f,.09f),Steel);
                    for(int row=0;row<3;row++)for(int i=0;i<4-row;i++){
                        var p=P((i-1.5f+row*.5f)*.404f,belt+.33f+row*.36f,-l-.06f);
                        Tube(p,p+V.forward*len,.2f,0x623621);
                        Tube(p,p-V.forward*.01f,.173f,0xc8955f);
                    }
                }else if(Is("Carrier")){
                    for(int s=-1;s<=1;s+=2){
                        var a=P(s*w*.76f,belt+.25f,-l-.23f);
                        var b=P(s*w*.76f,high+.32f,end);
                        Line(a,b,.14f,Steel);
                        Line(b,P(b.x,b.y,ft),.14f,Steel);
                        Line(b,P(b.x,belt,end),.107f,body);
                        for(int j=0;j<16;j++)Box(V.Lerp(a,b,j/16f),P(.53f,.084f,len/15),Trim);
                    }
                }else if(Is("Sweeper")){
                    Oval(P(0,belt+.74f,mid),P(w,.76f,len*.49f),body,.28f);
                    for(int s=-1;s<=1;s+=2){
                        var p=P(s*w,.068f,l+.16f);
                        Tube(p,p+V.up*.16f,.414f,Black,32);
                        Tube(p+V.up*.16f,p+V.up*.213f,.365f,Amber,32);
                        Line(p+V.up*.22f,P(s*w*.66f,.69f,l),.11f,Steel);
                    }
                }else if(Is("Semi|Highway Hauler")){
                    Tube(P(0,belt+.092f,mid),P(0,belt+.225f,mid),.55f,Trim,32);
                    Oval(P(0,(high+belt)/2,end-.41f),P(w*.91f,(high-belt)*.55f,.46f),body,.26f);
                }else if(Is("Mixer")){
                    Oval(P(0,belt+1,mid),P(.91f,.91f,len*.52f),White,.84f);
                    for(int i=-1;i<=1;i++)Tube(P(0,belt+1,mid+i*.42f),P(0,belt+1,mid+i*.42f+.12f),.93f,body,32);
                }else if(Is("Tanker")){
                    Tube(P(0,belt+1,-l+.02f),P(0,belt+1,end-.04f),.86f,Chrome,24);
                    for(int i=0;i<3;i++)Tube(P(0,belt+1,-l+.29f+i*len*.36f),P(0,belt+1,-l+.39f+i*len*.36f),.88f,body,24);
                }else if(machine||Is("Tow Truck|Iron Mule")){
                    var a=P(0,belt+.25f,mid+.75f);var b=P(0,belt+2.03f,mid-.2f);var tip=P(0,belt+1.5f,-l-.06f);
                    Tube(a-V.up*.08f,a+V.up*.24f,.66f,Trim);
                    Line(a,b,.28f,body);Line(b,tip,.22f,body);
                    foreach(int j in new[]{-1,1})Tube(a+P(j*.21f,0,-.48f),b+P(j*.21f,-.27f,0),.064f,Chrome);
                    Line(tip,tip-V.up*.8f,.036f,Black);Box(tip-V.up*.88f,machine?P(1.35f,.5f,.58f):P(.16f,.19f,.14f),Trim);
                }else if(Is("Box Truck|Mail Truck|Delivery|Food Truck|Ice Cream|Camper|Fire Truck|Garbage|Dump|Gobbler")){
                    float height=Is("Dump|Gobbler")?1:1.83f;
                    Box(P(0,belt+height*.5f,mid),P(2*w,height,len),Is("Fire|Garbage|Dump")?body:White);
                    for(int j=-1;j<=1;j+=2){
                        for(int k=0;k<9;k++)Box(P(j*w,belt+height*.5f,-l+.075f+(len-.15f)*k/8),P(.053f,height,.049f),Steel);
                        Box(P(j*(w+.018f),belt+.34f,mid),P(.046f,.18f,len),body);
                    }
                    Box(P(0,belt+height*.5f,-l-.022f),P(w*1.78f,height*.89f,.06f),Steel);
                    for(int j=0;j<8;j++)Box(P(0,belt+height*(.1f+j*.11f),-l-.06f),P(w*1.77f,.019f,.036f),Trim);
                    if(Is("Food|Ice Cream|Mail"))foreach(int side in new[]{-1,1}){
                        Box(P(side*(w+.04f),belt+1.05f,mid),P(.054f,.69f,len*.78f),Glass);
                        Box(P(side*(w+.09f),belt+1.44f,mid),P(.31f,.084f,len*.88f),body);
                    }
                    if(Is("Fire"))for(int j=0;j<11;j++)Box(P(0,belt+height+.08f,-l+.16f+j*.27f),P(.79f,.05f,.04f),Chrome);
                }
            }
            int aero=car.aeroFinish==1?body:car.aeroFinish==2?rim:Trim;
            if(Kit(0)||Kit(12)||!imported&&Is("Super GT|Stock Car|Rally Rocket")){
                float y=belt+(Kit(12)?.39f:.21f)+(car.wingHeight==1?-.09f:car.wingHeight==2?.12f:0);
                float span=w*(Kit(12)?.99f:.88f);
                bool hatch=car.model==0;
                if(hatch)y+=high-belt+.052f;
                V center=P(0,y,hatch?bt-.14f:-l+.1f);
                // A closed, tapered wing section with a rolled leading edge.
                Oval(center,P(span,.035f,.137f),aero,.33f);
                for(int i=-1;i<=1;i+=2){
                    V foot=P(i*span*.57f,hatch?high+.054f:belt,hatch?bt+.024f:-l+.23f);
                    Box(foot,P(.104f,.042f,.2f),Trim);
                    Line(foot-V.up*.04f,center+V.right*foot.x,.046f,Steel);
                    Line(foot-V.forward*.08f,center+V.right*foot.x-V.forward*.058f,.029f,Trim);
                    if(Kit(12)){
                        Oval(center+V.right*i*span,P(.017f,.098f,.18f),aero,.38f);
                        Tube(center+V.right*i*span,center+V.right*i*(span+.023f),.012f,Chrome,8);
                    }
                }
            }
            if(Kit(3)){
                float half=Max(.15f,axle-r-.105f);
                for(int side=-1;side<=1;side+=2){
                    V sill=P(side*(w-.036f),r*.86f,0);
                    Oval(sill,P(.11f,.091f,half),aero,.24f);
                    Box(sill-V.up*.076f,P(.228f,.024f,1.94f*half),Black);
                    Line(sill+P(.083f*side,-.07f,-half*.82f),sill+P(.076f*side,.061f,-half*.96f),.037f,body);
                }
            }
            if(Kit(6)){
                V tray=P(0,r*.71f,-l+.12f);
                Box(tray,P(w*1.53f,.048f,.5f),aero,Quaternion.Euler(10,0,0));
                for(int j=-3;j<=3;j++)
                    Box(tray+P(j*w*.235f,-.045f,0),P(.022f,.124f,.47f),Trim,Quaternion.Euler(10,0,0));
            }
            if(Kit(1)||!imported&&Is("Muscle|Hot Rod")){
                int scoop=indices.Count;
                float scoopBase=car.model==23?.673f:car.model<=1?belt-.065f:belt;
                if(car.model==23){
                    Oval(P(0,.683f,1.626f),P(.244f,.085f,.235f),body,.45f);
                    Box(P(0,.695f,1.844f),P(.342f,.044f,.018f),Black);
                }else{
                Oval(P(0,scoopBase+.01f,(front+l)/2),P(.266f,.095f,.332f),body,.45f);
                Box(P(0,scoopBase+.031f,(front+l)/2+.31f),P(.372f,.05f,.019f),Black);
                }
                Part(16,scoop);
            }
            if(car.model==1&&(Kit(4)||Kit(9)||Kit(13))){
                // Support the accessory bridge at the rear deck and windscreen pillars.
                for(int side=-1;side<=1;side+=2){
                    V post=P(side*w*.59f,high+.064f,bt);
                    V brow=P(side*w*.59f,high+.064f,ft);
                    Line(P(side*w*.74f,belt,back-.07f),post,.049f,Trim);
                    Line(post,brow,.045f,Trim);
                    Line(brow,P(side*w*.69f,high,ft),.05f,Trim);
                }
            }
            if(Kit(4)||!imported&&Is("Wagon|Trail Jeep|Sweeper")){
                for(int j=-1;j<=1;j+=2)Box(P(j*w*.59f,high+.084f,(ft+bt)*.5f),P(.055f,.106f,ft-bt),Trim);
                for(int j=1;j<=4;j++)Box(P(0,high+.139f,Lerp(ft,bt,j/5f)),P(w*1.4f,.042f,.065f),Steel);
            }
            if(Kit(9)||Kit(13)||!imported&&Is("Taxi|Fire|Tow Truck|Snow Plow")){
                float width=Is("Taxi")||Kit(13)?.48f:w*1.44f;
                if(car.model<=1){
                    float mount=high+(Kit(4)?.17f:.086f);
                    Box(P(0,mount,(bt+ft)*.5f),P(w*1.24f,.045f,.18f),Trim);
                    Box(P(0,mount+.088f,(bt+ft)*.5f),P(width,.132f,.204f),Kit(9)?Lamp:Amber);
                }else Box(P(0,high+.124f,(bt+ft)*.5f),P(width,.132f,.204f),Is("Fire")?Red:Kit(9)?Lamp:Amber);
            }
            for(int j=-1;j<=1;j+=2){
                if(heavy&&!imported){
                    // Cab mirrors and trim belong to their removable doors.
                    for(int k=-2;k<=2;k++)
                        Box(P(k*.33f,high+.067f,ft-.04f),P(.13f,.069f,.104f),Amber);
                    if(car.model!=14){
                        float z=(front+Max(back,-axle+r))*.5f;
                        for(int k=0;k<2;k++){
                            Box(P(j*(w+.032f),.385f+k*.129f,z),P(.218f,.053f,.74f),Steel);
                            for(int pad=-3;pad<=3;pad++)
                                Box(P(j*(w+.043f),.415f+k*.129f,z+.092f*pad),P(.154f,.012f,.035f),Trim);
                        }
                    }
                }
                if(Kit(5)&&car.model==34){
                    Tube(P(j*.416f,.414f,l+.21f),P(j*.416f,.814f,l+.21f),.034f,Trim,10);
                    if(j>0)Tube(P(-.416f,.814f,l+.21f),P(.416f,.814f,l+.21f),.034f,Trim,10);
                }else if(Kit(5)||!imported&&Is("Jeep|Plow|Offroad")){
                    Tube(P(j*.48f,.38f,l+.16f),P(j*.48f,.94f,l+.16f),.055f,Steel);
                    Tube(P(-.68f,.76f,l+.16f),P(.68f,.76f,l+.16f),.052f,Steel);
                }

                if(Kit(8)&&car.model!=23&&car.model!=5){
                    int vents=indices.Count;
                    for(int i=0;i<3;i++){
                        float dz=.12f+.088f*i;
                        float y=car.model==34?belt+.03f-.033f*dz/(l-front):belt+.016f;
                        if(car.model==0||car.model==1)y=belt+.032f-(car.model==0?.152f:.137f)*dz/(l-front);
                        Box(P(j*.45f,y,front+dz),P(.24f,.028f,.038f),Trim);
                    }
                    if(car.model==0||car.model==1||car.model==34)Part(16,vents);
                }
                if(Kit(10))Box(P(j*spec.track*.5f,.26f,-axle-r-.075f),P(.27f,.32f,.03f),Rubber);
                if(Kit(11))Tube(P(j*.42f,.24f,l+.1f),P(j*.42f,.24f,l+.145f),.079f,Red,12,.04f);
                if(!imported&&heavy && Shape.face!=5){
                    Tube(P(j*w*.91f,belt,.05f),P(j*w*.91f,high+.42f,.05f),.076f,Steel);
                    Tube(P(j*w*.91f,high+.42f,.05f),P(j*w*.91f,high+.436f,.05f),.065f,Black);
                }
            }
            if(!imported&&Is("Plow"))Box(P(0,.42f,l+.4f),P(w*2.38f,.68f,.18f),Amber,Quaternion.Euler(-14,8,0));
        }
        void Motorcycle(bool fitted=false){
            // Wheel locations come from the playable chassis. Each bike has its own steering
            // angle, saddle, tank and frame triangle.
            int i=car.model-53;
            bool step=i==0||i==2, trail=i==1,laid=i==3||i==7, race=i==6,bagger=i==5;
            float rise=new[]{.88f,1.14f,1.01f,.89f,.92f,1.09f,.97f,1.18f}[i];
            float saddle=new[]{.69f,.89f,.74f,.605f,.73f,.76f,.79f,.58f}[i];
            float rake=new[]{.16f,.23f,.18f,.34f,.23f,.26f,.18f,.49f}[i];
            int metal=car.bike[2]>0?Chrome:laid?Steel:Trim;
            int trim=car.bike[1]>0?accent:trail?White:laid?0xb89862:Trim;
            V stem=P(0,rise-.13f,axle-rake), seat=P(0,saddle,-axle*.4f);
            V pivot=P(0,.323f,-.16f),front=P(0,r,axle),rear=P(0,r,-axle);
            V bars=P(0,rise+(laid?.17f:0),stem.z-.08f);
            float width=laid?.42f:race?.29f:.356f;
            // Tapered tank and fairings use hexagonal cross sections.
            void Hull(V a,V b,float wa,float wb,float ha,float hb,int col){
                V Corner(V p,float x,float y,int n)=>p+P(x*Cos(PI*n/3),y*Sin(PI*n/3),0);
                for(int j=0;j<6;j++){
                    V u=Corner(a,wa,ha,j),v=Corner(a,wa,ha,j+1),q=Corner(b,wb,hb,j+1),t=Corner(b,wb,hb,j);
                    Face(u,v,q,t,col,(u+v)*.5f-a);
                    Face(a,u,v,a,col,V.back);Face(b,q,t,b,col,V.forward);
                }
            }
            foreach(int s in new[]{-1,1}){
                V fork=V.right*s*.115f;
                Tube(front+fork,stem+fork,.03f,metal,8);
                Tube(front+fork,V.Lerp(front,stem,.54f)+fork,.046f,trail?body:Steel,8);
                Line(rear+fork,pivot+fork,.064f,metal);
                Tube(rear+fork,seat+fork,.029f,Steel);
                Tube(V.Lerp(rear,seat,.31f)+fork,V.Lerp(rear,seat,.73f)+fork,.049f,trim,8);
                V down=P(s*.092f,.244f,step?.32f:.194f);
                Line(pivot+fork,down,.055f,metal);
                Line(down,stem+fork,.055f,body);
                Line(pivot+fork,seat+fork,.045f,metal);
                if(!step)Line(seat+fork,stem+fork,.048f,body);
                V grip=bars+P(s*width,0,-.087f);
                Tube(stem,grip,.022f,metal);Tube(grip,grip-V.right*s*.117f,.032f,Black);
                V mirror=grip+P(-s*.034f,.159f,.078f);
                Line(grip,mirror,.017f,metal);
                Box(mirror,P(.124f,.079f,.04f),Trim);
                Box(mirror-V.forward*.022f,P(.115f,.067f,.006f),Steel);
                Tube(P(0,.296f,-.06f),P(s*.26f,.296f,-.06f),.024f,Trim);
                if(bagger)Hull(P(s*.23f,.542f,-axle-.18f),P(s*.23f,.54f,-.39f),.134f,.108f,.221f,.191f,body);
            }
            if(!fitted&&step){
                Box(P(0,.29f,.08f),P(.41f,.075f,.58f),Trim);
                Hull(P(0,.52f,-axle-.11f),P(0,.52f,-.11f),.145f,.24f,.12f,.225f,body);
                Hull(P(0,.6f,stem.z-.09f),P(0,.59f,stem.z+.068f),.256f,.176f,.359f,.28f,body);
            }else if(!fitted){
                Hull(P(0,saddle+.034f,-.15f),P(0,rise-.167f,stem.z-.052f),.14f,laid?.223f:.191f,.093f,.185f,body);
                Hull(P(0,saddle-.076f,-.21f),P(0,.55f,.112f),.122f,.132f,.107f,.125f,trim);
                if(race||trail)Hull(P(0,.51f,.103f),P(0,.682f,stem.z+.008f),.17f,.231f,.23f,.162f,body);
            }
            int motor=indices.Count;
            Tube(P(-.155f,.429f,0),P(.155f,.429f,0),.141f,Trim,10);
            for(int s=-1;s<=1;s+=2){
                V head=P(0,.46f,s*.074f);
                for(int j=0;j<6;j++)Box(head+P(0,j*.027f,j*s*.014f),P(.294f,.016f,.112f),j%2==0?Steel:metal,Quaternion.Euler(24*s,0,0));
                Tube(P(s*.151f,.42f,0),P(s*.176f,.42f,0),.092f,metal,10);
            }
            Part(17,motor);
            int seatStart=indices.Count;
            Hull(seat+P(0,laid?.086f:.053f,-.325f),seat+P(0,0,.205f),.178f,.115f,.09f,.052f,laid?0x6f402a:Black);
            if(bagger||i==7)Box(seat+P(0,.16f,-.309f),P(.31f,.315f,.064f),Trim);
            Part(24,seatStart);
            V muffler=P(.208f,.29f,-.224f);
            Tube(P(.153f,.431f,.135f),muffler,.039f,metal);
            Tube(muffler,P(.21f,trail?.77f:race?.56f:.337f,-axle-.15f),car.bike[0]>0?.083f:.057f,car.bike[0]==2?Black:Steel,10,.036f);
            if(!fitted&&(race||bagger||i==4)){
                Hull(stem+P(0,-.033f,-.065f),stem+P(0,-.058f,.202f),.265f,.158f,.174f,.095f,body);
                Face(stem+P(-.197f,.034f,.14f),stem+P(.197f,.034f,.14f),stem+P(.16f,bagger?.48f:.254f,-.084f),stem+P(-.16f,bagger?.48f:.254f,-.084f),Glass,V.forward);
            }
            if(race||trail||step)Box(stem+V.forward*.212f,P(.224f,.094f,.052f),Lamp);
            else{
                Tube(stem,stem+V.forward*.232f,.124f,metal,10);
                Tube(stem+V.forward*.233f,stem+V.forward*.247f,.105f,Lamp,10);
            }
            Box(seat+P(0,.027f,-.347f),P(.162f,.053f,.049f),Red);
            foreach(var wheel in new[]{front,rear})for(int j=-3;j<=3;j++){
                float t=j*.246f;
                Box(wheel+P(0,(r+.065f)*Cos(t),(r+.065f)*Sin(t)),P(.178f,.032f,(r+.065f)*.26f),body,Quaternion.Euler(t*Rad2Deg,0,0));
            }
        }
    }
}
