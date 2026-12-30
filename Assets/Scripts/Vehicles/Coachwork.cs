using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace JunkyardGarage
{
    // Each surface is built in metres, with the nose facing +Z. Keep tires separate for suspension.
    internal sealed partial class Coachwork
    {
        readonly List<V> vertices=new List<V>(), normals=new List<V>();
        readonly List<int> indices=new List<int>();
        readonly List<Color32> colors=new List<Color32>();
        const int Rubber=0x15191e, Steel=0x81909c, Chrome=0xc8d2d6, Trim=0x242c35, Black=0x080d13,
            Glass=0x142937, Red=0xeb2f25, Amber=0xff9628, Lamp=0xffefbd, White=0xf6efe1;
        static V P(float x,float y,float z)=>new V(x,y,z);
        static int Mix(int a,int b,float f){
            Color32 c=Color.Lerp(YardFleet.Tint(a),YardFleet.Tint(b),f);return c.r*65536+c.g*256+c.b;
        }
        static Color32 ColorOf(int rgb){
            Color32 c=YardFleet.Tint(rgb);
            c.a=(byte)(rgb==Glass?228:rgb==Lamp||rgb==Amber||rgb==Red?255:rgb==Steel||rgb==Chrome?195:
                rgb==Rubber||rgb==Black||rgb==Trim?24:111);
            return c;
        }
        void Face(V a,V b,V c,V d,int color,V outside){
            var n=V.Cross(b-a,c-a);
            if(n.sqrMagnitude<1e-14f)n=V.Cross(c-a,d-a);
            if(n.sqrMagnitude<1e-14f)return;
            if(V.Dot(n,outside)<0){var t=b;b=d;d=t;n=-n;}
            n.Normalize();int i=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            var col=ColorOf(color);
            if(color==body&&color!=Glass)col.a=158;
            for(int j=0;j<4;j++){colors.Add(col);normals.Add(n);}
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        void Box(V center,V size,int color,Quaternion q=default){
            if(q==default(Quaternion))q=Quaternion.identity;
            var x=q*V.right*size.x*.5f;var y=q*V.up*size.y*.5f;var z=q*V.forward*size.z*.5f;
            void Plane(V n,V u,V v){var p=center+n;Face(p-u-v,p+u-v,p+u+v,p-u+v,color,n);}
            Plane(x,y,z);Plane(-x,y,z);Plane(y,x,z);Plane(-y,x,z);Plane(z,x,y);Plane(-z,x,y);
        }
        void Line(V a,V b,float width,int color){
            var d=b-a;if(d.sqrMagnitude<.000001f)return;
            Box((a+b)*.5f,P(width,width,d.magnitude),color,Quaternion.FromToRotation(V.forward,d));
        }
        void Tube(V a,V b,float radius,int color,int sides=16,float inner=0){
            sides=Min(sides,radius>.21f?20:radius>.08f?12:radius>.026f?8:6);
            var axis=(b-a).normalized;
            var u=V.Cross(axis,Abs(axis.y)>.95f?V.forward:V.up).normalized;
            var v=V.Cross(axis,u);
            V Dir(int i)=>u*Cos(2*PI*i/sides)+v*Sin(2*PI*i/sides);
            for(int i=0;i<sides;i++){
                var x=Dir(i);var y=Dir(i+1);
                Face(a+x*radius,b+x*radius,b+y*radius,a+y*radius,color,x+y);
                Face(b+x*radius,b+y*radius,b+y*inner,b+x*inner,color,axis);
                Face(a+x*radius,a+y*radius,a+y*inner,a+x*inner,color,-axis);
                if(inner>0)Face(a+x*inner,b+x*inner,b+y*inner,a+y*inner,color,-x-y);
            }
        }
        // Keep alpha 228 for glass classification. Red stores film density on flagged panes.
        Color32 Film(Color32 source){
            int grade=Clamp(car?.windowFilm??0,0,3);
            if(source.a==228&&grade>0)return new Color32((byte)(grade*70),0,0,228);
            return source;
        }
        Mesh Finish(string name){
            if(car!=null&&car.windowFilm>0)
                for(int i=0;i<colors.Count;i++)colors[i]=Film(colors[i]);
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);var windows=new List<int>();var shell=new List<int>();
            for(int k=0;k<indices.Count;k+=3){
                var dest=colors[indices[k]].a==228?windows:shell;
                dest.Add(indices[k]);dest.Add(indices[k+1]);dest.Add(indices[k+2]);
            }
            mesh.subMeshCount=windows.Count>0?2:1;
            mesh.SetTriangles(shell,0);
            if(windows.Count>0)mesh.SetTriangles(windows,1);mesh.RecalculateBounds();
            vertices.Clear();normals.Clear();colors.Clear();indices.Clear();return mesh;
        }
        readonly ProjectCar car;
        readonly VehicleSpec spec;
        readonly int body,roof,rim,accent;
        readonly float r,w,l,axle;
        readonly bool heavy,bike;
        readonly string name;
        bool Is(string pattern)=>System.Text.RegularExpressions.Regex.IsMatch(name,pattern);
        public Coachwork(ProjectCar c,VehicleSpec s){
            car=c;spec=s;name=c.Name;heavy=s.dualRearWheels;bike=s.twoWheeler;
            int[] paint={0x267c83,0xc5392d,0xe89025,0x3f6783,0x658157,0x97332b,0xd7be8e,0x344058,0x90b3bf,0xf5aa23,0x33639b,0xd39024};
            body=c.paint>=0?c.paint:Is("Fire Truck")?0xb22022:Is("Taxi|School|Excavator|Backhoe|Skid Steer")?0xf6ad24:paint[c.model%paint.Length];
            roof=c.roof>=0?c.roof:c.model==34?0x252b2b:Is("Old Pickup|Compact|Copper|Camper|Classic|Retro|Cruiser|Taxi")?0xf6e5c1:body;
            rim=c.rims>=0?c.rims:new[]{Chrome,Trim,Chrome,Black,Steel,0xce9956,Chrome,White,0x947347,Steel,Chrome}[c.kit[2]];accent=c.graphicColor;
            r=s.wheelRadius;w=s.width*.5f;l=s.length*.5f;axle=s.wheelBase*.5f;
        }
        public Mesh Wheel(int side){
            RollingStock(side);
            return Finish("Alloy and tire");
        }
        void FeatherEdges(){
            if(car.edgePaint==null||car.edgePaint.Length!=60)return;
            for(int edge=0;edge<60;edge++){
                int paint=car.edgePaint[edge];
                if(paint==0)continue;
                int tag=140+edge/6,axis=edge%6/2;
                float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
                for(int i=0;i<colors.Count;i++)if(colors[i].a==tag){
                    float p=vertices[i][axis];lo=Min(lo,p);hi=Max(hi,p);
                }
                if(hi-lo<.001f)continue;
                Color32 tint=YardFleet.Tint(paint-1);tint.a=(byte)tag;
                for(int i=0;i<colors.Count;i++)if(colors[i].a==tag){
                    float u=InverseLerp(lo,hi,vertices[i][axis]);
                    float distance=(edge&1)==0?u:1-u;
                    colors[i]=Color32.Lerp(colors[i],tint,1-SmoothStep(0,1,distance/.68f));
                }
            }
        }
        void FrameMember(int stage,int side,out V a,out V b){
            float x=w*.58f,z=axle*.79f,y=r*.82f;
            if(stage==0){a=P(side*x,y,-z-.13f);b=P(side*x,y,z+.13f);}
            else if(stage==1){a=P(-x,y,side*z);b=P(x,y,side*z);}
            else{a=P(side*x,y,-z);b=P(-side*x,y,z);}
        }
        public void FrameJoint(int stage,int side,out V point,out V axis){
            FrameMember(stage,side,out var a,out var b);
            point=V.Lerp(a,b,.23f);axis=(b-a).normalized;
        }
        void TubeChassis(bool jig){
            int count=Clamp(car.tubeStage+(jig?1:0),0,3);
            for(int stage=0;stage<count;stage++)
            for(int side=-1;side<=1;side+=2){
                FrameMember(stage,side,out var a,out var b);
                FrameJoint(stage,side,out var p,out var axis);
                bool pending=stage==car.tubeStage;
                Tube(a,b,.034f,pending?Steel:0x394552,16);
                Tube(p-axis*.013f,p+axis*.013f,.038f,pending?0xb06d36:Chrome,16);
                if(stage==0)foreach(float end in new[]{.06f,.94f})
                    Box(V.Lerp(a,b,end)+V.up*.04f,P(.15f,.035f,.16f),Steel);
            }
        }
        public Mesh FrameJig(){TubeChassis(true);return Finish("Chassis welding jig");}
        public Mesh Body(){
            if(car.tubeStage>0)TubeChassis(false);
            if(!Machine()){
                if(car.model==5&&!car.siteTruck)OldPickup();
                else if((car.model==0||car.model==1||car.model==34)&&!car.siteTruck)Automobile();
                else if(!DownloadedShell()&&!ModelShell()){
                    if(bike)Motorcycle();
                    else if(Is("Excavator|Backhoe|Skid Steer|Gravel Gobbler"))Equipment();
                    else if(!StoreShell())Automobile();
                }
            RunningGear();}
            FeatherEdges();
            if(separated!=null)Extract();
            if(car.clean)for(int i=0;i<colors.Count;i++){var col=colors[i];if(col.a==111)col.a=156;colors[i]=col;}
            return Finish(name);
        }
    }
}


