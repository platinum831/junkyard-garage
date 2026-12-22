using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage
{
    internal sealed partial class Coachwork
    {
        void Equipment(){
            bool scoop=Is("Skid Steer|Gobbler|Backhoe");
            bool tracks=Is("Excavator");
            if(Is("Gobbler"))for(int i=-1;i<=1;i+=2){
                Line(P(i*.98f,1.64f,-.48f),P(i*.98f,2.55f,-2.44f),.23f,body);
                Tube(P(i*.89f,1.94f,-1.72f),P(i*.89f,2.84f,-1.72f),.085f,Steel);
            }
            int safety=car.paint>=0?body:0xe69a20;
            Box(P(0,.76f,0),P(1.74f,.56f,4.84f),Trim);
            for(int s=-1;s<=1;s+=2){
                if(tracks){
                    Box(P(s,.54f,0),P(.53f,.88f,4.08f),Rubber);
                    for(int i=0;i<24;i++)foreach(float y in new[]{.075f,1.003f})
                        Box(P(s,y,-1.925f+i*.167f),P(.585f,.079f,.126f),Trim);
                    for(int i=-3;i<=3;i++){
                        var a=P(1.27f*s,.48f,i*.5f);
                        Tube(a,a+V.right*s*.035f,.228f,Steel);
                        Tube(a,a+V.right*s*.049f,.14f,Trim);
                    }
                }else{
                    Box(P(s*.93f,1.042f,0),P(.57f,.108f,4.9f),safety);
                    for(int j=0;j<3;j++)Box(P(s*1.012f,.42f+j*.182f,-.17f),P(.4f,.053f,.68f),Steel);
                }
            }
            Tube(P(0,1,0),P(0,1.29f,0),1.02f,Black,32);
            int motorStart=indices.Count;
            Box(P(0,1.48f,-1.49f),P(1.29f,.59f,1.24f),Steel);
            for(int j=-4;j<=4;j++)Box(P(j*.124f,1.774f,-1.49f),P(.063f,.086f,.94f),Trim);
            Part(17,motorStart);motorStart=indices.Count;
            Oval(P(0,1.54f,-1.06f),P(1.148f,.47f,1.38f),safety,.42f);
            for(int j=0;j<9;j++)Box(P(0,1.53f+j*.046f,-2.418f),P(1.23f,.019f,.073f),Trim);
            Part(16,motorStart);
            float center=tracks?-.41f:0;
            Box(P(center,1.47f,.22f),P(1.33f,.43f,1.97f),safety);
            OutsideCab(-.61f,1.01f,2.36f,1.68f,3.13f,center,.53f);
            Oval(P(center,2.29f,.195f),P(.625f,.836f,.888f),Glass,.22f);
            for(int j=-1;j<=1;j+=2)foreach(int s in new[]{-1,1})
                Line(P(center+s*.63f,1.53f,.2f+j*.89f),P(center+s*.58f,3.07f,.2f+j*.826f),.095f,Trim);
            Oval(P(center,3.12f,.2f),P(.754f,.115f,1.02f),roof,.35f);
            Tube(P(center,3.2f,.05f),P(center,3.38f,.05f),.105f,Amber);
            foreach(int s in new[]{-1,1}){
                Box(P(center+s*.494f,3,1.084f),P(.211f,.121f,.075f),Lamp);
                for(int j=0;j<7;j++)Line(P(center+s*.627f,1.62f,-.5f+j*.21f),P(center+s*.627f,3,-.5f+j*.21f),.022f,Trim);
            }
            if(scoop){
                for(int i=-1;i<=1;i+=2){
                    var a=P(.907f*i,1.94f,-1.21f);var b=P(.97f*i,1.75f,1.41f);var c=P(.95f*i,.48f,2.65f);
                    Hydraulic(a,b,safety);Hydraulic(b,c,safety);
                    Tube(P(i*.96f,1.2f,-.91f),b,.073f,Chrome);
                }
                Bucket(P(0,.45f,2.87f),2.53f);
            }
            if(!scoop||Is("Backhoe")){
                int dir=scoop?-1:1;
                var a=P(.78f,1.45f,.74f*dir);var b=P(.79f,3.63f,1.52f*dir);var c=P(.8f,3.21f,2.68f*dir);
                var tip=P(.8f,.93f,2.39f*dir);
                Hydraulic(a,b,safety);Hydraulic(b,c,safety);Hydraulic(c,tip,safety);
                Tube(a+V.forward*.36f,b+V.down*.3f,.083f,Steel);
                Tube(b+V.up*.21f,c+V.up*.28f,.077f,Chrome);
                Bucket(tip-V.up*.32f,.89f);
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






