using System.Collections.Generic;
using System.Linq;
using JunkyardGarage;
using UnityEditor;
using UnityEngine;

// Run from the Junkyard menu after baking local shells. Does not load or modify career saves.
public static class FleetCheck {
    [MenuItem("Junkyard/Verify fleet teardown and customization")]
    public static void Verify(){
        int count=YardCatalog.Get.cars.Length;
        for(int i=0;i<count;i++)Check(i);
        Debug.Log("FLEET OK "+count);
    }
    static void Check(int id){
        var data=new ProjectCar{model=id,paint=0x97332b};
        bool machine=Resources.Load<TextAsset>("ScoutRig"+id)!=null;
        bool redesigned=Resources.Load<TextAsset>("ScoutShell"+id)!=null||!new[]{11,13,15,16,19,21}.Contains(id);
        var spec=VehicleCatalog.Get(YardFleet.Class(data));
        var root=new GameObject("Test fleet"){hideFlags=HideFlags.HideAndDontSave};
        var parts=new Dictionary<int,Mesh>();
        void Require(bool ok,string label){
            if(!ok)throw new System.Exception(data.Name+" failed "+label);
        }
        Mesh Body(YardFleet obj)=>obj.GetComponent<MeshFilter>().sharedMesh;
        try{
            var assembled=YardFleet.Create(data,root.transform,spec);
            if(redesigned){
                Require((id<=1||id==5||id==34)?!assembled.ImportedBody:assembled.ImportedBody,"body source");
            }
            var service=YardFleet.Create(data,root.transform,null,parts);
            int triangles=Body(assembled).triangles.Length;
            Require(parts.ContainsKey(17),"engine");
            if(id<=1||id==5||id==34)foreach(int slot in new[]{24,25,26,27})Require(parts.ContainsKey(slot),"seat or glass "+slot);
            if(machine){
                Require(assembled.ImportedBody&&assembled.hydraulics&&assembled.hydraulics.Tool,"hydraulic model");
                foreach(int k in new[]{16,22,23,26,27})Require(parts.ContainsKey(k),"machine panel "+k);
                var rig=assembled.hydraulics;
                var p=rig.Tool.position;var q=rig.Tool.rotation;
                rig.Move(1,1,.25f,1);
                Require(Vector3.Distance(p,rig.Tool.position)>.001f||Quaternion.Angle(q,rig.Tool.rotation)>.01f,"hydraulic movement");
                Debug.Log("RIG PASS "+id);
            }
            if(redesigned){
                foreach(var slot in data.Type.m?new[]{24}:new[]{16,22,23,26})Require(parts.ContainsKey(slot),"removable "+slot);
            }
            Require(Body(service).triangles.Length+parts.Values.Sum(m=>m.triangles.Length)==triangles,"service parts");
            data.removed=(1<<assembled.wheels.Length)-1;
            foreach(int part in parts.Keys)data.removed|=1<<part;
            var stripped=YardFleet.Create(data,root.transform,spec);
            Require(Body(stripped).triangles.Length==Body(service).triangles.Length,"bare frame");
            stripped.View(true);stripped.View(false);
            Require(stripped.wheels.All(w=>!w.gameObject.activeSelf),"removed wheels after camera switch");
            data.removed=0;data.paint=0x204978;data.rims=0xe84216;
            var rebuilt=YardFleet.Create(data,root.transform,spec);
            rebuilt.View(true);rebuilt.View(false);
            Require(rebuilt.wheels.All(w=>w.gameObject.activeSelf),"refitted wheels");
            Require(Body(rebuilt).triangles.Length==triangles,"reassembled body");
            Require(Body(rebuilt).colors32.Any(c=>c.r==32&&c.g==73&&c.b==120),"paint");
            Require(rebuilt.wheels.All(w=>w.GetComponent<MeshFilter>().sharedMesh.colors32.Any(c=>c.r==232&&c.g==66&&c.b==22)),"rims");
            if(redesigned){
                foreach(int slot in data.Type.m?new[]{17,24}:new[]{16,17,22,23}){
                    data.removed=1<<slot;
                    var strippedPart=YardFleet.Create(data,root.transform,spec);
                    Require(Body(strippedPart).triangles.Length+parts[slot].triangles.Length==triangles,"independent removal "+slot);
                }
                data.removed=0;
                if(data.Type.m)data.bike[0]=2;
                else{data.kit[17]=2;data.kit[19]=2;data.graphics=1;data.graphicColor=0x0ce8a2;}
                var custom=YardFleet.Create(data,root.transform,spec);
                var colors=Body(custom).colors32;
                if(!data.Type.m){
                    Require(colors.Any(c=>c.r==0x86&&c.g==0x24&&c.b==0x2c),"upholstery");
                    Require(colors.Any(c=>c.r==12&&c.g==232&&c.b==162),"decals");
                    Require(colors.Any(c=>c.a==228),"windows");
                }else Require(!colors.SequenceEqual(Body(rebuilt).colors32),"bike exhaust");
                Debug.Log("EXTRA PASS "+id);
            }
            if(id==34){
                Require(parts[16].bounds.min.y>parts[19].bounds.max.y,"trail hood clearance");
                Require(Body(service).colors32.Any(c=>c.a==228),"fixed rear quarter windows");
                Require(parts[23].bounds.min.z>-.81f,"front door separate from cargo area");
                Debug.Log("TRAIL PASS hood and doors");
            }
            if(id==5){
                data.kit[2]=3;
                var changed=YardFleet.Create(data,root.transform,spec);
                Require(changed.wheels[0].GetComponent<MeshFilter>().sharedMesh.vertexCount!=rebuilt.wheels[0].GetComponent<MeshFilter>().sharedMesh.vertexCount,"steel wheel swap");
                Require(parts[16].bounds.min.y>parts[19].bounds.max.y,"pickup air cleaner clearance");
                Debug.Log("PICKUP PASS wheel swap and hood clearance");
            }
            if(id==23){
                Require(parts[16].bounds.min.z>1.26f,"hood clear of windshield");
                Require(parts[16].bounds.min.y>parts[19].bounds.max.y,"air cleaner clearance");
                data.removed=1<<16;
                int bare=Body(YardFleet.Create(data,root.transform,spec)).triangles.Length;
                data.kit[1]=data.kit[8]=1;
                Require(Body(YardFleet.Create(data,root.transform,spec)).triangles.Length==bare,"scoop and louvers leave with GT hood");
                Debug.Log("GT FIT PASS");
            }
            if(id<=1){
                data.kit[8]=0;
                data.removed=1<<16;
                int bare=Body(YardFleet.Create(data,root.transform,spec)).triangles.Length;
                data.kit[8]=1;
                Require(Body(YardFleet.Create(data,root.transform,spec)).triangles.Length==bare,"vents removed with hood");
                data.removed=0;
                var fitted=new Dictionary<int,Mesh>();
                YardFleet.Create(data,root.transform,null,fitted);
                Require(fitted[16].triangles.Length>parts[16].triangles.Length,"hood accessories installed");
                foreach(int slot in new[]{22,23}){
                    foreach(var v in fitted[slot].vertices)
                        Require(v.y>.76f||Mathf.Abs(v.z)<spec.wheelBase*.5f-spec.wheelRadius,"door card wheel clearance");
                }
                foreach(var m in fitted.Values)Object.DestroyImmediate(m);
                Debug.Log("FIT PASS "+id);
            }
            Debug.Log("FLEET PASS "+id+" "+data.Name+" parts="+(parts.Count+assembled.wheels.Length));
        }finally{
            var meshes=root.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Concat(parts.Values).Distinct().ToArray();
            Object.DestroyImmediate(root);
            foreach(var m in meshes)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m);
        }
    }
}
