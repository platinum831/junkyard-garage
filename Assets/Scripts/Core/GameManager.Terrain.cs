using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace JunkyardGarage {
 [System.Serializable] public sealed class EarthCut {
    public int x,z;
    // Positive below grade, negative for displaced soil above grade.
    public float depth;
 }
 public sealed partial class GameManager {
    // Half-metre samples shared by adjacent 12 x 20 metre patches.
    const int DX=24,DZ=40,MapX=1200,MapZ=1040;
    const float RockDepth=3f;
    readonly Dictionary<int,EarthCut> cuts=new Dictionary<int,EarthCut>();
    readonly Dictionary<int,MeshCollider> patches=new Dictionary<int,MeshCollider>();
    readonly HashSet<int> changed=new HashSet<int>();
    MeshCollider flats;
    Material turf;
    Texture2D cutMask;
    float nextTerrain;
    YardEconomy terrainOwner;
    static int Index(int x,int z)=>z*(MapX+1)+x;
    static bool Diggable(int x,int z)=>z>0&&z<MapZ&&x>0&&x<MapX&&(x<816||x>888);
    static readonly V[] Lakes={new V(-60,0,208),new V(48,0,-208)};
    static float LakeBed(float x,float z){
        if(Abs(z)<182)return 0;
        var p=Lakes[z>0?0:1];
        float edge=Max(Abs(x-p.x),Abs(z-p.z));
        return .94f*SmoothStep(0,1,Clamp01((17-edge)/7));
    }
    static V GroundVertex(int x,int z,float depth)=>new V(x*Cell-300,WorldBuilder.Grade(x*Cell-300,z*Cell-260)-LakeBed(x*Cell-300,z*Cell-260)-depth,z*Cell-260);
    float Depth(int x,int z)=>cuts.TryGetValue(Index(x,z),out var c)?c.depth:0;
    void MarkCut(EarthCut cut){
        int x=cut.x,z=cut.z;
        for(int a=(x-1)/DX;a<=x/DX;a++)
            for(int b=(z-1)/DZ;b<=z/DZ;b++)changed.Add(b*50+a);
        cutMask.SetPixel(x,z,cut.depth!=0?Color.white:Color.black);
        int localX=x-RoundToInt((Pit.x+300)/Cell)+NX/2;
        int localZ=z-RoundToInt((Pit.z+260)/Cell)+NZ/2;
        if(earthOwner==Y&&soilVertices!=null&&localX>=0&&localX<NX&&localZ>=0&&localZ<NZ){
            int i=localZ*NX+localX;
            soilVertices[i].y=Y.soil[i]-cut.depth;
            dirtySoil=true;
        }
    }
    MeshCollider Surface(string title){
        var obj=new GameObject(title);obj.transform.SetParent(transform,false);
        var mesh=new Mesh{name=title};mesh.MarkDynamic();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials=new[]{turf,earthMaterial};
        return obj.AddComponent<MeshCollider>();
    }
    static void BuildSurface(MeshCollider target,List<V> verts,List<int> grass,List<int> earth){
        var mesh=target.GetComponent<MeshFilter>().sharedMesh;
        mesh.Clear();mesh.SetVertices(verts);mesh.subMeshCount=2;
        mesh.SetTriangles(grass,0);mesh.SetTriangles(earth,1);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        target.sharedMesh=null;target.sharedMesh=mesh;
    }
    static void Quad(List<int> faces,int i,int row){
        faces.Add(i);faces.Add(i+row);faces.Add(i+1);
        faces.Add(i+1);faces.Add(i+row);faces.Add(i+row+1);
    }
    void RebuildFlats(){
        var verts=new List<V>();var faces=new List<int>();
        for(int b=0;b<MapZ/DZ;b++)for(int a=0;a<MapX/DX;a++){
            if(a>=34&&a<37||patches.ContainsKey(b*50+a))continue;
            int x=a*DX,z=b*DZ;
            if(a<4||a>=46||b<=3||b>=22){
                for(int j=0;j<=DZ;j+=10)for(int i=0;i<=DX;i+=8){
                    verts.Add(GroundVertex(x+i,z+j,0));
                    if(i>0&&j>0)Quad(faces,verts.Count-6,4);
                }
                continue;
            }
            Quad(faces,verts.Count,2);
            verts.Add(GroundVertex(x,z,0));verts.Add(GroundVertex(x+DX,z,0));
            verts.Add(GroundVertex(x,z+DZ,0));verts.Add(GroundVertex(x+DX,z+DZ,0));
        }
        BuildSurface(flats,verts,faces,new List<int>());
    }
    void FlushGround(){
        if(changed.Count==0)return;
        bool rebuild=false;
        foreach(int key in changed){
            int left=key%50*DX,bottom=key/50*DZ;
            var verts=new List<V>();var grass=new List<int>();var dirt=new List<int>();
            for(int z=0;z<=DZ;z++)for(int x=0;x<=DX;x++){
                int u=x+left,v=z+bottom;
                verts.Add(GroundVertex(u,v,Depth(u,v)));
                if(x==0||z==0)continue;
                bool cut=Depth(u,v)!=0||Depth(u-1,v)!=0||Depth(u,v-1)!=0||Depth(u-1,v-1)!=0;
                Quad(cut?dirt:grass,verts.Count-DX-3,DX+1);
            }
            if(dirt.Count==0){
                if(patches.TryGetValue(key,out var empty)){
                    empty.gameObject.SetActive(false);Destroy(empty.sharedMesh);Destroy(empty.gameObject);
                    patches.Remove(key);rebuild=true;
                }
                continue;
            }
            if(!patches.TryGetValue(key,out var patch)){
                patches[key]=patch=Surface("Excavated ground "+key);rebuild=true;
            }
            BuildSurface(patch,verts,grass,dirt);
        }
        if(rebuild)RebuildFlats();
        changed.Clear();cutMask.Apply(false,false);nextTerrain=Time.time+.08f;
    }
    void RestoreGround(){
        if(terrainOwner==Y)return;
        terrainOwner=Y;
        if(!flats){
            var west=transform.Find("Town/West bank");
            turf=west.GetComponent<Renderer>().sharedMaterial;
            west.gameObject.SetActive(false);transform.Find("Town/East bank").gameObject.SetActive(false);
            flats=Surface("County ground");
            cutMask=new Texture2D(MapX+1,MapZ+1,TextureFormat.R8,false,true);
            cutMask.wrapMode=TextureWrapMode.Clamp;
            Shader.SetGlobalTexture("_CountyCuts",cutMask);
            Shader.SetGlobalFloat("_TerrainReady",1);
        }
        foreach(var patch in patches.Values){
            patch.gameObject.SetActive(false);Destroy(patch.sharedMesh);Destroy(patch.gameObject);
        }
        patches.Clear();cuts.Clear();changed.Clear();
        cutMask.SetPixelData(new byte[(MapX+1)*(MapZ+1)],0);cutMask.Apply(false,false);
        if(Y.cuts==null)Y.cuts=new List<EarthCut>();
        foreach(var cut in Y.cuts)if(Diggable(cut.x,cut.z)&&cut.depth!=0){
            cuts[Index(cut.x,cut.z)]=cut;MarkCut(cut);
        }
        RebuildFlats();FlushGround();
        if(dirtySoil&&earthOwner==Y){BakeSoil();dirtySoil=false;}
    }
    void ClearGround(){
        if(flats)Destroy(flats.sharedMesh);
        foreach(var patch in patches.Values)if(patch)Destroy(patch.sharedMesh);
        Shader.SetGlobalFloat("_TerrainReady",0);
        if(cutMask)Destroy(cutMask);
    }
    void SetDepth(int x,int z,float value){
        int key=Index(x,z);
        if(!cuts.TryGetValue(key,out var sample)){
            if(Abs(value)<.000001f)return;
            cuts[key]=sample=new EarthCut{x=x,z=z};
            Y.cuts.Add(sample);
        }
        sample.depth=Clamp(value,-.095f,RockDepth);
        if(Abs(sample.depth)<.000001f){
            sample.depth=0;cuts.Remove(key);Y.cuts.Remove(sample);
        }
        MarkCut(sample);
    }
    // Pairwise transfers conserve bucket volume. Reverse sweep direction to avoid a
    // favoured bank, and never transfer soil across the channel or into a tire berm.
    void SettleBanks(int cx,int cz,int radius){
        float repose=Cell*Lerp(1.12f,.67f,Clamp01(Y.groundWet));
        for(int pass=0;pass<4;pass++){
            int step=pass%2==0?1:-1;
            for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++){
                int x=cx+i*step,z=cz+j*step;
                if(!Diggable(x,z))continue;
                for(int axis=0;axis<2;axis++){
                    int u=x+(axis==0?step:0),v=z+(axis==1?step:0);
                    if(!Diggable(u,v))continue;
                    float a=Depth(x,z),b=Depth(u,v);
                    if(a<0||b<0||Abs(a-b)<=repose)continue;
                    float flow=Mathf.Sign(a-b)*(Abs(a-b)-repose)*.44f;
                    SetDepth(x,z,a-flow);
                    SetDepth(u,v,b+flow);
                }
            }
        }
    }
    float ShapeLand(V lip,float request,float radius,bool digging){
        if(request<=0||radius<=0)return 0;
        int cx=RoundToInt((lip.x+300)/Cell),cz=RoundToInt((lip.z+260)/Cell);
        if(!Diggable(cx,cz))return 0;
        int reach=CeilToInt(radius/Cell);
        float total=0,volume=0;
        // A cutting lip only removes material within its reach. Filling instead
        // favours the deepest nearby samples before building above grade.
        for(int pass=0;pass<2;pass++)
        for(int z=cz-reach;z<=cz+reach;z++)for(int x=cx-reach;x<=cx+reach;x++){
            if(!Diggable(x,z))continue;
            float depth=Depth(x,z);
            V diff=GroundVertex(x,z,depth)-lip;
            float shape=1-(diff.x*diff.x+diff.z*diff.z)/(radius*radius);
            float limit=digging?Min(RockDepth-depth,diff.y+.12f):depth;
            if(shape<=0||limit<=0)continue;
            float w=shape*limit;
            if(pass==0){total+=w;continue;}
            float amount=Min(limit*Area,request*w/total);
            SetDepth(x,z,depth+(digging?amount:-amount)/Area);
            volume+=amount;
        }
        if(volume>0)SettleBanks(cx,cz,reach+2);
        return volume;
    }
 }
}
