using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        // Roof height, rear and front glass feet as fractions of half length,
        // rear and front pillar setbacks in metres, lamp family and spoke count.
        struct Profile {
            public float height,rear,front,rake,slope;
            public int face,spokes;
            public Profile(float h,float b,float f,float r,float s,int lamps,int n){
                height=h;rear=b;front=f;rake=r;slope=s;face=lamps;spokes=n;
            }
        }
        Profile Shape=>Profiles[car.model];
        static readonly Profile[] Profiles={
            new Profile(1.55f,-0.87f,0.46f,0.42f,0.51f,0,8), // Scrap Compact
            new Profile(1.24f,-0.53f,0.26f,0.41f,0.52f,0,12), // Rustbucket Roadster
            new Profile(1.43f,-0.91f,0.43f,0.23f,0.62f,3,6), // Rusty Hatchback
            new Profile(1.53f,-0.76f,0.31f,0.65f,0.51f,1,14), // Copper Cruiser
            new Profile(1.56f,-0.95f,0.41f,0.16f,0.65f,3,7), // Station Wagon
            new Profile(1.81f,-0.11f,0.42f,0.14f,0.42f,0,8), // Old Pickup
            new Profile(1.37f,-0.83f,0.44f,0.48f,0.72f,2,5), // Pocket Rocket
            new Profile(2.89f,0.01f,0.47f,0.12f,0.33f,5,10), // Highway Hauler
            new Profile(2.61f,0.02f,0.88f,0.13f,0.42f,6,6), // Delivery Van
            new Profile(1.44f,-0.64f,0.41f,0.38f,0.38f,4,5), // Desert Dune Buggy
            new Profile(2.02f,-0.16f,0.42f,0.16f,0.39f,4,8), // Snow Plow
            new Profile(0,0,0,0,0,0,8), // Mini Excavator
            new Profile(1.49f,-0.89f,0.45f,0.34f,0.69f,3,12), // Rally Rocket
            new Profile(1.31f,-0.91f,0.42f,1.15f,0.79f,0,5), // Sport Coupe
            new Profile(0,0,0,0,0,0,8), // Gravel Gobbler
            new Profile(1.36f,-0.81f,0.36f,0.94f,0.73f,2,8), // Midnight Interceptor
            new Profile(0,0,0,0,0,0,8), // Skid Steer
            new Profile(1.33f,-0.76f,0.29f,0.82f,0.59f,1,5), // Classic Muscle
            new Profile(2.59f,0.06f,0.84f,0.12f,0.28f,6,10), // Cement Mixer
            new Profile(2.71f,0.07f,0.57f,0.15f,0.34f,5,6), // Iron Mule
            new Profile(1.47f,-0.78f,0.36f,0.5f,0.63f,1,16), // Luxury Land Yacht
            new Profile(0,0,0,0,0,0,8), // Backhoe
            new Profile(1.39f,-0.56f,0.27f,0.38f,0.52f,1,14), // Vintage Convertible
            new Profile(1.27f,-0.83f,0.29f,0.95f,0.71f,2,7), // Thunderbolt GT
            new Profile(1.61f,-0.94f,0.55f,0.24f,0.78f,0,6), // City Hatch
            new Profile(2.54f,0f,0.46f,0.12f,0.39f,0,8), // Farm Truck
            new Profile(2.66f,0.05f,0.89f,0.15f,0.32f,6,8), // Box Truck
            new Profile(2.13f,-0.95f,0.79f,0.13f,0.51f,3,5), // Panel Van
            new Profile(1.41f,-0.94f,0.34f,0.31f,0.63f,1,6), // Muscle Wagon
            new Profile(1.29f,-0.48f,0.18f,0.21f,0.26f,4,5), // Hot Rod Coupe
            new Profile(2.48f,-0.04f,0.54f,0.15f,0.43f,3,10), // Utility Truck
            new Profile(2.82f,0.01f,0.69f,0.14f,0.31f,5,8), // Dump Truck
            new Profile(1.21f,-0.85f,0.51f,0.86f,0.92f,2,10), // Super GT
            new Profile(1.49f,-0.72f,0.43f,0.64f,0.76f,3,7), // Family Sedan
            new Profile(1.84f,-0.92f,0.37f,0.11f,0.25f,4,5), // Trail Jeep
            new Profile(2.76f,0f,0.92f,0.09f,0.23f,6,6), // Food Truck
            new Profile(1.52f,-0.74f,0.38f,0.52f,0.57f,1,8), // Taxi Cab
            new Profile(2.68f,-0.03f,0.84f,0.12f,0.28f,4,7), // Ice Cream Van
            new Profile(2.56f,-0.96f,0.85f,0.15f,0.37f,0,12), // Camper Van
            new Profile(1.85f,-0.59f,0.42f,0.17f,0.57f,3,6), // Crew Cab Pickup
            new Profile(1.28f,-0.71f,0.25f,0.56f,0.53f,1,20), // Lowrider
            new Profile(1.29f,-0.79f,0.37f,0.83f,0.77f,3,5), // Stock Car
            new Profile(1.54f,-0.85f,0.57f,0.39f,0.58f,3,16), // Limousine
            new Profile(2.49f,0.04f,0.55f,0.14f,0.49f,6,8), // Tow Truck
            new Profile(2.81f,0.07f,0.93f,0.09f,0.24f,6,10), // Garbage Truck
            new Profile(2.74f,-0.16f,0.91f,0.12f,0.21f,5,8), // Fire Truck
            new Profile(2.65f,0.06f,0.73f,0.16f,0.38f,6,12), // Tanker Truck
            new Profile(2.52f,0.03f,0.89f,0.13f,0.26f,3,6), // Mail Truck
            new Profile(2.45f,0.01f,0.62f,0.15f,0.36f,5,8), // Flatbed Truck
            new Profile(2.63f,0.09f,0.94f,0.12f,0.24f,4,6), // Street Sweeper
            new Profile(2.83f,0.02f,0.48f,0.14f,0.28f,5,10), // Logging Truck
            new Profile(2.51f,0.03f,0.78f,0.11f,0.37f,6,8), // Car Carrier
            new Profile(3.02f,-0.09f,0.51f,0.12f,0.34f,5,12), // Semi Tractor
            new Profile(0,0,0,0,0,0,10), // Rusty Moped
            new Profile(0,0,0,0,0,0,16), // Dirt Bike
            new Profile(0,0,0,0,0,0,5), // City Scooter
            new Profile(0,0,0,0,0,0,9), // Cruiser Motorcycle
            new Profile(0,0,0,0,0,0,14), // Cafe Racer
            new Profile(0,0,0,0,0,0,8), // Touring Bike
            new Profile(0,0,0,0,0,0,6), // Superbike
            new Profile(0,0,0,0,0,0,18), // Custom Chopper
            new Profile(1.19f,-0.48f,0.23f,0.31f,0.47f,2,7), // Custom Roadster
            new Profile(1.23f,-0.44f,0.15f,0.12f,0.17f,1,8), // Custom Hot Rod
            new Profile(1.18f,-0.88f,0.47f,1f,0.86f,2,6), // Custom Track Car
            new Profile(2.81f,-0.12f,0.39f,0.16f,0.39f,4,8), // Custom Monster Truck
            new Profile(2.32f,0.07f,0.82f,0.15f,0.36f,4,8), // Custom Mail Truck
            new Profile(2.38f,0.03f,0.52f,0.1f,0.31f,6,10), // Custom Flatbed
            new Profile(2.91f,-0.02f,0.56f,0.14f,0.36f,5,12), // Custom Logger
            new Profile(2.47f,0.03f,0.9f,0.1f,0.37f,6,8), // Custom Sweeper
            new Profile(2.41f,0.01f,0.67f,0.12f,0.32f,5,10), // Custom Carrier
            new Profile(3.16f,-0.13f,0.44f,0.16f,0.25f,5,8), // Custom Semi
        };
        void Cage(float rear,float front,float bt,float ft,float belt,float high){
            if(car.cage==0)return;
            int color=new[]{0xd54b24,Chrome,Black,White,body,accent}[car.cageFinish];
            bool roadster=Is("Roadster|Convertible|Dune");
            float z=roadster?(rear+front)*.5f-.34f:Lerp(bt,ft,.13f);
            float y=roadster?belt+.49f:high-.096f;
            V Top(int side)=>P(side*w*(roadster?.65f:.51f),y,z);
            V Foot(int side)=>P(side*w*.76f,belt-.035f,z);
            V Brow(int side)=>P(side*w*.51f,roadster?high-.052f:y,ft-.035f);
            V Toe(int side)=>P(side*w*.74f,belt-.035f,front-.12f);
            void Weld(V a,V b){
                Tube(a,b,.034f,color,12);
                foreach(float t in new[]{.07f,.93f}){
                    var p=V.Lerp(a,b,t);var d=(b-a).normalized*.006f;
                    Tube(p-d,p+d,.036f,Steel,12);
                }
            }
            int firstHoop=colors.Count;
            V Anchor(int s)=>Top(s)-V.right*s*BendRadius;
            if(BendRadius>0)BentHoop(Top(-1),Top(1),Foot(-1),Foot(1),color);
            else if(!FitStock(116,P(0,(y+belt-.035f)*.5f,z),P(w*1.5f,Max(.25f,y-belt+.035f),.115f),Quaternion.identity))
                Weld(Top(-1),Top(1));
            else for(int p=firstHoop;p<colors.Count;p++)colors[p]=ColorOf(color);
            for(int s=-1;s<=1;s+=2){
                if(BendRadius==0)Weld(Foot(s),Top(s));
                Box(Foot(s),P(.118f,.021f,.135f),Steel);
                if(car.cage>=2)Weld(Anchor(s),P(s*w*.64f,belt-.025f,rear+.09f));
                if(car.cage>=3){Weld(Anchor(s),Brow(s));Weld(Brow(s),Toe(s));}
                if(car.cage>=4){
                    Weld(Anchor(s),Foot(-s));
                    Weld(V.Lerp(Foot(s),Top(s),.42f),Toe(s));
                    Weld(Foot(s),V.Lerp(Toe(s),Brow(s),.42f));
                }
            }
            if(car.cage>=3)Weld(Brow(-1),Brow(1));
        }
        void Projector(V p,V axis,float size){
            Tube(p,p+axis*.009f,size,Chrome,28);
            Tube(p+axis*.01f,p+axis*.014f,size*.91f,Black,28);
            Tube(p+axis*.014f,p+axis*.019f,size*.79f,Lamp,28,size*.69f);
            Tube(p+axis*.015f,p+axis*.023f,size*.58f,Steel,24);
            Tube(p+axis*.024f,p+axis*.029f,size*.46f,0x41617b,24);
            Tube(p+axis*.03f,p+axis*.032f,size*.29f,0xbdddec,20);
            var glint=p+axis*.033f+V.up*size*.16f;
            Tube(glint,glint+axis*.002f,size*.095f,Lamp,12);
        }
        void Signature(float nose,float sill){
            float y=nose-.163f;
            int face=Shape.face;
            bool truck=face==5||face==6;
            float h=truck?.205f:.108f;
            Oval(P(0,y,l+.018f),P(w*.88f,h+.047f,.064f),face==3?body:Trim,.32f);
            Oval(P(0,y,l+.068f),P(w*.48f,h,.045f),Black,.36f);
            bool vertical=face==4||face==5;
            for(int i=-4;i<=4;i++){
                var p=vertical?P(w*i*.094f,y,l+.112f):P(0,y+h*i*.19f,l+.113f);
                Box(p,vertical?P(.025f,h*1.77f,.016f):P(w*.82f,.009f,.013f),face==2?Trim:Chrome);
            }
            for(int s=-1;s<=1;s+=2){
                var p=P(s*w*.678f,y,l+.082f);
                if(face==1||face==4){
                    int count=face==1?2:1;
                    for(int i=0;i<count;i++){
                        var a=p+V.right*(i-.5f*(count-1))*.18f;
                        float radius=count==2?.084f:.124f;
                        Tube(a,a+V.forward*.032f,radius,Chrome,24);
                        Projector(a+V.forward*.033f,V.forward,radius*.89f);
                    }
                }else{
                    var q=Quaternion.Euler(0,0,s*(face==2?12:0));
                    Oval(p,P(w*.19f,face==2?.061f:h*.81f,.038f),Steel,.38f);
                    for(int j=-1;j<=1;j++)
                        Projector(p+q*P(j*w*.097f,0,.038f),V.forward,Min(w*.044f,face==2?.032f:h*.47f));
                    Box(p+q*P(0,h*.6f,.041f),P(w*.29f,.014f,.014f),White,q);
                }
                Box(p+P(0,-h-.035f,0),P(.114f,.032f,.026f),Amber);
                if(face==5){
                    var a=P(s*w*.88f,1.08f,.01f);
                    Tube(a,a+V.up*(Shape.height-.79f),.067f,Chrome);
                    Tube(a+V.up*(Shape.height-.79f),a+V.up*(Shape.height-.782f),.053f,Black);
                }
            }
            BumperSkin(1,sill+.1f,truck||face==1?Chrome:Trim);
            BumperSkin(-1,sill+.11f,Trim);
            Box(P(0,sill+.098f,l+.155f),P(.355f,.092f,.015f),White);
            if(Is("Rally"))for(int i=-2;i<=2;i++){
                V a=P(i*.194f,y-.09f,l+.117f);
                Tube(a,a+V.forward*.072f,.095f,Black);
                Tube(a+V.forward*.072f,a+V.forward*.079f,.084f,0xffda78);
            }
        }
    }
}

