using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        // Sample parametric surfaces with tangent-derived normals, preserving sharp panel boundaries.
        void Patch(int nx,int ny,System.Func<float,float,V> sample,int color,V outward){
            int start=vertices.Count;
            V c=sample(.5f,.5f);
            bool reverse=V.Dot(V.Cross(sample(.51f,.5f)-c,sample(.5f,.51f)-c),outward)<0;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                float u=(float)i/nx,v=(float)j/ny;
                var du=sample(Min(1,u+.001f),v)-sample(Max(0,u-.001f),v);
                var dv=sample(u,Min(1,v+.001f))-sample(u,Max(0,v-.001f));
                var n=V.Cross(du*1000,dv*1000).normalized;
                vertices.Add(sample(u,v));normals.Add(reverse?-n:n);colors.Add(ColorOf(color));
                if(i==0||j==0)continue;
                int d=start+j*(nx+1)+i,a=d-nx-2,b=reverse?d-1:a+1,e=reverse?a+1:d-1;
                indices.Add(a);indices.Add(b);indices.Add(d);indices.Add(a);indices.Add(d);indices.Add(e);
            }
        }
        static float Signed(float x,float power)=>Sign(x)*Pow(Abs(x),power);
        void Oval(V center,V radius,int color,float power=.8f){
            V Sample(float u,float v){
                float a=2*PI*u,b=(v-.5f)*3.1413f;
                return center+P(radius.x*Signed(Cos(a)*Cos(b),power),radius.y*Signed(Sin(b),power),radius.z*Signed(Sin(a)*Cos(b),power));
            }
            Patch(24,12,Sample,color,V.left);
        }
        void Arc(System.Func<float,V> f,float radius,int color,int count=18){
            for(int i=0;i<count;i++)Tube(f((float)i/count),f((float)(i+1)/count),radius,color,8);
        }
        void Greenhouse(float back,float front,float bt,float ft,float y,float high,bool open,bool classic){
            bool fast=Is("Coupe|Sport|GT|Rally|Thunderbolt|Interceptor|Rocket|Track Car|Stock Car");
            float maxX=w*(heavy?.872f:.881f),minX=w*(heavy?.756f:fast?.585f:.68f);
            float crown=heavy?.059f:.094f;
            y-=.028f;high-=crown*.66f;

            float bow=heavy?.055f:.09f;
            float Width(float v)=>Lerp(maxX,minX,v)+.026f*Sin(PI*v);
            float Height(float v)=>Lerp(y,high,Sin(v*1.04f)/Sin(1.04f));
            float Rear(float v)=>Lerp(back,bt,v)-Sin(v*PI)*(fast?.035f:.092f);
            float Front(float v)=>Lerp(front,ft,v)+Sin(v*PI)*(heavy?.054f:.075f);
            V End(float u,float v,int s){
                float x=2*u-1;
                return P(Width(v)*x,Height(v)+(.028f+v*.018f)*(1-x*x),
                    (s==1?Front(v):Rear(v))+s*bow*(1-x*x)*(1-v*.52f));
            }
            V Side(float u,float v,int s){
                float z=Lerp(Rear(v),Front(v),u);
                return P(s*(Width(v)+.04f*Sin(PI*u)),Height(v)+.035f*v*Sin(PI*u),z);
            }
            foreach(int s in new[]{-1,1}){
                if(s==1||!open){
                    int glassStart=indices.Count;
                    Patch(18,12,(u,v)=>End(u,v,s),Glass,V.forward*s);
                    Part(s==1?26:27,glassStart);
                    Patch(18,2,(u,v)=>End(u,v*.15f,s)+V.forward*s*.006f,body,V.forward*s);
                    Arc(u=>End(u,.15f,s),.015f,Trim);
                    Arc(u=>End(u,1,s),.026f,roof);
                }
                Arc(v=>End(s<0?0:1,v,1),.035f,body,12);
                if(open)continue;
                float pillar=fast?.39f:heavy?.24f:.48f;
                float Start(float v)=>(heavy?.088f:fast?.09f:.11f)+.061f*Pow(2*v-1,4);
                float Stop(float v)=>.978f-.048f*Pow(2*v-1,4);
                // Only build the painted frames around an actual opening.
                int sillTrim=indices.Count;
                Patch(20,3,(u,v)=>Side(u,v*.137f,s),body,V.right*s);
                Part(s<0?22:23,sillTrim);
                Patch(20,3,(u,v)=>Side(u,.935f+v*.065f,s),roof,V.right*s);
                Patch(5,16,(u,v)=>Side(u*Start(v),Lerp(.137f,.935f,v),s),body,V.right*s);
                Patch(5,16,(u,v)=>Side(Lerp(Stop(v),1,u),Lerp(.137f,.935f,v),s),body,V.right*s);
                V Window(float u,float v){
                    float h=Lerp(.137f,.935f,v);
                    return Side(Lerp(Start(v),Stop(v),u),h,s)+V.right*s*.007f;
                }
                int pane=indices.Count;
                Patch(20,16,Window,Glass,V.right*s);
                int trim=classic?Chrome:Trim;
                Arc(v=>Window(0,v),.012f,trim,12);Arc(v=>Window(1,v),.012f,trim,12);
                Arc(u=>Window(u,0),.012f,trim);Arc(u=>Window(u,1),.012f,trim);
                if(!heavy)Arc(v=>Window(pillar-.055f*v,v),.027f,Trim,9);
                Part(s<0?22:23,pane);
                Arc(v=>Side(0,v,s),.038f,body);
                Arc(u=>Side(u,1,s),.03f,roof);
            }
            if(!open){
                V Top(float u,float v){
                    float x=u*2-1,span=1-x*x;
                    return P(x*(minX+.04f*Sin(v*PI)),high+.046f*span+.035f*Sin(PI*v)+crown*span*Sin(PI*v)*.62f,
                        Lerp(bt-bow*.48f*span,ft+bow*.48f*span,v));
                }
                int roofStart=vertices.Count;
                Patch(24,16,Top,roof,V.up);
                FinishPanel(roofStart,9,roof);
            }
            for(int k=0;k<2;k++){
                var p=End(.12f+k*.41f,.19f,1);var q=End(.45f+k*.41f,.22f,1);
                Line(p+V.forward*.02f,q+V.forward*.03f,.014f,Black);

            }
        }
        void FinishPanel(int first,int zone,int fallback){
            int saved=car.panelColors!=null&&zone<car.panelColors.Length?car.panelColors[zone]:0;
            Color32 finish=ColorOf(saved==0?fallback:saved-1);
            finish.a=(byte)(140+zone);
            for(int i=first;i<colors.Count;i++)colors[i]=finish;
        }
        void BumperSkin(int side,float height,int finish){
            int first=vertices.Count;
            V Surface(float u,float v){
                float x=2*u-1, t=2*v-1;
                float wrap=.27f*Pow(Abs(x),6);
                return P(w*.988f*x,height+.095f*t,side*(l+.142f-wrap-.026f*Pow(t,4)));
            }
            Patch(44,10,Surface,finish,V.forward*side);
            FinishPanel(first,side>0?7:8,finish);
            foreach(float edge in new[]{0f,1f}){
                Patch(44,3,(u,v)=>Surface(u,edge)-V.forward*side*v*.145f,Trim,edge>0?V.up:V.down);
            }
        }
        void SoftNose(float nose,float sill,bool pickup,bool retro,bool fast){
            float lampY=nose-.095f;
            if(pickup){
                int capStart=indices.Count;
                Oval(P(0,nose-.008f,l-.53f),P(.584f,.18f,.65f),body,.47f);
                Part(16,capStart);
                Oval(P(0,lampY-.122f,l+.035f),P(.74f,.201f,.095f),Black,.52f);
                for(int i=0;i<3;i++){
                    float y=lampY-.23f+i*.108f;
                    Arc(u=>P((u-.5f)*1.21f,y+.025f*Sin(PI*u),l+.129f-.05f*Pow(2*u-1,2)),.025f,Chrome);
                }
            }else{
                Oval(P(0,sill+.204f,l+.024f),P(.566f,.106f,.088f),Black,.59f);
                if(fast){
                    Oval(P(0,sill+.041f,l-.011f),P(.797f,.062f,.151f),Trim,.56f);
                    for(int i=-1;i<=1;i+=2)Oval(P(i*.635f,sill+.181f,l+.036f),P(.112f,.062f,.04f),Black,.69f);
                    Oval(P(0,nose+.015f,l-.08f),P(.037f,.012f,.063f),Chrome);
                }
                for(int j=-1;j<=1;j++)Line(P(-.425f,sill+.19f+j*.036f,l+.113f),P(.425f,sill+.19f+j*.036f,l+.113f),.009f,Steel);
                if(!fast){
                    Oval(P(0,nose-.171f,l+.019f),P(.375f,.034f,.051f),Chrome);
                    Tube(P(0,nose-.17f,l+.046f),P(0,nose-.17f,l+.091f),.061f,Trim,24);
                }
            }
            for(int s=-1;s<=1;s+=2){
                float x=s*w*(pickup?.759f:.743f);
                float height=lampY+(fast?.093f:pickup?-.061f:.007f);
                var center=P(x,height,l-(pickup?.012f:.07f));
                var aim=P(.16f*s,pickup?.085f:fast?.64f:.44f,1).normalized;
                float rad=pickup?.138f:.132f;
                Oval(center-P(0,.041f,.205f),P(.21f,.214f,.309f),body,.85f);
                Tube(center-aim*.079f,center+aim*.07f,rad+.022f,body,32);
                Tube(center+aim*.07f,center+aim*.091f,rad+.009f,Chrome,32);
                Tube(center+aim*.091f,center+aim*.108f,rad,Black,32);
                Tube(center+aim*.108f,center+aim*.118f,rad*.854f,Lamp,32);
                Tube(center+aim*.118f,center+aim*.123f,rad*.69f,0xaac3cc,32);
                Projector(center+aim*.124f,aim,rad*.68f);
                Oval(P(x,nose-.303f,l-.042f),P(.082f,.027f,.082f),Amber);
            }
            if(!pickup){
                Oval(P(0,nose-.128f,l-.065f),P(w*.765f,.163f,.117f),body,.63f);
                Arc(u=>P((u-.5f)*.58f,nose-.18f,l+.058f-.023f*Pow(2*u-1,2)),.011f,Chrome);
            }
            for(int s=-1;s<=1;s+=2){
                float y=sill+(pickup?.163f:.089f);
                BumperSkin(s,y,retro?Chrome:Trim);
                Oval(P(0,y+.003f,s*(l+.15f)),P(.186f,.065f,.016f),White,.29f);
                for(int k=-3;k<=3;k++)Box(P(k*.041f,y,s*(l+.17f)),P(.018f,.06f,.006f),Black);
            }
        }
    }
}


