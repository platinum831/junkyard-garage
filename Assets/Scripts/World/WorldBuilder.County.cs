using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace JunkyardGarage {
 public static partial class WorldBuilder {
    internal static readonly Dictionary<string,Transform> rooms=new Dictionary<string,Transform>();
    internal static Transform diner,motel,library;
    static readonly Dictionary<string,Mesh> countyMeshes=new Dictionary<string,Mesh>();
    static GameObject Furnish(GameObject obj,Mesh mesh){
        obj.AddComponent<MeshCollider>().sharedMesh=mesh;
        float width=mesh.bounds.size.x;
        float depth=mesh.bounds.size.z;
        int nx=Mathf.Max(1,Mathf.RoundToInt(width/7));
        int nz=Mathf.Max(1,Mathf.RoundToInt(depth/8));
        for(int row=0;row<nz;row++)for(int col=0;col<nx;col++){
            float x=width*((col+.5f)/nx-.5f);
            float z=depth*((row+.5f)/nz-.5f);
            var lamp=new GameObject("Interior light").AddComponent<Light>();
            lamp.transform.SetParent(obj.transform,false);
            lamp.transform.localPosition=new Vector3(x,2.93f,z);
            lamp.type=LightType.Point;
            lamp.range=7.5f;
            lamp.color=new Color(1,.83f,.63f);
            lamp.intensity=1.3f;
            lamp.renderMode=LightRenderMode.ForceVertex;
        }
        return obj;
    }
    // build_county.py writes the original collision dimensions followed by colored triangles.
    internal static GameObject CountyBuilding(string id,Transform parent,Vector3 position,Quaternion facing,bool scenery=false){
        var asset=Resources.Load<TextAsset>("County"+id);
        if(!asset)return null;
        using var raw=new MemoryStream(System.Convert.FromBase64String(asset.text));
        using var zip=new GZipStream(raw,CompressionMode.Decompress);
        using var reader=new BinaryReader(zip);
        Vector3 size=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        if(!countyMeshes.TryGetValue(id,out var mesh)||!mesh){
            using var stream=new MemoryStream();
            zip.CopyTo(stream);stream.Position=0;
            using var input=new BinaryReader(stream);
            int count=(int)(stream.Length/21)*3;
            var points=new Vector3[count];var colors=new Color32[count];
            var solid=new List<int>();var windows=new List<int>();
            for(int j=0;j<count;){
                int rgb=(input.ReadByte()<<16)|(input.ReadByte()<<8)|input.ReadByte();
                var indices=rgb==0x395568?windows:solid;
                Color32 color=YardFleet.Tint(rgb);color.a=111;
                for(int k=0;k<3;k++,j++){
                    points[j]=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())*.001f;
                    colors[j]=color;indices.Add(j);
                }
            }
            mesh=new Mesh{name="County "+id,vertices=points,colors32=colors,subMeshCount=windows.Count>0?2:1};
            mesh.SetTriangles(solid,0);
            if(windows.Count>0)mesh.SetTriangles(windows,1);
            mesh.RecalculateNormals();countyMeshes[id]=mesh;
        }
        var obj=new GameObject(id);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;obj.transform.localRotation=facing;
        YardFleet.Attach(obj,mesh);
        if(mesh.subMeshCount==2){
            var renderer=obj.GetComponent<Renderer>();
            renderer.sharedMaterials=new[]{renderer.sharedMaterial,windowMat};
        }
        if(scenery)return obj;
        switch(id){
            case "Hardware":
            case "Apartments":
            case "HillsideHomes":
            case "AutoParts":
            case "SouthsideHomes":
            case "Marina":
            case "Sawmill":
            case "Freight":
            case "Speedway":
            case "Riverside":
            case "WestDepot":
            case "VillageMill":
            case "VillageStore":
            case "House1":
            case "House2":
            case "House3":
            case "House4":
            case "House5":
            case "Lookout":
            case "Grandstand":
            case "Warehouse":
                rooms[id]=obj.transform;
                return Furnish(obj,mesh);
        }
        if(id=="Library"){
            library=obj.transform;
            return Furnish(obj,mesh);
        }
        if(id=="Motel"){
            motel=obj.transform;
            return Furnish(obj,mesh);
        }
        if(id=="Diner"){
            diner=obj.transform;
            return Furnish(obj,mesh);
        }
        var col=obj.AddComponent<BoxCollider>();
        col.size=size;col.center=Vector3.up*size.y*.5f;
        return obj;
    }
 }
}
