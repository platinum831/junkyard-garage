using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    void CeilingFixture(DriveBay b,float x,float z){
        Piece(b.root,new V(x,5.81f,z),new V(3.32f,.14f,.4f),0x34404b);
        for(int i=-1;i<=1;i+=2)
            b.bulbs.Add(Piece(b.root,new V(x,5.71f,z+i*.092f),new V(3.17f,.07f,.12f),0xf7f2dd,true).GetComponent<Renderer>());
    }
    void InstallSwitch(DriveBay b){
        Piece(b.root,new V(4.4f,1.35f,-9.75f),new V(.41f,.54f,.29f),0x253039);
        b.rocker=Piece(b.root,new V(4.4f,1.35f,-9.58f),new V(.22f,.34f,.1f),0xeee7d4).transform;
        Plaque(b.root,new V(4.4f,1.79f,-9.69f),180,.68f,.21f,"LIGHTS");
        RefreshLights(b);
    }
    void RefreshLights(DriveBay b){
        bool lit=(Y.ceilingOff&(b.heavy?2:1))==0;
        var color=YardFleet.Tint(0xf7f2dd);
        foreach(var lamp in b.ceiling){lamp.color=color;lamp.enabled=lit;}
        var material=lit?Mat.Unlit(color):Mat.Lit(YardFleet.Tint(0x667078));
        foreach(var bulb in b.bulbs)bulb.sharedMaterial=material;
        b.rocker.localRotation=Quaternion.Euler(lit?-21:21,0,0);
    }
    void LightingNotice(string message){
        if(onLift!=null)ShopNotice(message);else UI.ShowToast(message,3);
    }
    bool LightControl(Ray ray,bool click){
        var b=currentBay;
        if(b.Local(ray.origin).z<=-9.6f||ray.direction.z>=0)return false;
        float distance=(-9.53f-b.Local(ray.origin).z)/ray.direction.z;
        if(distance<0||distance>2.8f)return false;
        var p=b.Local(ray.GetPoint(distance));
        if(Mathf.Abs(p.x-4.4f)>.22f||Mathf.Abs(p.y-1.35f)>.28f)return false;
        int mask=b.heavy?2:1;
        toolHint=(Y.ceilingOff&mask)==0?"Click to turn ceiling lights off":"Click to turn ceiling lights on";
        if(click){
            Y.ceilingOff^=mask;
            RefreshLights(b);
            LightingNotice((Y.ceilingOff&mask)==0?"Ceiling lights on":"Ceiling lights off");
            if(!practicing)SaveProgress(false);
        }
        return true;
    }
 }
}
