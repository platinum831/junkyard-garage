using UnityEngine;
using System.IO;
using System.IO.Compression;

namespace JunkyardGarage {
 public sealed partial class GameManager {
    // Blender exports triangles in garage coordinates with millimetre precision.
    // Static scenery shares meshes between both shops. Controls remain separate.
    void WorkshopMesh(Transform root,string asset,bool heavy){
        string key=asset+(heavy?" diesel":" service");
        if(!fixtures.TryGetValue(key,out var mesh)){
            var file=Resources.Load<TextAsset>(asset);
            using var packed=new MemoryStream(System.Convert.FromBase64String(file.text));
            using var zip=new GZipStream(packed,CompressionMode.Decompress);
            using var data=new MemoryStream();
            zip.CopyTo(data);data.Position=0;
            using var input=new BinaryReader(data);
            int count=(int)(data.Length/21)*3;
            var points=new Vector3[count];var colors=new Color32[count];var indices=new int[count];
            for(int j=0;j<count;){
                int rgb=(input.ReadByte()<<16)|(input.ReadByte()<<8)|input.ReadByte();
                if(heavy&&rgb==0x305261)rgb=0xa64819;
                Color32 color=YardFleet.Tint(rgb);color.a=111;
                for(int v=0;v<3;v++,j++){
                    points[j]=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())*.001f;
                    colors[j]=color;indices[j]=j;
                }
            }
            mesh=new Mesh{name=key,vertices=points,triangles=indices,colors32=colors};
            mesh.RecalculateNormals();fixtures.Add(key,mesh);
        }
        YardFleet.Attach(Node(root,asset,Vector3.zero).gameObject,mesh);
    }
 }
}