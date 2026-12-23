using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class FleetBake {
    [MenuItem("Junkyard/Bake local vehicle meshes")]
    public static void Bake(){
        foreach(int id in new[]{1,2}){
            var path="Assets/Resources/LocalFleet/LowPolyVehicle"+id+"/Prefabs/vehicle"+id+(id==1?"-red":"-blue")+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)continue;
            var car=Object.Instantiate(prefab);
            var maps=new Dictionary<Texture,Texture2D>();
            using(var file=new BinaryWriter(File.Create("Assets/Resources/LocalFleet/Shell"+id+".bytes"))){
                foreach(var r in car.GetComponentsInChildren<MeshRenderer>()){
                    if(r.name.StartsWith("Wheel"))continue;
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    var points=mesh.vertices;var uv=mesh.uv;
                    for(int s=0;s<mesh.subMeshCount;s++){
                        var mat=r.sharedMaterials[s];
                        var tex=mat.mainTexture;
                        if(tex&&!maps.ContainsKey(tex)){
                            var prev=RenderTexture.active;
                            var rt=RenderTexture.GetTemporary(tex.width,tex.height);
                            Graphics.Blit(tex,rt);RenderTexture.active=rt;
                            var copy=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false);
                            copy.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);copy.Apply();
                            RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);maps[tex]=copy;
                        }
                        var tris=mesh.GetTriangles(s);
                        file.Write(r.name);file.Write(mat.name);file.Write(tris.Length/3);
                        var stats=new Dictionary<int,int>();
                        for(int i=0;i<tris.Length;i+=3){
                            var coord=tex&&uv.Length>0?uv[tris[i]]:Vector2.zero;
                            Color32 col=tex?maps[tex].GetPixel((int)(coord.x*tex.width),(int)(coord.y*tex.height)):mat.color;
                            int rgb=col.r*65536+col.g*256+col.b;
                            stats[rgb]=stats.TryGetValue(rgb,out int n)?n+1:1;
                            file.Write(rgb);
                            for(int j=0;j<3;j++){
                                var v=r.transform.TransformPoint(points[tris[i+j]]);
                                file.Write(v.x);file.Write(v.y);file.Write(v.z);
                            }
                        }
                        Debug.Log("PALETTE "+id+" "+r.name+" "+mat.name+" "+string.Join(",",stats.OrderByDescending(p=>p.Value).Take(5).Select(p=>p.Key.ToString("X6")+":"+p.Value)));
                    }
                }
            }
            Object.DestroyImmediate(car);
            foreach(var t in maps.Values)Object.DestroyImmediate(t);
        }
        AssetDatabase.Refresh();
    }
}