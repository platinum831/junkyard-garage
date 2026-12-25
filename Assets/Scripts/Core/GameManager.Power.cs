using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    class Supply {
        public Transform plug,indicator;
        public LineRenderer lead;
        public V source,rest,socket;
        public string name;
    }
    const string NeedAirPower="Plug in the compressor at the back left, then click its switch.";
    const string NeedMigPower="Plug in the MIG on the left bench before welding.";
    int carriedPlug=-1;
    bool Live(DriveBay b,int i)=>b!=null&&Y!=null&&(Y.shopPlugs&(1<<(i+(b.heavy?2:0))))!=0;
    bool MigLive=>Live(currentBay,0);
    bool CompressorLive=>Live(currentBay,1);
    void SupplyCord(DriveBay b,int i,V source,V rest,V socket,Transform lamp){
        if(b.supplies[i]!=null && b.supplies[i].plug && b.supplies[i].lead){
            PresentCord(b,i);
            return;
        }
        var s=b.supplies[i]=new Supply{source=source,rest=rest,socket=socket,indicator=lamp,name=i==0?"MIG":"Compressor"};
        s.plug=Node(b.root,s.name+" plug",rest);
        Piece(s.plug,V.zero,new V(.17f,.115f,.12f),i==1?0xec9122:0xcb4622);
        for(int k=-1;k<=1;k+=2)Piece(s.plug,new V(-.11f,.018f,.026f*k),new V(.06f,.03f,.009f),Brass);
        s.lead=Lead(b.root,s.name+" power cable",.028f,Rubber,new V[17]);
        PresentCord(b,i);
    }
    void PresentCord(DriveBay b,int i){
        var s=b.supplies[i];
        bool live=Live(b,i);
        s.indicator.gameObject.SetActive(live);
        s.plug.localPosition=live?s.socket:s.rest;
        Drape(s.lead,s.source,s.plug.localPosition+V.right*.08f);
    }
    void ReleaseCord(){
        if(carriedPlug<0)return;
        PresentCord(currentBay,carriedPlug);carriedPlug=-1;
    }
    void SwitchCord(int i,bool connected){
        int mask=1<<(i+(currentBay.heavy?2:0));
        if(connected)Y.shopPlugs|=mask;else Y.shopPlugs&=~mask;
        carriedPlug=-1;PresentCord(currentBay,i);
        if(i==1){
            airPower=false;charging=false;ShowAirSwitch();
            if(compressor)compressor.Stop();
            if(!connected)psi=0;
        }
        LightingNotice(currentBay.supplies[i].name+(connected?(i==1?" connected. Click the compressor switch.":" connected."):" unplugged."));
        SaveProgress(false);
    }
    void ShowAirSwitch(){
        currentBay.compressorRocker.localRotation=Quaternion.Euler(0,0,airPower?20:-20);
        currentBay.runLamp.gameObject.SetActive(airPower);
    }
    bool CompressorControl(Ray ray,bool click){
        if(carriedPlug>=0)return false;
        var box=new Bounds(currentBay.compressorRocker.position,new V(.19f,.23f,.23f));
        if(!box.IntersectRay(ray,out float distance)||distance>2.65f)return false;
        toolHint=!CompressorLive?NeedAirPower:airPower?"Click to stop compressor":"Click to start compressor";
        if(click){
            if(!CompressorLive){LightingNotice(NeedAirPower);return true;}
            airPower=!airPower;
            ShowAirSwitch();
            UpdateAir(0);
            LightingNotice(airPower?"Compressor on":"Compressor off");
        }
        return true;
    }
    bool CordControl(Ray ray,bool click){
        for(int i=0;i<2;i++){
            var s=currentBay.supplies[i];
            if(carriedPlug>=0){
                if(i!=carriedPlug)continue;
                toolHint="Click the wall outlet beside the "+s.name+"   /   R to return plug";
                var socket=new Bounds(currentBay.Center+s.socket,new V(.44f,.62f,.56f));
                if(socket.IntersectRay(ray,out float depth)&&depth<3f){
                    toolHint="Click to connect "+s.name;
                    if(click)SwitchCord(i,true);
                }else if(click)LightingNotice("Aim at the wall outlet beside the "+s.name+".");
                return true;
            }
            var hit=new Bounds(s.plug.position,new V(.33f,.31f,.33f));
            if(!hit.IntersectRay(ray,out float distance)||distance>2.65f)continue;
            bool live=Live(currentBay,i);
            toolHint=(live?"Click to unplug ":"Click to pick up plug   /   ")+s.name;
            if(click){
                if(live)SwitchCord(i,false);
                else {if(onLift!=null)ReturnGear();carriedPlug=i;LightingNotice("Click the outlet beside the "+s.name+".");}
            }
            return true;
        }
        return false;
    }
    string powerHint;
    bool RoadPower(DriveBay b){
        powerHint=null;
        if(carriedPlug>=0&&(b!=currentBay||driving||GameKeys.Down(KeyCode.R)))ReleaseCord();
        if(b==null||driving||!b.Inside(Player.transform.position)){
            if(carriedPlug>=0)ReleaseCord();
            if(compressor&&compressor.isPlaying)compressor.Stop();
            return false;
        }
        currentBay=b;
        UpdateAir(Time.deltaTime);
        var ray=camComponent.ViewportPointToRay(new V(.5f,.5f,0));
        var eye=Player.transform.position+V.up*1.59f;
        ray.origin=ray.GetPoint(Mathf.Max(0,V.Dot(eye-ray.origin,ray.direction)));
        bool click=Input.GetMouseButtonDown(0);
        bool handled=WalkPower(ray,click);
        if(carriedPlug>=0)CarryCord();
        return handled&&click;
    }
    bool WalkPower(Ray ray,bool click){
        if(!CompressorControl(ray,click)&&!CordControl(ray,click))return false;
        powerHint=toolHint;return true;
    }
    void CarryCord(){
        if(carriedPlug<0)return;
        var s=currentBay.supplies[carriedPlug];
        var origin=onLift!=null?studio.transform.position:Player.transform.position+V.up*1.59f;
        var rotation=onLift!=null?studio.transform.rotation:camComponent.transform.rotation;
        if(V.Distance(origin,currentBay.Center+s.source)>3.4f){ReleaseCord();LightingNotice("End of cable. Plug returned.");return;}
        s.plug.position=origin+rotation*new V(.23f,-.16f,.52f);
        Drape(s.lead,s.source,s.plug.localPosition+V.right*.08f);
    }
 }
}
