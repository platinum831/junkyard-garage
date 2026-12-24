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
        Electrical(root);
        AirNetwork(root);
        Fixture(root,"shop-lining",new V(0,3,0),0);
        Fixture(root,"ScoutProp81",new V(-7.48f,1.16f,2.89f));
        Fixture(root,"ScoutProp128",new V(-7.52f,1.17f,-1.22f),90);
        Fixture(root,"ScoutProp96",new V(-7.51f,1.16f,-2.91f),90);
        Fixture(root,"ScoutProp84",new V(5.2f,0,6.94f));
        Fixture(root,"ScoutProp80",new V(-6.94f,0,5.23f));
        Fixture(root,"air-compressor",new V(-7.42f,0,6.78f),90);
        Fixture(root,"tyre-changer",new V(7.32f,0,-6));
        // A continuous bench under the seven tabletop tasks, clear of the floor tasks.
        Piece(root,new V(-1.89f,.91f,9.27f),new V(8.82f,.12f,.94f),0x644735);
        for(int i=0;i<4;i++)
            Piece(root,new V(-6.18f+i*2.86f,.425f,9.27f),new V(.11f,.85f,.84f),0x28363b);
    }
    void EquipBench(Transform root){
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
        var bench=Place("WoodenWorkbench",new V(7.66f,0,5.85f),2.8f);
        float top=bench.max.y-root.position.y;
        var lamp=new GameObject("Task light").AddComponent<Light>();
        lamp.transform.SetParent(root,false);lamp.transform.localPosition=new V(6.95f,top+1.7f,5.85f);
        lamp.range=4.1f;lamp.intensity=2.2f;lamp.color=new Color(1,.92f,.81f);
        Piece(root,new V(8.14f,top+1.5f,5.85f),new V(.43f,.07f,2.84f),0x1f292e);
        Piece(root,new V(8.04f,top+1.45f,5.85f),new V(.17f,.035f,2.62f),0xfff7da,true);
        Place("Pliers",new V(7.4f,top,5.82f),.32f,true,false,-28);
        Place("FireExtinguisher",new V(7.55f,0,4.12f),.82f);
        string[] row={"Saw","WrenchsUU","WrenchsUO","WrenchsOO","Wrench","WireCutters","Screwdriver","Scissors","PipeWrench","Hammer"};
        Piece(root,new V(8.31f,top+.76f,5.85f),new V(.085f,1.29f,2.84f),0x263944);
        for(int i=0;i<row.Length;i++){
            float length=i==0?.68f:i<5?.59f-.052f*i:i<8?.34f:.52f;
            Place(row[i],new V(8.212f,top+1.18f-length,4.68f+.26f*i),length,false,true);
        }
        Place("Shovel",new V(8.05f,0,7.72f),1.52f,false,true);
        Place("Axe",new V(8.06f,0,8.22f),.95f,false,true);
    }
 }
}
