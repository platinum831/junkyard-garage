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
        var spec=VehicleCatalog.Get(YardFleet.Class(data));
        var root=new GameObject("Test fleet"){hideFlags=HideFlags.HideAndDontSave};
        var parts=new Dictionary<int,Mesh>();
        void Require(bool ok,string label){
            if(!ok)throw new System.Exception(data.Name+" failed "+label);
        }
        Mesh Body(YardFleet obj)=>obj.GetComponent<MeshFilter>().sharedMesh;
        try{
            var assembled=YardFleet.Create(data,root.transform,spec);
            var service=YardFleet.Create(data,root.transform,null,parts);
            int triangles=Body(assembled).triangles.Length;
            Require(parts.ContainsKey(17),"engine");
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
            Debug.Log("FLEET PASS "+id+" "+data.Name+" parts="+(parts.Count+assembled.wheels.Length));
        }finally{
            var meshes=root.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Concat(parts.Values).Distinct().ToArray();
            Object.DestroyImmediate(root);
            foreach(var m in meshes)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m);
        }
    }
}