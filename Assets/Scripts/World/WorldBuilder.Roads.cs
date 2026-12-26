using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public static partial class WorldBuilder {
    static Material streetFinish;
    static void Street(Transform parent,string id,float x,float z,float yaw,float width,float length){
        var obj=CountyBuilding(id,parent,new V(x,0,z),Quaternion.Euler(0,yaw,0),true);
        if(!obj)return;
        float unit=id=="Sweep"?32:12;
        obj.transform.localScale=new V(width/unit,1,length/(id=="Blacktop"?8:unit));
        if(!streetFinish){
            streetFinish=new Material(Lit("#ffffff"));
            streetFinish.SetFloat("_Surface",4);
            streetFinish.SetFloat("_GroundOverlay",1);
        }
        var r=obj.GetComponent<Renderer>();
        r.sharedMaterial=streetFinish;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static void PaveDistrict(){
        const string straight="Blacktop",cross="Junction",tee="Turnoff",bend="Sweep";
        var network=new GameObject("County asphalt").transform;
        network.SetParent(root,false);
        void Tile(string asset,float x,float z,float yaw,float width=12,float length=12){
            Street(network,asset,x,z,yaw,width,length);
        }
        void Run(bool east,float fixedAxis,float from,float to){
            int count=Mathf.Max(1,Mathf.RoundToInt((to-from)/8));
            float step=(to-from)/count;
            for(int i=0;i<count;i++){
                float t=from+(i+.5f)*step;
                Tile(straight,east?t:fixedAxis,east?fixedAxis:t,east?90:0,12,step);
            }
        }
        void Across(float z,float from,float to,params float[] cuts){
            foreach(float x in cuts){Run(true,z,from,x-6);from=x+6;}
            Run(true,z,from,to);
        }
        // Town loop and the garage driveway. The tee's side arm points along local +X.
        Across(-28,-22,22,0);
        Tile(cross,0,-28,0);
        Run(true,28,-22,22);
        foreach(int side in new[]{-1,1}){
            float x=side*28;
            Tile(tee,x,-28,-90);
            Tile(tee,x,28,side<0?0:90);
            Tile(tee,x,2,side<0?180:0);
            Run(false,x,-22,-4);
            Run(false,x,8,22);
            Run(false,side*240,-154,-4);
            Run(false,side*240,8,154);
            Tile(tee,side*240,2,side<0?0:180);
            foreach(int end in new[]{-1,1})
                Tile(bend,side*230,end*170,side>0?(end<0?0:-90):(end<0?90:180),32,32);
        }
        Run(false,-28,34,174);
        Run(false,0,-174,-34);
        Across(2,-234,-34,-96);
        Across(2,34,234,96,162);
        Across(180,-214,214,-96,-28,96,162);
        Across(-180,-214,214,-96,0,96,162);
        foreach(float x in new[]{-96,96,162}){
            Run(false,x,-174,-4);
            Run(false,x,8,174);
            Tile(cross,x,2,0);
            Tile(tee,x,180,90);
            Tile(tee,x,-180,-90);
        }
        Tile(tee,-28,180,90);
        Tile(tee,0,-180,-90);
    }
 }
}
