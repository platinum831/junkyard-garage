using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // Millimetres, flat shaded quads. Each face owns its paint mask and assembly.
    [System.Serializable] sealed class PanelMesh {
        public int[] points,faces;
        public float[] cab;
        public int lamps,grille;
        public bool bed,sport;
    }
    static readonly Dictionary<int,PanelMesh> bodies=new Dictionary<int,PanelMesh>();
    bool ModelShell(){
        if(!bodies.TryGetValue(car.model,out var asset)){
            var file=Resources.Load<TextAsset>("Bodies/V"+car.model);
            if(!file)return false;
            asset=JsonUtility.FromJson<PanelMesh>(file.text);
            bodies.Add(car.model,asset);
        }
        var xyz=asset.points;
        V Point(int k)=>P(xyz[k*3],xyz[k*3+1],xyz[k*3+2])*.001f;
        var f=asset.faces;
        for(int i=0;i<f.Length;i+=7){
            int id=f[i],zone=f[i+1],code=f[i+2],start=indices.Count,first=vertices.Count;
            int tint=code==-1?body:code==-2?roof:code==-3?Glass:code==-4?accent:code;
            V a=Point(f[i+3]),b=Point(f[i+4]),c=Point(f[i+5]),d=Point(f[i+6]);
            Face(a,b,c,d,tint,V.Cross(b-a,c-a));
            if(zone>=0)FinishPanel(first,zone,tint);
            if(id>=0)Part(id,start);
        }
        if(bike){Motorcycle(true);return true;}
        float[] g=asset.cab;
        float back=g[0],front=g[1],rb=g[2],rf=g[3],belt=g[4],top=g[5],floor=g[6],nose=g[7];
        int style=asset.lamps;
        bool vintage=style==0||style==3;
        foreach(int s in new[]{-1,1}){
            int begin=indices.Count;
            V m=P(s*(w+.109f),belt+.098f,front-.14f);
            if(heavy){
                m=P(s*(w+.158f),belt+.394f,front-.21f);
                Line(P(s*w*.87f,belt+.027f,front-.19f),m-V.up*.128f,.034f,Trim);
                Line(P(s*w*.822f,belt+.616f,front-.27f),m+V.up*.14f,.031f,Trim);
                Box(m,P(.195f,.387f,.095f),Trim);
                Box(m-V.forward*.053f,P(.169f,.339f,.019f),Steel);
                Box(m+V.forward*.054f,P(.135f,.028f,.016f),Amber);
            }else{
            Line(P(s*w*.91f,belt-.04f,front-.08f),m,.043f,Trim);
            Tube(m+V.back*.048f,m+V.forward*.018f,heavy?.119f:.086f,vintage?Chrome:body,10);
            Tube(m+V.forward*.018f,m+V.forward*.065f,heavy?.095f:.065f,body,10);
            Tube(m-V.forward*.056f,m-V.forward*.049f,heavy?.108f:.073f,Steel,10);
            }
            if(car.graphics!=0)Graphics(s,axle-r-.08f,floor,belt);
            Part(s<0?22:23,begin);
            for(int j=0;j<(style==3?2:1);j++){
                V p=P(s*w*(style==3?.523f+j*.2f:.626f),nose-(heavy?.218f:asset.sport?.116f:.139f),l+.039f);
                if(vintage){
                    float radius=(style==3?.091f:.128f)*w;
                    Tube(p,p+V.forward*.064f,radius,Chrome,12);
                    Tube(p+V.forward*.065f,p+V.forward*.076f,radius*.87f,Black,12);
                    Tube(p+V.forward*.077f,p+V.forward*.086f,radius*.72f,Lamp,12);
                }
            }
            if(car.model==14){
                var pivot=P(s*1.19f,1.6f,.58f);var elbow=P(s*1.23f,1.84f,2.16f);var lip=P(s*1.23f,.52f,3.57f);
                Hydraulic(pivot,elbow,body);Hydraulic(elbow,lip,body);
                Tube(pivot-V.up*.39f,elbow-V.up*.09f,.07f,Chrome);
            }
        }
        if(car.model==14)Bucket(P(0,.4f,3.83f),2.8f);
        // Distinct work bodies and trim. Preserve the chassis sockets used by tools.
        if(car.model==14){
            for(int k=-5;k<=5;k++)Box(P(k*.145f,belt+.28f,-l),P(.077f,.44f,.08f),Black);
            Box(P(0,belt+.25f,-l+.82f),P(1.89f,.52f,1.63f),body);
            Box(P(0,belt+.55f,-l+.82f),P(1.92f,.065f,1.68f),Trim);
        }
        if(car.model==36){
            Box(P(0,top+.14f,0),P(.59f,.18f,.25f),Amber);
            for(int s=-1;s<=1;s+=2){
                int mark=indices.Count;
                for(int j=0;j<16;j++)for(int k=0;k<2;k++)
                    Box(P(s*(w+.018f),belt-.245f+k*.065f,-.56f+j*.07f),P(.026f,.066f,.071f),(j+k)%2==0?White:Black);
                Part(s<0?22:23,mark);
            }
        }
        if(car.model==9||car.model==34){
            foreach(int s in new[]{-1,1}){
                Line(P(s*w*.85f,belt,back),P(s*w*.76f,top+.11f,rb),.077f,Trim);
                Line(P(s*w*.76f,top+.11f,rb),P(s*w*.76f,top+.11f,rf),.077f,Trim);
                Line(P(s*w*.76f,top+.11f,rf),P(s*w*.85f,belt,front),.077f,Trim);
                Line(P(s*w*.76f,top+.11f,rb),P(-s*w*.76f,top+.11f,rb),.077f,Trim);
            }
            Tube(P(0,belt,-l),P(0,belt,-l-.21f),r,Black,16);
            Tube(P(0,belt,-l-.21f),P(0,belt,-l-.218f),r*.63f,Steel,10);
        }
        if(car.model==35||car.model==37){
            Box(P(0,top+.21f,-.59f),P(w*1.66f,.31f,.25f),White);
            for(int k=-4;k<=4;k++)Box(P(k*.154f,top+.21f,-.454f),P(.077f,.265f,.04f),car.model==35?Red:0xea8ab6);
        }
        if(car.model==45){
            for(int s=-1;s<=1;s+=2){
                Box(P(s*.38f,3.44f,-2),P(.055f,.11f,2.94f),Chrome);
                Box(P(s*.56f,top+.129f,rf-.24f),P(.64f,.13f,.245f),Red);
                for(int j=0;j<4;j++)Box(P(s*(w+.048f),belt+.91f,-2.93f+j*.56f),P(.045f,1.19f,.46f),Steel);
            }
        }
        if(car.model==37){
            // Serving hatch, folding counter and rolled awning inside the van silhouette.
            Box(P(0,1.738f,-1.78f),P(1.552f,1.132f,.245f),body);
            Box(P(0,2.241f,-1.775f),P(1.571f,.113f,.267f),roof);
            Box(P(0,1.237f,-1.10f),P(1.65f,.083f,1.784f),White);
            foreach(int s in new[]{-1,1}){
                Box(P(s*.775f,1.703f,-1.09f),P(.042f,.675f,1.42f),Trim);
                Box(P(s*.805f,1.695f,-1.09f),P(.026f,.604f,1.332f),Glass);
                Box(P(s*.87f,1.392f,-1.09f),P(.285f,.062f,1.46f),White);
                for(int k=0;k<9;k++){
                    int color=k%2==0?White:0xde7094;
                    Box(P(s*.914f,2.052f,-1.729f+k*.16f),P(.45f,.039f,.16f),color,Quaternion.Euler(0,0,-s*13));
                    Box(P(s*1.125f,1.961f,-1.729f+k*.16f),P(.032f,.1f,.16f),color);
                }
            }
            Box(P(0,1.74f,-1.923f),P(1.38f,.691f,.04f),Trim);
            Box(P(0,1.74f,-1.947f),P(1.29f,.617f,.03f),Glass);
        }
        if(car.model==38){
            Box(P(0,top+.125f,-.68f),P(1.15f,.15f,1.72f),White);
            Box(P(w,top-.09f,-.625f),P(.17f,.17f,4.5f),Steel);
        }
        if(car.model==29||car.model==62){
            var begin=indices.Count;
            Box(P(0,nose+.143f,l-.76f),P(.56f,.31f,.62f),Steel);
            for(int k=-1;k<=1;k++)Tube(P(k*.17f,nose+.218f,l-.46f),P(k*.17f,nose+.218f,l-.38f),.074f,Black,8);
            Part(16,begin);
        }
        Powertrain(front,nose,floor);
        OutsideCab(back,front,belt,floor,top);
        Cage(back,front,rb,rf,belt,top);
        Details(back,front,rb,rf,belt,top,asset.bed,asset.sport,false);
        return true;
    }
 }
}
