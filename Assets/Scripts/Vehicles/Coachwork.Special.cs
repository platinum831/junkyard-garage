using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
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
                    Box(P(side*(w+.009f+.002f*k),y,z),P(.019f,h,2*half/15),color);
                }
            }
        }
        const int OrangePaint=0xee5429;
        void Details(float back,float front,float bt,float ft,float belt,float high,bool pickup,bool sport,bool machine){
            bool Kit(int i)=>car.kit[i]>0;
            if(pickup||heavy){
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
                if(Is("Logging|Logger")){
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
            if(Kit(0)||Kit(12)||Is("Super GT|Stock Car|Rally Rocket")){
                float y=belt+(Kit(12)?.39f:.21f);
                for(int i=-1;i<=1;i+=2)Line(P(i*.52f,belt,-l+.2f),P(i*.52f,y,-l+.1f),.057f,Trim);
                Box(P(0,y,-l+.1f),P(w*1.94f,.072f,.26f),Trim);
                if(Kit(12))for(int i=-1;i<=1;i+=2)Box(P(i*w,y,-l+.1f),P(.043f,.19f,.39f),body);
            }
            if(Kit(1)||Is("Muscle|Hot Rod")){
                int scoop=indices.Count;
                Oval(P(0,belt+.01f,(front+l)/2),P(.266f,.095f,.332f),body,.45f);
                Box(P(0,belt+.031f,(front+l)/2+.31f),P(.372f,.05f,.019f),Black);
                Part(16,scoop);
            }
            if(Kit(4)||Is("Wagon|Trail Jeep|Sweeper")){
                for(int j=-1;j<=1;j+=2)Box(P(j*w*.59f,high+.084f,(ft+bt)*.5f),P(.055f,.106f,ft-bt),Trim);
                for(int j=1;j<=4;j++)Box(P(0,high+.139f,Lerp(ft,bt,j/5f)),P(w*1.4f,.042f,.065f),Steel);
            }
            if(Kit(9)||Kit(13)||Is("Taxi|Fire|Tow Truck|Snow Plow")){
                float width=Is("Taxi")||Kit(13)?.48f:w*1.44f;
                Box(P(0,high+.124f,(bt+ft)*.5f),P(width,.132f,.204f),Is("Fire")?Red:Kit(9)?Lamp:Amber);
            }
            for(int j=-1;j<=1;j+=2){
                if(heavy){
                    Box(P(j*w*.867f,high-.32f,front-.19f),P(.23f,.42f,.12f),Trim);
                    for(int k=-2;k<=2;k++)
                        Box(P(k*.33f,high+.067f,ft-.04f),P(.13f,.069f,.104f),Amber);
                    for(int k=0;k<5;k++)Box(P(j*.26f,.77f+.066f*k,l+.021f),P(.509f,.046f,.035f),Black);
                    for(int k=-3;k<=3;k++)Box(P(.108f*k,.896f,l+.048f),P(.024f,.33f,.024f),Chrome);
                    Line(P(j*.96f,1.13f,l+.05f),P(j*.96f,1.13f,l-.19f),.038f,Chrome);
                }
                if(Kit(5)||Is("Jeep|Plow|Offroad")){
                    Tube(P(j*.48f,.38f,l+.16f),P(j*.48f,.94f,l+.16f),.055f,Steel);
                    Tube(P(-.68f,.76f,l+.16f),P(.68f,.76f,l+.16f),.052f,Steel);
                }
                if(Kit(6))Box(P(j*.34f,.15f,-l),P(.048f,.14f,.32f),Trim);
                if(Kit(8))for(int i=0;i<3;i++)Box(P(j*.45f,belt+.016f,front+.12f+.088f*i),P(.24f,.028f,.038f),Trim);
                if(Kit(10))Box(P(j*spec.track*.5f,.26f,-axle-r-.075f),P(.27f,.32f,.03f),Rubber);
                if(Kit(11))Tube(P(j*.42f,.24f,l+.1f),P(j*.42f,.24f,l+.145f),.079f,Red,12,.04f);
                if(heavy && Shape.face!=5){
                    Tube(P(j*w*.91f,belt,.05f),P(j*w*.91f,high+.42f,.05f),.076f,Steel);
                    Tube(P(j*w*.91f,high+.42f,.05f),P(j*w*.91f,high+.436f,.05f),.065f,Black);
                }
            }
            if(Is("Plow"))Box(P(0,.42f,l+.4f),P(w*2.38f,.68f,.18f),Amber,Quaternion.Euler(-14,8,0));
        }
        void Motorcycle(){
            bool dirt=Is("Dirt"),sport=Is("Superbike|Racer"),chop=Is("Chopper|Cruiser");
            float h=new[]{.83f,1.08f,.94f,.78f,.89f,1.01f,.97f,.73f}[car.model-53];
            float rake=Is("Chopper")?.49f:chop?.35f:.24f;
            if(Is("Scooter|Moped"))Oval(P(0,.67f,axle-.24f),P(.26f,.38f,.093f),body,.55f);
            if(Is("Scooter"))Oval(P(0,.54f,-.43f),P(.278f,.25f,.39f),body,.66f);
            if(Is("Touring|Superbike")){
                Oval(P(0,h+.255f,axle-.19f),P(.277f,.239f,.112f),Glass);
                for(int s=-1;s<=1;s+=2){
                    Oval(P(.215f*s,h-.17f,.335f),P(.095f,.306f,.303f),body);
                    if(Is("Touring"))Oval(P(.238f*s,.58f,-.52f),P(.124f,.191f,.286f),body,.43f);
                }
            }
            if(Is("Racer"))Oval(P(0,h-.061f,-.543f),P(.151f,.139f,.197f),body);
            V pivot=P(0,h,axle-rake),seat=P(0,h-.105f,-.26f),baseP=P(0,.29f,0);
            for(int i=-1;i<=1;i+=2){
                V dx=V.right*i*.106f;
                Tube(dx+P(0,r,axle),dx+pivot,.035f,Chrome);
                Tube(dx+P(0,r,axle),dx+V.Lerp(P(0,r,axle),pivot,.43f),.051f,Trim);
                Tube(dx+P(0,r,-axle),dx+baseP,.043f,Trim);
                Tube(dx+P(0,r,-axle),dx+seat,.028f,Chrome);
                Tube(dx+baseP,dx+pivot,.032f,body);Tube(dx+baseP,dx+seat,.032f,body);
                var a=P(i*.175f,.33f,.19f);var b=P(i*.175f,.25f,-.14f);
                Tube(a,b,.036f,Chrome);Tube(b,P(i*.19f,dirt?.76f:.38f,-.72f),car.bike[0]>0?.078f:.059f,Steel);
                Tube(P(i*.13f,.99f,.42f),P(i*.31f,1.17f,.35f),.011f,Steel);
                Box(P(i*.32f,1.17f,.35f),P(.13f,.075f,.045f),Black);
            }
            int motorStart=indices.Count;
            Tube(P(-.16f,.45f,0),P(.16f,.45f,0),.173f,Trim);
            for(int i=0;i<7;i++)Box(P(0,.48f+i*.027f,.065f),P(.332f,.016f,.26f),Chrome);
            Part(17,motorStart);
            Tube(pivot,pivot+V.up*.16f,.051f,Trim);
            Tube(pivot+P(-.38f,.14f,0),pivot+P(.38f,.14f,0),.026f,Chrome);
            int cushion=indices.Count;
            Box(seat-V.up*.022f,P(.257f,.123f,.59f),Trim,Quaternion.Euler(9,0,0));
            Tube(seat+V.back*.33f,seat+V.forward*.2f,.099f,Black);
            Part(24,cushion);
            for(int j=-1;j<=1;j+=2){
                Tube(P(j*.11f,r,-axle),P(j*.11f,h-.17f,-.32f),.043f,Trim);
                for(int k=0;k<6;k++){
                    var p=V.Lerp(P(j*.11f,r,-axle),P(j*.11f,h-.17f,-.32f),.38f+.07f*k);
                    Tube(p,p+P(0,.018f,.013f),.058f,Amber);
                }
            }
            Oval(P(0,h-.109f,.172f),P(.20f,.151f,.317f),body,.85f);
            Oval(P(0,h+.035f,.16f),P(.047f,.012f,.055f),Chrome);
            cushion=indices.Count;
            Oval(seat+V.back*.08f,P(.158f,.073f,.338f),chop?0x693e25:Trim,.7f);
            Part(24,cushion);
            foreach(int j in new[]{-1,1})Oval(P(j*.155f,h-.105f,.168f),P(.049f,.049f,.139f),roof);
            Tube(pivot+V.forward*.06f,pivot+V.forward*.218f,.124f,Trim);
            Tube(pivot+V.forward*.219f,pivot+V.forward*.23f,.104f,Lamp);
            Box(seat+P(0,.002f,-.4f),P(.178f,.06f,.083f),Red);
            if(sport||dirt)for(int i=-1;i<=1;i+=2)Oval(P(i*.166f,h-.31f,.24f),P(.04f,.112f,.19f),body);
            foreach(int j in new[]{-1,1})for(int i=0;i<9;i++){
                float a=(i-4)*.185f;
                Box(P(0,r+Cos(a)*(r+.064f),axle*j+Sin(a)*(r+.064f)),P(.151f,.028f,.082f),body,Quaternion.Euler(a*Rad2Deg,0,0));
            }
        }
    }
}




