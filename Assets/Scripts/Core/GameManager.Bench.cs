using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    Material workshopAtlas;
    static readonly System.Collections.Generic.Dictionary<string,Mesh> fixtures=new System.Collections.Generic.Dictionary<string,Mesh>();
    internal static Transform Fixture(Transform root,string key,V position,float yaw=180,int strip=-1){
        string resource=key;
        if(strip>=0)key+="-"+strip;
        if(!fixtures.TryGetValue(key,out var mesh)){
            int source=key=="garage-workbench"?72:key=="parts-shelf"?73:key=="shop-lining"?71:0;
            if(key=="air-compressor")source=79;
            if(key=="oil-drum")source=127;
            if(resource.StartsWith("ScoutProp"))int.TryParse(resource.Substring(9),out source);
            var asset=source==0?null:Resources.Load<TextAsset>("ScoutProp"+source);
            if(!asset)asset=Resources.Load<TextAsset>("LocalFleet/"+key);
            if(!asset)return null;
            using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(asset.bytes))){
                int count=asset.bytes.Length/27;
                V Read()=>new V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var points=new V[count];var normals=new V[count];var colors=new Color32[count];var faces=new int[count];
                for(int i=0;i<count;i++){
                    points[i]=Read();normals[i]=Read();faces[i]=i;
                    colors[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),111);
                }
                if(strip>=0){
                    int n=0;
                    for(int j=0;j<count;j+=3){
                        float y=(points[j].y+points[j+1].y+points[j+2].y)/3+7;
                        if(Mathf.Clamp(Mathf.FloorToInt(y),0,13)!=strip)continue;
                        for(int k=j;k<j+3;k++){
                            var p=points[k];p.y=Mathf.Clamp(p.y+6.5f-strip,-.5f,.5f);
                            points[n]=p;normals[n]=normals[k];colors[n]=colors[k];n++;
                        }
                    }
                    if(n==0)return null;
                    System.Array.Resize(ref points,n);System.Array.Resize(ref faces,n);
                    System.Array.Resize(ref normals,n);System.Array.Resize(ref colors,n);
                }
                mesh=new Mesh{name=key,indexFormat=count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,vertices=points,normals=normals,colors32=colors,triangles=faces};
                mesh.RecalculateBounds();fixtures.Add(key,mesh);
            }
        }
        var item=new GameObject(key);var t=item.transform;t.SetParent(root,false);
        t.localRotation=Quaternion.Euler(0,yaw,0);
        var mid=mesh.bounds.center;mid.y=mesh.bounds.min.y;
        t.localPosition=key=="shop-lining"?position:position-t.localRotation*mid;
        YardFleet.Attach(item,mesh);
        return t;
    }
    void FurnishBay(Transform root){
        Fixture(root,"shop-lining",new V(0,3,0),0);
        Fixture(root,"ScoutProp81",new V(-7.48f,1.16f,2.89f));
        Fixture(root,"ScoutProp128",new V(-7.52f,1.17f,-1.22f),90);
        Fixture(root,"ScoutProp87",new V(7.5f,1.17f,-.72f),90);
        Fixture(root,"ScoutProp88",new V(-1.54f,1.52f,9.54f));
        Fixture(root,"ScoutProp96",new V(-7.51f,1.16f,-2.91f),90);
        Fixture(root,"ScoutProp84",new V(5.2f,0,6.94f));
        Fixture(root,"ScoutProp80",new V(-6.94f,0,5.23f));
        Fixture(root,"parts-shelf",new V(-6.8f,0,9.2f));
        Fixture(root,"air-compressor",new V(-4.98f,0,9.15f));
        Fixture(root,"tyre-stack-rack",new V(4.65f,0,9.13f));
        Fixture(root,"tyre-changer",new V(6.15f,0,9));
        Fixture(root,"oil-drum",new V(-7.72f,0,8.43f),90);
        Fixture(root,"tool-board",new V(-1.53f,1.37f,9.68f));
        Fixture(root,"garage-bits-extinguisher",new V(3.83f,.7f,9.52f));
        foreach(int side in new[]{-1,1})Fixture(root,"garage-workbench",new V(side*1.53f,0,9.08f));
    }
    void EquipBench(Transform root){
        var drill=Fixture(root,"ScoutProp89",new V(7.53f,1.17f,-1.27f),90);
        if(drill)RegisterGear(drill,"Screwdriver");
        var atlas=Resources.Load<Texture2D>("WorkshopTools/BaseColorColormap");
        if(!atlas)return;
        atlas.filterMode=FilterMode.Point;
        workshopAtlas=new Material(Resources.Load<Shader>("Shaders/WorkshopAtlas")){mainTexture=atlas};
        Bounds Place(string id,V center,float span,bool flat=false,bool vertical=false,float angle=0){
            int tool=id=="Pliers"?92:id=="Hammer"?93:id=="Screwdriver"?94:0;
            if(tool!=0){
                var replacement=Fixture(root,"ScoutProp"+tool,V.zero,0);
                if(replacement){
                    replacement.localRotation=Quaternion.Euler(flat?90:0,angle,tool==94&&vertical?90:0);
                    if(tool==94&&vertical)replacement.localRotation=Quaternion.Euler(-90,0,0);
                    var rNew=replacement.GetComponent<Renderer>();
                    var box=rNew.bounds;
                    replacement.localScale*=span/Mathf.Max(box.size.x,box.size.y,box.size.z);
                    box=rNew.bounds;
                    replacement.position+=root.TransformPoint(center)-box.center+V.up*box.extents.y;
                    RegisterGear(replacement,id);return rNew.bounds;
                }
            }
            var model=Resources.Load<GameObject>("WorkshopTools/"+id);
            if(!model)return default;
            var item=Instantiate(model,root,false);item.name=id;
            var tr=item.transform;tr.localPosition=V.zero;
            var renderers=item.GetComponentsInChildren<Renderer>();
            Bounds Size(){
                var b=renderers[0].bounds;
                foreach(var r in renderers)b.Encapsulate(r.bounds);
                return b;
            }
            foreach(var r in renderers){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)mats[i]=workshopAtlas;
                r.sharedMaterials=mats;
            }
            var d=Size().size;
            if(flat||vertical){
                V longest=d.x>=d.y&&d.x>=d.z?V.right:d.y>=d.z?V.up:V.forward;
                V normal=d.x<=d.y&&d.x<=d.z?V.right:d.y<=d.z?V.up:V.forward;
                if(longest!=normal){
                    var basis=Quaternion.LookRotation(normal,longest);
                    tr.rotation=Quaternion.LookRotation(vertical?V.left:V.up,vertical?V.up:V.forward)*Quaternion.Inverse(basis)*tr.rotation;
                }
            }else if(d.x>d.z)tr.Rotate(V.up,90,Space.World);
            tr.Rotate(V.up,angle,Space.World);
            var size=Size().size;
            tr.localScale*=span/Mathf.Max(size.x,size.y,size.z);
            var bounds=Size();
            tr.position+=root.TransformPoint(center)-bounds.center+V.up*bounds.extents.y;
            RegisterGear(tr,id);return Size();
        }
        for(int side=-1;side<=1;side+=2){
            float x=side*1.53f;
            var table=currentBay.root.Find("garage-workbench");
            float workHeight=table?table.GetComponent<Renderer>().bounds.max.y-root.position.y:
                Place("WoodenWorkbench",new V(x,0,9.08f),2.96f,false,false,90).max.y-root.position.y;
            float rackY=Place("DesktopToolStand",new V(x,workHeight,9.29f),.84f,false,false,90).max.y-root.position.y;
            for(int slot=-2;slot<=2;slot++)
                Place(slot==0?"Pliers":slot==-2?"WireCutters":"Screwdriver",new V(x+slot*.14f,rackY-.1f,9.29f),.33f,false,true,90);
            Place("Hammer",new V(x-.88f,workHeight,8.92f),.52f,true,false,64);
            Place("Wrench",new V(x+.79f,workHeight,8.92f),.49f,true,false,-58);
            Place("Pliers",new V(x,workHeight,8.83f),.32f,true,false,79);
            Place("FireExtinguisher",new V(side*3.4f,0,9.16f),.84f);
            Piece(root,new V(x,2.49f,9.45f),new V(2.93f,.11f,.62f),0x202b32);
            Piece(root,new V(x,2.42f,9.26f),new V(2.66f,.042f,.12f),0xffefce,true);
            var task=new GameObject("Bench light").AddComponent<Light>();
            task.transform.SetParent(root,false);task.transform.localPosition=new V(x,2.25f,8.96f);
            task.color=new Color(1,.86f,.68f);task.intensity=1.4f;task.range=3.3f;
        }
        var bench=Place("WoodenWorkbench",new V(7.66f,0,5.85f),2.8f);
        float top=bench.max.y-root.position.y;
        var standTop=Place("DesktopToolStand",new V(7.85f,top,6.52f),.72f,false,false,180).max.y-root.position.y;
        for(int k=0;k<5;k++)Place(k==1?"WireCutters":k==3?"Pliers":"Screwdriver",new V(7.85f,standTop-.12f,6.29f+k*.115f),.32f,false,true);
        var lamp=new GameObject("Task light").AddComponent<Light>();
        lamp.transform.SetParent(root,false);lamp.transform.localPosition=new V(6.95f,top+1.7f,5.85f);
        lamp.range=4.1f;lamp.intensity=2.2f;lamp.color=new Color(1,.92f,.81f);
        Piece(root,new V(8.14f,top+1.5f,5.85f),new V(.43f,.07f,2.84f),0x1f292e);
        Piece(root,new V(8.04f,top+1.45f,5.85f),new V(.17f,.035f,2.62f),0xfff7da,true);
        string[] hooks={"WrenchsOO","Pliers","WrenchsUU","PipeWrench","WrenchsUO","Hammer","Screwdriver"};
        foreach(int side in new[]{-1,1})
            for(int panel=-2;panel<=2;panel++)
                for(int k=0;k<7;k++){
                    float length=.39f+.042f*((k+panel+3)%4);
                    Place(hooks[(k+panel+7)%7],new V(side*8.134f,1.94f-length,panel*1.55f-.54f+.18f*k),length,false,true,side==1?0:180);
                }
        Place("Hammer",new V(7.39f,top,5.24f),.54f,true,false,17);
        Place("Pliers",new V(7.4f,top,5.82f),.32f,true,false,-28);
        Place("PipeWrench",new V(7.4f,top,6.54f),.61f,true,false,8);
        Place("FireExtinguisher",new V(7.55f,0,4.12f),.82f);
        string[] row={"Saw","WrenchsUU","WrenchsUO","WrenchsOO","Wrench","WireCutters","Screwdriver","Scissors","PipeWrench","Hammer"};
        Piece(root,new V(8.31f,top+.76f,5.85f),new V(.085f,1.29f,2.84f),0x263944);
        for(int i=0;i<row.Length;i++){
            float length=i==0?.68f:i<5?.59f-.052f*i:i<8?.34f:.52f;
            Place(row[i],new V(8.212f,top+1.18f-length,4.68f+.26f*i),length,false,true);
        }
        Place("Shovel",new V(8.05f,0,7.72f),1.52f,false,true);
        Place("Axe",new V(8.06f,0,8.22f),.95f,false,true);
        Place("FireExtinguisher",new V(-7.55f,0,-4.28f),.82f);
        Place("Wrench",new V(-7.49f,1.162f,.63f),.45f,true,false,20);
        Place("WireCutters",new V(-7.47f,1.162f,0),.32f,true,false,-13);
    }
 }
}
