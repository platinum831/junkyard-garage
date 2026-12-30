using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // Interior coordinates relative to the driver's eyes. The shop strips the seats for access.
    bool Bench=>!heavy&&!Is("Pickup|Roadster|Coupe|GT|Hot Rod|Track Car|Convertible|Dune");
    float SeatBack=>Bench?-1.6f:-.87f;
    public Mesh Cabin(bool stripped=false) {
        AddCabin(stripped,false);
        return Finish("Full interior");
    }
    void AddCabin(bool stripped,bool exterior){
        float cx=-spec.eyeSide, side=w*.93f, top=heavy?.46f:.206f;
        V C(float x,float y,float z)=>P(cx+x,y,z);
        bool open=Is("Roadster|Convertible|Dune|Excavator|Backhoe|Steer|Gobbler");
        bool bench=Bench;
        int leather=new[]{Is("Luxury|Vintage|Old Pickup")?0x995b37:0x37424c,0x374152,0x86242c,0xbc8754,0xb33529}[car.kit[17]];
        int dash=car.kit[19]==2?0x84472b:heavy?0x343c43:0x202932;
        float back=SeatBack;
        Box(C(0,-1.01f,(back+.83f)/2),P(2*side,.08f,.83f-back),Rubber);
        Box(C(0,-.61f,back),P(2*side,.82f,.06f),Trim);
        if(!open&&!exterior){
            Box(C(0,top+.025f,(back+.37f)/2),P(1.8f*side,.055f,.37f-back),0x97948d);
            Box(C(0,top-.022f,-.15f),P(.22f,.035f,.112f),White);
            Box(C(0,top-.024f,.327f),P(1.74f*side,.067f,.09f),Trim);
        }
        for(int s=-1;s<=1;s+=2){
            float x=side*s;int panel=indices.Count;
            if(exterior&&car.model==34)Box(C(x,-.604f,.161f),P(.063f,.75f,1.289f),dash);
            else if(exterior&&(car.model==0||car.model==1)){
                // Match the inner card to the door cut, not the full cabin length.
                float lo=car.model==0?-.602f:-.613f,hi=car.model==0?.795f:.85f;
                Box(C(x,-.604f,(lo+hi)*.5f),P(.063f,.75f,hi-lo),dash);
            }else Box(C(x,-.604f,(back+.72f)/2),P(.063f,.75f,.72f-back),dash);
            Box(C(x*.948f,-.43f,.03f),P(.057f,.236f,.916f),leather);
            Box(C(x*.902f,-.51f,.02f),P(.123f,.052f,.46f),Trim);
            Line(C(x*.90f,-.356f,.205f),C(x*.90f,-.336f,.315f),.023f,Chrome);
            Tube(C(x*.96f,-.736f,.38f),C(x*.91f,-.736f,.38f),.096f,Black,24);
            if(exterior)Part(s<0?22:23,panel);
            if(!exterior)Line(C(x,-.255f,.695f),C(x*.81f,top,.325f),.054f,Trim);
            if(!open&&!exterior){
                Line(C(x,-.25f,-.37f),C(x*.83f,top,-.37f),.096f,Trim);
                Line(C(x,-.25f,back),C(x*.82f,top,back),.09f,Trim);
                Line(C(x*.82f,top,.32f),C(x*.82f,top,back),.06f,Trim);
                Box(C(x*.55f,top-.036f,.302f),P(side*.63f,.095f,.035f),dash);
            }
            if(!stripped){
                int chair=indices.Count;
                float dx=s*Abs(spec.eyeSide);
                Box(C(dx,-.811f,-.052f),P(.345f,.226f,.383f),Trim);
                foreach(int track in new[]{-1,1})Box(C(dx+.166f*track,-.924f,0),P(.044f,.074f,.57f),Steel);
                Oval(C(dx,-.655f,.012f),P(.261f,.104f,.31f),leather,.46f);
                Oval(C(dx,-.355f,-.251f),P(.247f,.36f,.109f),leather,.48f);
                Oval(C(dx,-.31f,-.153f),P(.167f,.278f,.04f),Mix(leather,Black,.25f),.51f);
                for(int j=-1;j<=1;j+=2){
                    Tube(C(dx+j*.074f,-.09f,-.25f),C(dx+j*.074f,.046f,-.25f),.012f,Chrome);
                    Line(C(dx+j*.14f,-.54f,-.108f),C(dx+j*.14f,-.09f,-.108f),.004f,White);
                }
                Oval(C(dx,.058f,-.235f),P(.147f,.092f,.085f),leather,.51f);
                Box(C(dx*.36f,-.619f,-.134f),P(.035f,.113f,.054f),Red);
                if(exterior)Part(s<0?24:25,chair);
                if(!exterior)Line(C(x*.84f,.044f,-.37f),C(x*.82f,-.74f,-.29f),.043f,Black);
            }
        }
        if(Is("Excavator|Backhoe|Gobbler|Steer")){
            foreach(int s in new[]{-1,1}){
                Tube(P(.322f*s,-.729f,.169f),P(.322f*s,-.345f,.216f),.018f,Steel);
                Oval(P(.322f*s,-.345f,.216f),P(.047f,.064f,.044f),Rubber);
                Box(P(.322f*s,-.298f,.209f),P(.023f,.018f,.02f),Amber);
                for(int i=0;i<6;i++)Line(C(side*s*.87f,-.26f,-.34f+i*.15f),C(side*s*.87f,top,-.34f+i*.15f),.019f,Trim);
            }
        }
        if(bench&&!stripped){
            Oval(C(0,-.651f,-1.19f),P(side*.9f,.106f,.327f),leather,.4f);
            Oval(C(0,-.406f,-1.45f),P(side*.9f,.303f,.104f),leather,.39f);
            foreach(int s in new[]{-1,1})Oval(C(s*.4f,-.069f,-1.45f),P(.162f,.113f,.082f),leather,.45f);
        }
        Box(C(0,-.62f,.81f),P(2*side,.74f,.08f),Rubber);
        Oval(C(0,-.355f,.646f),P(side,.162f,.176f),dash,.32f);
        if(!exterior)Oval(C(0,-.437f,1.29f),P(w,.14f,.62f),body,.43f);
        Box(C(0,-.61f,.511f),P(.285f,.497f,.235f),dash);
        Box(C(0,-.32f,.458f),P(.257f,.157f,.028f),Black);
        for(int j=-3;j<=3;j++)Box(C(j*.03f,-.334f,.44f),P(.014f,.037f+.034f*Cos(j*2),.007f),0x38c6ba);
        for(int i=-1;i<=1;i++){
            var p=C(i*.088f,-.462f,.384f);
            Tube(p,p+V.forward*.03f,.033f,Chrome);
            Tube(p-V.forward*.009f,p,.027f,Black);
            Line(p-V.forward*.011f,p+P(.01f,.016f,-.011f),.005f,White);
            var pad=P(i*.111f,-.852f,.554f);
            Line(pad,pad+P(0,.209f,.128f),.023f,Steel);
            Box(pad,P(.067f,i==1?.145f:.086f,.024f),Rubber);
            for(int k=-2;k<=2;k++)Box(pad+P(0,.014f*k,-.014f),P(.06f,.004f,.005f),Steel);
        }
        Box(C(0,-.824f,-.052f),P(.218f,.337f,1.02f),Trim);
        Tube(C(0,-.68f,.165f),C(0,-.493f,.12f),.018f,Steel);
        Oval(C(0,-.49f,.12f),P(.041f,.05f,.043f),leather);
        Line(C(.074f,-.648f,-.148f),C(.074f,-.56f,.045f),.035f,Black);
        Tube(C(0,-.67f,-.122f),C(0,-.637f,-.122f),.051f,Steel,24,.044f);
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<6;i++)Box(C(s*side*.82f,-.271f-i*.013f,.468f),P(.164f,.006f,.019f),Steel);
            var p=P(.083f*s,-.195f,.451f);
            Tube(p,p+V.forward*.071f,.083f,Chrome,36);
            Tube(p-V.forward*.008f,p,.075f,Black,36);
            for(int i=-5;i<=5;i++){
                float a=i*PI/7;var d=P(Sin(a),Cos(a),0);
                Line(p+d*.055f-V.forward*.012f,p+d*.068f-V.forward*.012f,.004f,i>3?Red:Lamp);
            }
            Line(p-V.forward*.016f,p+P(s*.039f,.036f,-.016f),.005f,Red);
        }
        var hub=P(0,-.27f,.329f);
        Tube(hub,hub+V.forward*.26f,.043f,Black);
        Tube(hub,hub+V.forward*.032f,.167f,car.kit[18]==2?0x84472b:Rubber,48,.146f);
        for(int i=-1;i<=1;i++)Line(hub,hub+P(.15f*i,i==0?-.15f:.012f,.01f),.027f,Steel);
        Oval(hub,P(.062f,.057f,.031f),Trim);
        Line(C(0,top,.32f),C(0,.073f,.375f),.019f,Black);
        Box(C(0,.073f,.375f),P(.236f,.067f,.027f),Black);
        Box(C(0,.073f,.359f),P(.214f,.052f,.006f),Steel);
        if(!exterior)for(int stage=0;stage<car.cage;stage++)Rails(stage,false);
        if(stripped)Rails(car.cage,true);
    }
    public void Joint(int stage,int s,out V joint,out V axis){
        float x=-spec.eyeSide+s*w*.757f,h=heavy?.325f:.128f;
        V a=P(x,h,-.385f),b=P(x,-.815f,-.385f);
        switch(stage){
            case 1:b=P(x,-.466f,-.795f);break;
            case 2:a=P(x,h,.272f);b=P(x,-.772f,.69f);break;
            case 3:a=P(x,-.213f,-.385f);b=P(x,-.683f,.632f);break;
        }
        if(stage==0)a-=V.up*BendRadius;
        if(stage==1)a-=V.right*s*BendRadius;
        axis=(b-a).normalized;
        joint=a+axis*(stage==3?.206f:.091f);
    }
    float BendRadius=>Clamp(car.hoopRadius,0,180)*.001f;
    // Two circular quarter bends tangent to the upright legs and roof span.
    void BentHoop(V left,V right,V footL,V footR,int color){
        float radius=BendRadius;
        var across=(right-left).normalized;
        Tube(left+across*radius,right-across*radius,.034f,color,18);
        for(int side=-1;side<=1;side+=2){
            var top=side<0?left:right;
            var inward=-side*across;
            var center=top+inward*radius-V.up*radius;
            var prev=top-V.up*radius;
            Tube(side<0?footL:footR,prev,.034f,color,18);
            for(int k=1;k<=10;k++){
                float t=k*PI/20;
                var p=center+radius*(V.up*Sin(t)-inward*Cos(t));
                Tube(prev,p,.034f,color,18);
                prev=p;
            }
        }
    }
    void Rails(int stage,bool raw){
        int color=raw?Steel:new[]{0xd54b24,Chrome,Black,White,body,accent}[car.cageFinish];
        float h=heavy?.325f:.128f;
        V At(int s,float y,float z)=>P(-spec.eyeSide+s*w*.757f,y,z);
        for(int s=-1;s<=1;s+=2){
            var a=At(s,h,-.385f);var b=At(s,-.815f,-.385f);var f=At(s,h,.272f);
            if(stage!=0)a-=V.right*s*BendRadius;
            if(stage==0&&BendRadius==0)Tube(a,b,.034f,color,28);
            if(stage==1)Tube(a,At(s,-.466f,-.795f),.034f,color,28);
            if(stage==2){Tube(a,f,.034f,color,28);Tube(f,At(s,-.772f,.69f),.034f,color,28);}
            if(stage==3){
                Tube(At(s,-.213f,-.385f),At(s,-.683f,.632f),.034f,color,28);
                Tube(a,At(-s,-.69f,-.385f),.031f,color);
            }
            Joint(stage,s,out var p,out var d);
            Tube(p+d*.005f,p+d*.05f,.039f,raw?0x505963:color,40);
            if(!raw)Tube(p-d*.004f,p+d*.006f,.04f,Steel,40);
        }
        if(stage==0&&BendRadius>0)
            BentHoop(At(-1,h,-.385f),At(1,h,-.385f),At(-1,-.815f,-.385f),At(1,-.815f,-.385f),color);
        else if(stage==0||stage==2){
            float z=stage==0?-.385f:.272f;
            Tube(At(-1,h,z),At(1,h,z),.034f,color,28);
        }
    }
    public Mesh Gun(){
        var neck=P(.046f,-.039f,-.059f);var grip=P(.091f,-.084f,-.102f);
        Tube(V.zero,neck*.32f,.0011f,Steel);
        Tube(neck*.1f,neck*.54f,.009f,0xb26a3f,24);
        Tube(neck*.54f,neck,.007f,Steel);
        Tube(neck,grip,.018f,0xb84524,24);
        Tube(neck,neck+(grip-neck)*.21f,.019f,Trim);
        Oval(grip,P(.048f,.056f,.042f),0x915632,.6f);
        for(int i=0;i<4;i++)Oval(grip+P(-.034f+i*.011f,.028f-i*.014f,.022f),P(.018f,.011f,.024f),0xc08449,.58f);
        Tube(grip,grip+P(.107f,-.139f,-.068f),.052f,0x273344);
        return Finish("Torch and gauntlet");
    }
 }
}




