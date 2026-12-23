using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        void Equipment(){
            bool digger=car.model==11, compact=car.model==16, backhoe=car.model==21;
            float baseY=compact?.78f:digger?1.02f:1.16f;
            float cabX=digger?-.53f:0, half=compact?.54f:backhoe?.79f:.68f;
            float cabZ=compact?.36f:digger?.49f:backhoe?-.29f:.04f;
            float floor=baseY+.25f, ceiling=floor+(compact?1.46f:backhoe?2.17f:1.87f);
            float rear=cabZ-.79f,front=cabZ+.84f;
            int safety=car.paint<0?0xf2aa27:body;
            Box(P(0,baseY*.58f,0),P(1.68f,.48f,4.1f),Trim);
            foreach(int s in new[]{-1,1}){
                if(digger){
                    Box(P(s*.99f,.49f,0),P(.54f,.71f,4.04f),Black);
                    for(int n=-2;n<=2;n++){
                        V hub=P(s*1.22f,.49f,n*.802f);
                        Tube(hub,hub+V.right*s*.076f,.348f,Trim,10);
                        Tube(hub,hub+V.right*s*.095f,.178f,Steel,8);
                    }
                    for(int n=-10;n<=10;n++)foreach(float y in new[]{.105f,.89f})
                        Box(P(s*.985f,y,n*.202f),P(.585f,.109f,.157f),Rubber);
                }else{
                    foreach(int end in new[]{-1,1}){
                        V f=P(s*spec.track*.5f,r*2+.08f,end*axle);
                        Box(f,P(.57f,.109f,1.04f),safety);
                        for(int j=-1;j<=1;j+=2)Box(f+P(0,-.106f,.624f*j),P(.57f,.092f,.35f),safety,Quaternion.Euler(41*j,0,0));
                    }
                    for(int j=0;j<3;j++)Box(P(s*.936f,.38f+j*.245f,cabZ),P(.48f,.055f,.664f),Steel);
                }
            }
            if(digger)Tube(P(0,.86f,0),P(0,baseY+.12f,0),1.02f,Trim,12);
            Box(P(0,baseY+.104f,0),P(2.16f,.29f,4.32f),safety);
            int part=indices.Count;
            Box(P(0,baseY+.502f,-1.56f),P(1.34f,.49f,.842f),Steel);
            for(int k=-4;k<=4;k++)Box(P(k*.132f,baseY+.76f,-1.56f),P(.076f,.058f,.73f),Black);
            Part(17,part);
            part=indices.Count;
            Box(P(0,baseY+.517f,-1.61f),P(2.05f,.647f,1.11f),safety);
            Box(P(0,baseY+.858f,-1.61f),P(1.83f,.069f,1.09f),Trim);
            for(int k=-5;k<=5;k++)Box(P(k*.109f,baseY+.52f,-2.18f),P(.057f,.421f,.04f),Black);
            foreach(int s in new[]{-1,1})Box(P(.84f*s,baseY+.58f,-2.186f),P(.214f,.11f,.057f),Red);
            Part(16,part);
            OutsideCab(rear,front,floor+.8f,floor,ceiling,cabX,half*.82f);
            V Corner(int s,int e,int up)=>P(cabX+s*(half-up*.074f),up==1?ceiling:floor,cabZ+e*(.814f-up*(compact?.205f:.115f)));
            foreach(int s in new[]{-1,1}){
                var a=Corner(s,-1,0);var b=Corner(s,1,0);var c=Corner(s,1,1);var d=Corner(s,-1,1);
                Line(a,d,.086f,Black);Line(b,c,.086f,Black);
                part=indices.Count;
                Face(a,b,c,d,Glass,V.right*s);
                Line(V.Lerp(a,d,.27f),V.Lerp(b,c,.27f),.09f,Trim);
                if(compact)for(int k=1;k<=7;k++)Line(V.Lerp(a,b,k/8f),V.Lerp(d,c,k/8f),.04f,Black);
                Part(s<0?22:23,part);
                part=indices.Count;
                Face(Corner(-1,s,0),Corner(1,s,0),Corner(1,s,1),Corner(-1,s,1),Glass,V.forward*s);
                Part(s==1?26:27,part);
                Box(P(cabX+s*half*.72f,ceiling+.035f,cabZ+.829f),P(.218f,.106f,.065f),Lamp);
            }
            Box(P(cabX,ceiling+.046f,cabZ),P(half*2+.154f,.141f,1.625f),roof);
            Tube(P(cabX,ceiling+.112f,cabZ),P(cabX,ceiling+.27f,cabZ),.086f,Amber,8);
            if(!digger){
                foreach(int s in new[]{-1,1}){
                    V pivot=P(s*.954f,baseY+(compact?1.023f:.455f),compact?-.921f:.67f);
                    V elbow=P(s*1.014f,compact?1.55f:1.91f,compact?1.071f:1.92f);
                    V lip=P(s*1.014f,.51f,compact?2.21f:2.84f);
                    Hydraulic(pivot,elbow,safety);Hydraulic(elbow,lip,safety);
                    Tube(pivot-V.up*.41f,elbow-V.up*.103f,.076f,Chrome);
                }
                Bucket(P(0,.424f,compact?2.4f:3.05f),compact?2.26f:2.79f);
            }
            if(digger||backhoe){
                int dir=digger?1:-1;
                float offset=digger?.61f:0;
                V a=P(offset,baseY+.55f,dir*(digger?.56f:2.16f));
                V b=P(offset,ceiling+.18f,dir*(digger?1.243f:2.52f));
                V c=P(offset,ceiling+.58f,dir*(digger?2.78f:3.18f));
                V tip=P(offset,backhoe?1.46f:.814f,dir*(digger?3.39f:3.54f));
                Hydraulic(a,b,safety);Hydraulic(b,c,safety);Hydraulic(c,tip,safety);
                Tube(a+V.forward*dir*.38f,b-V.up*.23f,.075f,Chrome);
                Tube(b+V.up*.22f,c+V.up*.24f,.088f,Trim);
                Bucket(tip-V.up*.34f,.91f);
            }
        }
        void Hydraulic(V a,V b,int color){
            Line(a,b,.238f,color);
            Tube(a-V.right*.154f,a+V.right*.154f,.146f,Trim);
            Tube(a-V.right*.172f,a+V.right*.172f,.083f,Chrome);
            var shift=V.right*.163f;
            Tube(a+shift,V.Lerp(a,b,.49f)+shift,.066f,Trim);
            Tube(V.Lerp(a,b,.49f)+shift,b+shift,.043f,Chrome);
        }
        void Bucket(V p,float width){
            for(int i=0;i<12;i++){
                float a=i*.144f;
                Box(p+P(0,-.357f*Sin(a),-.359f*Cos(a)),P(width,.093f,.093f),Trim,Quaternion.Euler(-i*8,0,0));
            }
            Box(p+P(0,-.35f,.177f),P(width,.073f,.36f),Steel);
            for(int j=-1;j<=1;j+=2)Box(p+P(j*width*.5f,-.08f,-.072f),P(.071f,.556f,.574f),Trim,Quaternion.Euler(24,0,0));
            for(int i=-3;i<=3;i++)Box(p+P(i*width*.14f,-.34f,.412f),P(.073f,.072f,.245f),Steel);
        }
        public Mesh Cockpit(){
            if(!bike)return Cabin();
            Tube(P(-.42f,-.27f,.39f),P(.42f,-.27f,.39f),.022f,Chrome);
            Oval(P(0,-.45f,.23f),P(.243f,.17f,.45f),body);
            Tube(P(0,-.286f,.14f),P(0,-.267f,.14f),.056f,Chrome,24);
            for(int s=-1;s<=1;s+=2){
                Tube(P(s*.267f,-.27f,.39f),P(s*.43f,-.27f,.39f),.031f,Rubber);
                Tube(P(s*.23f,-.27f,.39f),P(s*.33f,-.064f,.414f),.009f,Chrome);
                Oval(P(s*.348f,-.059f,.416f),P(.087f,.045f,.021f),Steel,.55f);
                Line(P(s*.24f,-.266f,.398f),P(s*.41f,-.249f,.462f),.015f,Chrome);
                Box(P(.257f*s,-.244f,.38f),P(.045f,.021f,.049f),Red);
            }
            for(int j=-1;j<=1;j+=2){
                var p=P(.083f*j,-.167f,.39f);
                Tube(p,p+V.forward*.081f,.084f,Chrome,32);
                Tube(p-V.forward*.009f,p,.077f,Black,32);
                for(int i=-5;i<=5;i++){
                    float a=i*PI/7;var d=P(Sin(a),Cos(a),0);
                    Line(p+d*.056f-V.forward*.012f,p+d*.069f-V.forward*.012f,.005f,i>3?Red:Lamp);
                }
                Line(p-V.forward*.016f,p+P(j*.039f,.036f,-.016f),.006f,Red);
            }
            return Finish("Cockpit");
        }
    }
}






