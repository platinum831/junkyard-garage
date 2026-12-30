using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public static partial class WorldBuilder {
    // Keep the road plane at y=0 across both abutments so WheelColliders cross without a step.
    // Align imported art using its rendered bounds, independent of the author's pivot.
    static GameObject Landmark(string path,V basePoint,float span,float yaw,bool solid=true){
        string key=System.IO.Path.GetFileName(path).Trim().Replace(" ","");
        string id=key=="Mill"?"VillageMill":key=="Warehouse01"?"VillageStore":key=="WatchTower"?"Lookout":key;
        if(id.StartsWith("House")||id=="VillageMill"||id=="VillageStore"||id=="Lookout"||id=="Grandstand"){
            var custom=CountyBuilding(id,root,basePoint,Quaternion.Euler(0,yaw,0));
            if(custom)return custom;
        }
        var asset=Resources.Load<GameObject>("LocalFleet/"+path);
        if(!asset)return null;
        var group=new GameObject(asset.name);
        group.transform.SetParent(root,false);
        group.transform.localPosition=basePoint;
        var model=UnityEngine.Object.Instantiate(asset,group.transform,false);
        foreach(var col in model.GetComponentsInChildren<Collider>())col.enabled=false;
        var rs=model.GetComponentsInChildren<Renderer>();
        if(rs.Length==0){UnityEngine.Object.Destroy(group);return null;}
        // Some store prefabs ship with URP materials. Keep their texture atlases in built-in Unity.
        foreach(var r in rs){
            var slots=r.sharedMaterials;
            bool changed=false;
            for(int j=0;j<slots.Length;j++){
                var source=slots[j];
                if(!source||source.shader.isSupported&&source.shader.name!="Hidden/InternalErrorShader")continue;
                var replacement=Lit("#ffffff");
                replacement.mainTexture=source.mainTexture;
                slots[j]=replacement;changed=true;
            }
            if(changed)r.sharedMaterials=slots;
        }
        var b=rs[0].bounds;
        foreach(var r in rs)b.Encapsulate(r.bounds);
        float scale=span/Mathf.Max(.01f,b.size.x,b.size.z);
        model.transform.localPosition-=group.transform.InverseTransformPoint(b.center-V.up*b.extents.y);
        group.transform.localScale=V.one*scale;
        group.transform.localRotation=Quaternion.Euler(0,yaw,0);
        if(solid){
            var c=group.AddComponent<BoxCollider>();
            c.center=V.up*b.extents.y;
            c.size=V.Scale(b.size,new V(.86f,1,.86f));
        }
        return group;
    }
    static void MillVillage(){
        const string p="Skyden_Games/Low Poly Environment/Prefabs/";
        Landmark(p+"Mill ",new V(-182,0,-207),13,12);
        Landmark(p+"Warehouse01",new V(-206,0,-203),16,90);
        Landmark(p+"Cart01",new V(-196,0,-195),3,-30);
        Landmark(p+"Water Well",new V(-169,0,-196),3,28);
        for(int i=0;i<5;i++)Landmark(p+"House "+(i+1)+" ",new V(-158+i*16,0,-204-(i%2)*5),11,180+i*4);
        Landmark(p+"Watch Tower ",new V(193,0,131),8,35);
        Landmark(p+"Tent 1 ",new V(184,0,121),4,15);
        Landmark(p+"Tent 2 ",new V(190,0,118),4,-50);
        for(int side=-1;side<=1;side+=2)for(int i=-3;i<=3;i++)
            Landmark(p+"Mountain 1",new V(i*85,-17,side*345),58+12*Mathf.Sin(i*5),i*53,false);
    }
    static void SouthPaddock(){
        const string road="BrokenVector/LowPolyRoadPack/Prefabs/";
        const string race="ANIMA_PROXIMA/Racing_Pack/EnvironmentDemo/Prefabs/";
        const string works="Low Poly Heavy Machinery Pack Demo/Prefabs/";
        const string nature="SimpleNaturePack/Prefabs/";
        const string wind="Nicrom/Shaders/Wind/Prefabs/";
        for(int i=0;i<4;i++)
            Street(root,"Blacktop",-134,-171+6*i,0,9,6);
        var asphalt=Lit("#41454c");asphalt.SetFloat("_Surface",2);
        Box(root,"Pit apron",new V(-152,.009f,-142),70*V.right+.018f*V.up+28*V.forward,asphalt,false,false);
        for(int i=0;i<6;i++)Box(root,"Pit line",new V(-182+i*6,.023f,-135),new V(.11f,.005f,10),Lit("#ece8da"),false,false);
        Landmark(race+"Environment/Street/Grandstand",new V(-179,0,-163),32,180);
        Landmark(race+"Environment/Billboards/Billboard_Start",new V(-208,0,-164),10,165);
        Landmark(race+"Props/Start_Finish_Gate/Gate_Finish",new V(-134,0,-161),16,90,false);
        for(int k=0;k<6;k++)if(!YardProp(151,new V(-140,0,-171+k*3.4f)))Landmark(race+"Props/Traffic_Cone",new V(-140,0,-171+k*3.4f),.54f,0,false);
        Landmark("LowPolyVehicle1/Prefabs/vehicle1-red",new V(-179,0,-135),4.6f,180);
        Landmark("LowPolyVehicle2/Prefabs/vehicle2-blue",new V(-173,0,-135),4.6f,180);
        void Crew(V point,float yaw,string id){
            var person=Landmark("Floreswa/Prefabs/"+id,point,1.12f,yaw,false);
            if(!person)return;
            foreach(var bone in person.GetComponentsInChildren<Transform>()){
                if(!bone.name.StartsWith("upper_arm.")||bone.childCount==0)continue;
                var arm=bone.GetChild(0).position-bone.position;
                var rest=V.down+person.transform.forward*.16f+arm.normalized*.21f;
                bone.rotation=Quaternion.FromToRotation(arm,rest)*bone.rotation;
            }
            var skin=person.GetComponentInChildren<SkinnedMeshRenderer>();
            if(skin){
                var mesh=new Mesh();skin.BakeMesh(mesh);
                var feet=skin.transform.TransformPoint(mesh.vertices[0]);
                foreach(var v in mesh.vertices){
                    var p=skin.transform.TransformPoint(v);
                    if(p.y<feet.y)feet=p;
                }
                person.transform.position+=V.up*(point.y-feet.y);
                UnityEngine.Object.Destroy(mesh);
            }
            var c=person.AddComponent<CapsuleCollider>();
            c.height=2.62f;c.radius=.34f;c.center=V.up*1.31f;
        }
        Crew(new V(-176,0,-138),145,"male01_1");
        Crew(new V(-174.5f,0,-139.4f),-40,"male03_1");
        void DisplayMachine(int id,V position,float yaw){
            var fleet=YardFleet.Create(new ProjectCar{model=id},root);
            fleet.name="West Works "+id;
            var bounds=fleet.GetComponent<Renderer>().bounds;
            foreach(var part in fleet.GetComponentsInChildren<Renderer>())bounds.Encapsulate(part.bounds);
            var box=fleet.gameObject.AddComponent<BoxCollider>();
            box.center=fleet.transform.InverseTransformPoint(bounds.center);box.size=bounds.size;
            fleet.transform.localPosition=position;
            fleet.transform.localRotation=Quaternion.Euler(0,yaw,0);
        }
        DisplayMachine(11,new V(-207,0,-144),42);
        DisplayMachine(16,new V(-198,0,-142),130);
        for(int i=0;i<4;i++)if(!YardProp(130,new V(-208+i*3,0,-152),0,true))Landmark(works+"Barrier_2",new V(-208+i*3,0,-152),2.9f,0);
        for(int i=0;i<12;i++){
            float x=-213+i*8;
            if(Mathf.Abs(x+134)<9)continue;
            // Keep the landscaping in the gaps between the store, mill and cottage porches.
            if(i==1||i==4)continue;
            if(i==7||i==11)x-=6;
            Tree("SideTree",new V(x,0,-199-i%3),1.1f,true,Lit("#604132"),Lit("#65874c"));
            Landmark(nature+"Bush_01",new V(x+2,0,-198),1.3f,i*38,false);
            Landmark(nature+"Flowers_01",new V(x+2.9f,0,-197.6f),.65f,i*19,false);
            for(int j=0;j<3;j++)Landmark(wind+"LPW_Grass_A1_50cm_01",new V(x+j*.49f,0,-197),.48f,i*17+j*25,false);
        }
    }
    // Interpolate on the same diagonals as the ground collider. Excavated tiles
    // sample this surface at half-metre intervals without changing its perimeter.
    static readonly float[,] heights=BuildHeights();
    static float[,] BuildHeights(){
        var h=new float[153,107];
        for(int u=0;u<153;u++)for(int v=0;v<107;v++){
            float x=u*4-300,z=v*5-260;
            float margin=Mathf.Max(Mathf.Abs(x)-252,Mathf.Abs(z)-220);
            if(margin<=0)continue;
            float river=Mathf.Clamp01((Mathf.Abs(x-126)-24)/20);
            float rise=Mathf.SmoothStep(0,1,margin/39)*river;
            h[u,v]=rise*(1.45f+5.8f*Mathf.PerlinNoise(u*.17f,v*.19f)+1.25f*Mathf.Sin(u*.38f+v*.4f));
        }
        return h;
    }
    internal static float Grade(float x,float z){
        float a=Mathf.Clamp((x+300)/4,0,150),b=Mathf.Clamp((z+260)/5,0,104);
        int u=(int)a,v=(int)b;a-=u;b-=v;
        float e=heights[u+1,v],n=heights[u,v+1];
        return a+b<=1?heights[u,v]*(1-a-b)+a*e+b*n:
            heights[u+1,v+1]*(a+b-1)+(1-a)*n+(1-b)*e;
    }
    static void Valley(){
        MillVillage();
        SouthPaddock();
        var grass=Lit("#435638");grass.SetFloat("_Surface",1);var road=Lit("#353940");road.SetFloat("_Surface",2);var line=Lit("#dbb865");
        var rail=Lit("#82919a");var rust=Lit("#b34c29");var stone=Lit("#61645b");
        var trunk=Lit("#604132");var pine=Lit("#2d583e");var sage=Lit("#65874c");
        Box(root,"West bank",new V(-96,-2,0),new V(408,4,520),grass,true,false);
        Box(root,"East bank",new V(222,-2,0),new V(156,4,520),grass,true,false);
        var water=new Material(Resources.Load<Shader>("Shaders/River"));
        Box(root,"Mill River",new V(126,-2.25f,0),new V(36,.5f,660),water,false,false);
        void GuidePosts(float x,float z,float length,bool east){
            V Size(float a,float h,float b)=>east?new V(a,h,b):new V(b,h,a);
            var pos=new V(x,.008f,z);

            for(int side=-1;side<=1;side+=2){
                for(float t=-length/2+6;t<length/2;t+=12){
                    V edge=pos+Size(t,.013f,5.56f*side);
                    if(Mathf.Abs(edge.x-126)<21||Mathf.Abs(Mathf.Abs(edge.x)-96)<11||Mathf.Abs(edge.x-162)<11||Mathf.Abs(edge.z-2)<10&&!east)continue;
                    if(Mathf.Abs(edge.x)>209&&Mathf.Abs(edge.z)>149)continue;
                    if(t+24<length/2&&Mathf.Abs(edge.x)>48&&Mathf.Abs(edge.z)>46){
                        V post=edge+Size(0,.36f,side*1.46f);
                        Box(root,"Guide post",post,Size(.105f,.77f,.105f),rail,false,false);
                        Box(root,"Amber reflector",post+V.up*.24f,Size(.118f,.11f,.116f),line,false,false);
                    }
                }
            }
        }
        foreach(int sign in new[]{-1,1}){
            GuidePosts(0,sign*180,492,true);GuidePosts(sign*240,0,360,false);
            GuidePosts(sign*96,0,360,false);
        }
        GuidePosts(137,2,206,true);GuidePosts(-137,2,206,true);
        GuidePosts(162,0,360,false);GuidePosts(-28,107,146,false);GuidePosts(0,-107,146,false);
        foreach(float z in new[]{-180,2,180}){
            Box(root,"Bridge deck",new V(126,-.36f,z),new V(36,.72f,13),stone,true);
            for(int s=-1;s<=1;s+=2){
                float edge=z+s*6.24f;
                Box(root,"Bridge parapet",new V(126,.44f,edge),new V(38,.88f,.42f),rail,true);
                Box(root,"Bridge beam",new V(126,-.52f,edge),new V(38,.67f,.58f),rust);
                if(z==2){
                    for(int i=0;i<=6;i++){
                        float x=108+6*i;
                        Box(root,"Truss post",new V(x,3.74f,edge),new V(.28f,7.48f,.28f),rust,true);
                        if(i<6)Box(root,"Truss brace",new V(x+3,4,edge),new V(.22f,8.93f,.22f),rust).transform.rotation=Quaternion.Euler(0,0,i%2==0?43:-43);
                        if(s==1)Box(root,"Cross beam",new V(x,7.43f,z),new V(.31f,.35f,12.7f),rust);
                    }
                    Box(root,"Top chord",new V(126,7.4f,edge),new V(36.6f,.41f,.37f),rust);
                }
            }
        }
        foreach(float x in new[]{107.6f,144.4f}){
            Box(root,"River wall",new V(x,-1.38f,0),new V(.83f,2.76f,520),stone,true);
            foreach(var pair in new[]{new Vector2(-260,-186),new Vector2(-174,-4),new Vector2(8,174),new Vector2(186,260)}){
                float mid=(pair.x+pair.y)/2;
                Box(root,"Bank barrier",new V(x,.53f,mid),new V(.31f,.47f,pair.y-pair.x),rail,true);
                for(float z=pair.x;z<pair.y;z+=7)Box(root,"Guard post",new V(x,.42f,z),new V(.29f,.84f,.25f),stone);
            }
            for(int j=0;j<81;j++){
                float z=-252+j*6.3f;
                float r=1.1f+.66f*Mathf.Sin(j*42+x);
                var boulder=NatureModel("Rock Type2 04");
                if(boulder){
                    var rock=UnityEngine.Object.Instantiate(boulder,root,false);
                    rock.transform.localPosition=new V(x+(x<126?1:-1)*.47f,-2.12f,z);
                    rock.transform.localScale*=r*1.86f;
                    rock.transform.Rotate(V.up,z*19,Space.World);
                }else Sphere(root,"River rock",new V(x+(x<126?1:-1)*.47f,-1.81f,z),new V(2*r,1.62f*r,3*r),stone,false);
            }
        }
        Building("Marina",194,53,30,24,8,Face.West,"#427181","#e7e5c5","MARINA","#b8ffe5",1,1);
        Building("Sawmill",205,-99,39,34,10,Face.East,"#914630","#f2d5a0","MILL","#ffe7b0",1,1);
        Building("Freight", -187,116,46,33,10,Face.South,"#445566","#dc9534","FREIGHT","#ffda92",1,1);
        Building("Speedway",-164,-107,44,24,7,Face.East,"#8f282c","#eeeeea","RACE SHOP","#ffe7b0",1,1);
        Building("Riverside",52,135,36,21,9,Face.East,"#627173","#ddc497","RIVER INN","#ffe7b0",2,1);
        Box(root,"Practice pad",new V(-167,.005f,-58),new V(113,.01f,95),road);
        for(int i=0;i<8;i++){
            Box(root,"Slalom",new V(-213+i*13,.42f,-56+(i%2)*9),new V(.65f,.84f,.65f),rust,true);
            Box(root,"Cargo",new V(185+(i%4)*5,1.5f,-44+(i/4)*14),new V(4,3,11),i%2==0?rust:rail,true);
        }
        var rng=new System.Random(312);
        for(int i=0;i<290;i++){
            int x=rng.Next(-292,292),z=rng.Next(-250,250);
            if(x>-234&&x< -211&&z>43&&z<163)continue;
            if(x>-220&&x<-80&&z<-124&&z>-227)continue;
            if(Mathf.Abs(x)<76&&Mathf.Abs(z)<75||x>88&&x<172||Mathf.Abs(z-2)<13||Mathf.Abs(Mathf.Abs(z)-180)<13
               ||Mathf.Abs(Mathf.Abs(x)-240)<13||Mathf.Abs(x+96)<13||Mathf.Abs(x+28)<12||Mathf.Abs(x)<12
               ||x>170&&x<236&&Mathf.Abs(z)<150||x<-108&&x>-224&&Mathf.Abs(z)<152||x>22&&x<84&&z>100&&z<158)continue;
            Tree("Valley pine",new V(x,Grade(x,z),z),1.15f+(i%7)*.21f,true,trunk,i%3==0?sage:pine);
        }
        var trees=new System.Collections.Generic.List<V>();
        foreach(Transform t in root)if(t.name=="Valley pine")trees.Add(t.localPosition);
        // Leave open lanes between groves for trucks and off-road recovery.
        foreach(int side in new[]{-1,1})for(int i=0;i<22;i++){
            bool east=i<10;
            float centre=east?-213+i*47:-259+(i-10)*47;
            for(int k=0;k<9;k++){
                float along=centre+rng.Next(-15,16);
                float outwards=side*((east?266:229)+rng.Next(-7,21));
                float x=east?outwards:along,z=east?along:outwards;
                if(Mathf.Abs(x-126)<29||Mathf.Abs(x)>292||Mathf.Abs(z)>253)continue;
                bool clear=true;
                foreach(var t in trees){
                    float dx=t.x-x,dz=t.z-z;
                    if(dx*dx+dz*dz<18){clear=false;break;}
                }
                if(clear)trees.Add(new V(x,0,z));
                if(clear)Tree("Valley pine",new V(x,Grade(x,z),z),1.2f+.22f*(k%6),true,trunk,pine);
            }
        }
        foreach(int s in new[]{-1,1}){
            AddBoundary("County edge",new V(s*299,5,0),new V(2,12,520));
            AddBoundary("County edge",new V(0,5,s*259),new V(600,12,2));
            for(int i=-5;i<=5;i++){
                void Crag(V at,float yaw){
                    var peak=CountyBuilding("Crag",root,at,Quaternion.Euler(0,yaw,0),true);
                    if(peak)peak.transform.localScale=new V(56,21+5*Mathf.Sin(i*21+s),32);
                }
                Crag(new V(i*75,-5,s*318),i*7);
                Crag(new V(s*362,-5,i*65),90+i*5);
            }
        }
        foreach(float x in new[]{-214f,188.336f}){
            Box(root,"Timing stripe",new V(x,.033f,-180),new V(.46f,.01f,12),line);
            for(int s=-1;s<=1;s+=2)Box(root,"Timing post",new V(x,3.5f,-180+s*7),new V(.45f,7,.45f),rust,true);
            Box(root,"Gantry",new V(x,7,-180),new V(.6f,.84f,14.5f),rail);
            for(int i=-6;i<=6;i++)Box(root,"Check",new V(x-.323f,7,-180+i),new V(.05f,.8f,.84f),i%2==0?road:line);
        }
        // East bank moorings and timber stacks at the mill.
        var wood=Lit("#98683f");
        foreach(float z in new[]{38,52,66}){
            Box(root,"Jetty",new V(138,-.82f,z),new V(12,.31f,3),wood,true);
            for(int j=0;j<12;j++)Box(root,"Plank",new V(132.5f+j,-.644f,z),new V(.94f,.07f,3),trunk);
            for(int s=-1;s<=1;s+=2)Box(root,"Piling",new V(132,-1,z+s*1.38f),new V(.38f,3,.38f),wood,true);
            Box(root,"Skiff",new V(137,-1.86f,z+3),new V(6,.74f,2.3f),rail);
            Box(root,"Skiff lining",new V(137,-1.47f,z+3),new V(5.55f,.09f,1.93f),trunk);
            Box(root,"Skiff console",new V(138,-1.1f,z+3),new V(1.26f,.77f,1.68f),stone);
        }
        for(int stack=0;stack<5;stack++)for(int i=0;i<5;i++)
            Box(root,"Timber",new V(185+stack*9,.29f+i*.54f,-133),new V(7.7f,.5f,4.3f),i%2==0?trunk:wood,true);
        for(int s=-1;s<=1;s+=2)for(int i=0;i<45;i++){
            float z=-244+i*11;
            if(Mathf.Abs(z-2)<13||Mathf.Abs(Mathf.Abs(z)-180)<13)continue;
            float x=s<0?86:174;
            if(s>0&&z>24&&z<80)continue;
            if(i%4!=0)Tree("Riverside",new V(x,Grade(x,z),z),1.17f+.25f*(i%5),true,trunk,i%3==0?sage:pine);
            for(int j=0;j<3;j++)
                Sphere(root,"Reeds",new V(126+s*(16.5f+.37f*j),-1.38f,z+1.1f*j),new V(1.8f,2.35f,2.5f),j==1?pine:sage,false);
        }
    }
 }
}


