using System.IO;
using System.IO.Compression;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    public bool buildAttachments, jcb;
    public Mesh[] jcbTires;
    bool Jcb(){
        var data=Resources.Load<TextAsset>("ScoutRig21");
        importedBody=data!=null;
        if(!data)data=Resources.Load<TextAsset>("JcbLoader");
        if(!data)return false;
        jcb=true;
        machineScale=1;
        jcbTires=new Mesh[4];
        string[] joints={"arms","tool","boom","stick","bucket"};
        using(var rd=new BinaryReader(new GZipStream(new MemoryStream(data.bytes),CompressionMode.Decompress))){
            V ReadPoint()=>P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
            int groups=rd.ReadInt32();
            for(int k=0;k<groups;k++){
                int id=rd.ReadInt32(),n=rd.ReadInt32(),size=rd.ReadInt32();
                bool separate=id>=100||(id>=0&&id<4);
                var pts=new V[n];var ns=new V[n];var cols=new Color32[n];
                for(int i=0;i<n;i++){
                    pts[i]=ReadPoint();ns[i]=ReadPoint();
                    var col=new Color32(rd.ReadByte(),rd.ReadByte(),rd.ReadByte(),rd.ReadByte());
                    switch(col.a){
                        case 1:col=ColorOf(body);break;
                        case 2:col=ColorOf(roof);break;
                        case 3:col=ColorOf(rim);break;
                        case 228:col=ColorOf(Glass);break;
                    }
                    cols[i]=col;
                }
                var faces=new int[size];
                for(int i=0;i<size;i++)faces[i]=rd.ReadInt32();
                if(separate){
                    if(!buildAttachments)continue;
                    var partMesh=new Mesh{name=id<4?"JCB wheel":joints[id-100],vertices=pts,normals=ns,colors32=cols,triangles=faces};
                    if(id<4)jcbTires[id]=partMesh;
                    else links.Add(partMesh.name,partMesh);
                }else{
                    int first=vertices.Count,start=indices.Count;
                    vertices.AddRange(pts);normals.AddRange(ns);colors.AddRange(cols);
                    foreach(int index in faces)indices.Add(first+index);
                    if(id>=0)Part(id,start);
                }
            }
        }
        return true;
    }
 }
}
