using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        void RollingStock(int side){
            float h=spec.wheelWidth*.5f*(1+.14f*car.widthKit);
            float barrel=r*(bike?.73f:heavy?.568f:car.kit[2]>0?.764f:.684f);
            if(car.rimProfile!=0)barrel=r*(car.rimProfile==1?.585f:.786f);
            V x=V.right*side;
            V Rad(float a)=>P(0,Cos(a),Sin(a));
            // Revolve a continuous sidewall and shoulder, then cut longitudinal grooves into the tread.
            V Tire(float u,float v){
                float a=u*2*PI,b=v*PI;
                float radial=barrel+(r-barrel)*Pow(Max(0,Sin(b)),.42f);
                return x*h*Signed(Cos(b),.69f)+Rad(a)*radial;
            }
            Patch(48,22,Tire,Rubber,V.down);
            foreach(int k in new[]{-1,1}){
                float depth=h*.96f*k;
                Tube(x*depth,x*(depth+.009f*k),barrel+.009f,rim,44,barrel-.015f);
                Tube(x*depth,x*h*.64f*k,barrel-.015f,Trim,44,barrel-.022f);
                Tube(x*(h*.98f*k),x*(h*.994f*k),barrel+.024f,0x282a2c,40,barrel+.018f);
            }
            Tube(-x*h*.78f,x*h*.78f,barrel-.018f,0x2c3239,44,barrel-.026f);
            Tube(-x*h*.5f,x*h*.5f,barrel*.765f,0x81888d,36,barrel*.26f);
            Tube(-x*h*.72f,x*h*.72f,barrel*.32f,Trim,28);
            for(int i=0;i<22;i++){
                V a=Rad(i*2*PI/22)*barrel*.62f;
                Tube(a+x*h*.5f,a+x*h*.52f,.008f,Black,6);
            }
            if(!bike){
                V hub=x*h*.51f;
                for(int ring=0;ring<2;ring++){
                    float rr=barrel*(.59f+.094f*ring);
                    for(int j=0;j<18;j++){
                        V hole=hub+Rad(j*PI/9+ring*.095f)*rr;
                        Tube(hole,hole+x*.002f,.0048f,Black,6);
                    }
                }
                Tube(x*h*.48f,x*h*.51f,barrel*.77f,Chrome,48,barrel*.746f);
            }
            bool jeepWheel=car.model==34&&car.kit[2]==0;
            if(jeepWheel){
                Tube(x*h*.73f,x*h*.91f,barrel*.96f,car.rims<0?Steel:rim,28);
                for(int i=0;i<7;i++){
                    V hole=Rad(i*PI*2/7)*barrel*.665f+x*h*.915f;
                    Tube(hole,hole+x*.004f,.035f,Black,9);
                }
            }
            bool vintage=car.model==5&&car.kit[2]==0;
            if(vintage){
                Tube(x*h*.74f,x*h*.91f,barrel*.94f,car.rims<0?0xe2d8bf:rim,32);
                for(int i=0;i<8;i++){
                    V hole=Rad(i*PI/4)*barrel*.738f+x*h*.914f;
                    Tube(hole,hole+x*.003f,.019f,Trim,8);
                }
                Oval(x*h*.95f,P(.045f,barrel*.56f,barrel*.56f),Chrome,.8f);
            }
            int n=vintage||jeepWheel?0:car.kit[2]==0?Shape.spokes:new[]{0,5,10,6,14,9,7,8,12,16,11}[car.kit[2]];
            for(int i=0;i<n;i++){
                float a=i*2*PI/n;
                V start=x*h*1.01f+Rad(a)*barrel*.17f;
                bool split=car.kit[2]==0||n==5||n==7;
                for(int j=split?-1:1;j<=1;j+=2){
                    float fan=split?(car.kit[2]>0?.188f:.087f):n%2==0?0:.16f;
                    V end=x*h*.852f+Rad(a+fan*j)*barrel*.958f;
                    V tangent=Rad(a+PI*.5f);
                    float thick=bike?.009f:Min(.024f,barrel*.72f/n);
                    V p=start-tangent*thick,q=start+tangent*thick,b=end-tangent*thick*.62f,d=end+tangent*thick*.62f;
                    Face(p,q,d,b,rim,x);
                    Face(p-x*.022f,q-x*.022f,d-x*.022f,b-x*.022f,Trim,-x);Face(p,b,b-x*.022f,p-x*.022f,Steel,-tangent);
                    Face(q,d,d-x*.022f,q-x*.022f,Steel,tangent);
                }
            }
            Tube(x*h*.57f,x*h*1.045f,barrel*.29f,rim,26);
            Tube(x*h*1.046f,x*h*1.083f,barrel*.157f,Black,24);
            Tube(x*h*1.084f,x*h*1.105f,barrel*.101f,Chrome,16);
            if(separated==null)for(int i=0;i<5;i++){
                V p=Rad(i*2*PI/5)*barrel*.226f+x*h*1.04f;
                Tube(p,p+x*.009f,.011f,Trim,6);
            }
            // Raised tire lettering bands, rim bead, valve stem and staggered tread shoulders.
            for(int j=0;j<3;j++){
                float rad=Lerp(barrel,r,.23f+j*.18f);
                float d=h*Pow(1-Pow((rad-barrel)/(r-barrel),2/.42f),.345f);
                Tube(x*d,x*(d+.003f),rad,0x282e32,56,rad-.0035f);
            }
            Tube(x*(h*.985f),x*(h*1.01f),barrel*.95f,Chrome,60,barrel*.928f);
            Tube(Rad(1.74f)*barrel*.885f+x*h*.82f,Rad(1.74f)*barrel*.885f+x*h*1.08f,.006f,Rubber,10);
            if(car.treadStyle==1)return;
            if(car.treadStyle==2||car.model==34&&car.treadStyle==0){
                int blocks=car.treadStyle==0?28:22;
                for(int i=0;i<blocks;i++){
                    var turn=Quaternion.AngleAxis(i*360f/blocks,x);
                    for(int k=-1;k<=1;k+=2){
                        var lug=turn*Quaternion.Euler(0,k*24,0);
                        Box(turn*P(k*h*.45f,r-.009f,0),P(h*.99f,.032f,r*.176f),0x272a2d,lug);
                        Box(turn*P(k*h*.81f,r-.03f,0),P(h*.29f,.052f,r*.12f),Rubber,turn);
                    }
                }
                return;
            }
            int count=heavy||Is("Dirt|Dune|Jeep|Monster")?24:32;
            for(int i=0;i<count;i++){
                var q=Quaternion.AngleAxis(i*360f/count,x);
                for(int s=-1;s<=1;s+=2){
                    var tilt=Quaternion.Euler(0,s*(heavy?23:14),0);
                    Box(q*P(s*h*.47f,r-.005f,0),P(h*.43f,car.model==34?.032f:.012f,r*3.15f/count),0x222629,q*tilt);
                }
                foreach(int k in new[]{-1,1}){
                    Box(q*V.up*(r-.003f)+x*k*h*.36f,P(h*.59f,.011f,r*4.9f/count),0x191c21,q*Quaternion.Euler(0,k*13,0));
                }
            }
        }
    }
}



