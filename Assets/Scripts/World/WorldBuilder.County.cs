using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace JunkyardGarage {
 public static partial class WorldBuilder {
    static readonly Dictionary<string,Mesh> countyMeshes=new Dictionary<string,Mesh>();
    // build_county.py writes the original collision dimensions followed by colored triangles.
    internal static GameObject CountyBuilding(string id,Transform parent,Vector3 position,Quaternion facing){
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
        var col=obj.AddComponent<BoxCollider>();
        col.size=size;col.center=Vector3.up*size.y*.5f;
        return obj;
    }
 }
}
