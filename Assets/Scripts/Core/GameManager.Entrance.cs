using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    bool openBay {get=>currentBay.open;set=>currentBay.open=value;}
    float shutterTravel {get=>currentBay.travel;set=>currentBay.travel=value;}
    bool doorHover;
    Color studioBackdrop;
    const float travelMax=5.36f;
    void BuildEntrance(Transform root,int stripe){
        var shutter=currentBay.panels;var switchLights=currentBay.lights;
        Transform Box(float x,float y,float z,float w,float h,float d,int c,bool glow=false)=>
            Piece(root,new V(x,y,z),new V(w,h,d),c,glow).transform;
        const int metal=0x303b42,amber=0xf4a224;
        Box(0,5.18f,-10,6.2f,1.66f,.14f,0x899397);
        Box(0,4.48f,-9.77f,6.55f,.28f,.27f,metal);
        Box(0,4.58f,-10.19f,7,.11f,.55f,metal);
        Box(0,4.47f,-10.22f,4,.06f,.2f,0xfff3d3,true);
        Box(0,.004f,-9.96f,6.3f,.028f,.37f,metal);
        for(int i=0;i<14;i++){
            var slat=shutter[i]=Box(0,0,0,6.19f,.309f,.088f,i==0?metal:i==3?amber:0x586773);
            var skin=Fixture(slat,"ScoutProp82",V.zero,0,i);
            if(skin){skin.localPosition=V.zero;continue;}
            foreach(int s in new[]{-1,1}){
                Piece(slat,new V(0,.455f,.52f*s),new V(1,.089f,.13f),metal);
                for(int k=-1;k<=1;k++)
                    Piece(slat,new V(k*.33f,0,.55f*s),new V(.014f,.68f,.13f),0x8b989f);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Box(s*5.8f,3,-10,5.4f,6,.13f,0x899397);
            Box(s*5.8f,1,-9.92f,5.4f,2,.1f,stripe);
            Box(s*5.8f,2,-9.91f,5.4f,.1f,.1f,amber);
            Box(s*3.128f,2.22f,-9.78f,.14f,4.46f,.29f,metal);
            Box(s*3.13f,4.97f,-7.08f,.106f,.11f,4.4f,metal);
            for(int k=0;k<7;k++){
                float t=(k+.5f)*PI/14;
                Box(s*3.13f,4.4f+.57f*Sin(t),-9.78f+.57f*(1-Cos(t)),.1f,.15f,.1f,metal).localRotation=Quaternion.Euler(t*Rad2Deg,0,0);
            }
            for(int k=0;k<3;k++)Box(s*3.13f,5.45f,-5.12f-k*1.82f,.058f,1,.08f,metal);
            float z=-10+.18f*s;
            Box(3.56f,1.35f,z,.38f,.64f,.2f,metal);
            Box(3.56f,1.35f,z+.11f*s,.32f,.56f,.04f,amber);
            Box(3.56f,1.23f,z+.16f*s,.17f,.12f,.08f,0xc14430);
            switchLights[(s+1)/2]=Box(3.56f,1.45f,z+.16f*s,.17f,.12f,.08f,0x3ade8b,true);
        }
        var exteriorLight=new GameObject("Door daylight").transform;exteriorLight.SetParent(root,false);
        exteriorLight.localPosition=new V(0,3.65f,-10.45f);
        var daylight=currentBay.daylight=exteriorLight.gameObject.AddComponent<Light>();
        daylight.range=10;daylight.color=new Color(.86f,.94f,1);
    }
    void ToggleEntrance(){
        if(openBay&&Blocking(currentBay)){
            if(onLift!=null)ShopNotice("Clear the doorway first.");else UI.ShowToast("Doorway occupied.",2);
            return;
        }
        openBay=!openBay;
        if(hydraulic){shopAudio.pitch=openBay?.84f:.72f;shopAudio.PlayOneShot(hydraulic,.18f);}
        if(onLift!=null)ShopNotice(openBay?"Door opening":"Door closing");else UI.ShowToast(openBay?"Door opening":"Door closing",2);
    }
    void UpdateEntrance(float dt,V eye){
        if(!openBay&&shutterTravel>0&&Abs(eye.z+9.91f)<.78f&&Abs(eye.x)<3.3f){
            openBay=true;ShopNotice("Doorway occupied. Reopening.");
        }
        float previous=shutterTravel;
        shutterTravel=MoveTowards(shutterTravel,openBay?travelMax:0,2.18f*dt);
        if(previous==shutterTravel&&dt>0)return;
        PoseEntrance(currentBay);
    }
    void PoseEntrance(DriveBay b){
        var shutter=b.panels;
        b.gate.enabled=b.travel<4.34f;
        b.gate.size=new V(6.17f,Max(.01f,4.34f-b.travel),.13f);
        b.gate.center=V.up*(b.travel*.5f);
        for(int i=0;i<14;i++){
            float path=b.travel+(i+.5f)*.31f;
            float a=Clamp((path-4.4f)/.57f,0,PI*.5f);
            shutter[i].localPosition=new V(0,Min(4.4f,path)+Sin(a)*.57f,-9.78f+(1-Cos(a))*.57f+Max(0,path-4.4f-.57f*PI*.5f));
            shutter[i].localRotation=Quaternion.Euler(a*Rad2Deg,0,0);
        }
        b.daylight.intensity=b.travel*.48f;
        foreach(var bulb in b.lights)bulb.gameObject.SetActive(b.travel>2.7f);
    }
    V DoorMovement(V last,V p){
        p.x=Clamp(p.x,-6.8f,6.8f);p.z=Clamp(p.z,-21.05f,8.6f);
        bool inside=last.z>=-9.91f;
        if(shutterTravel<2.7f||Abs(p.x)>2.85f){
            if(Abs(last.z+9.91f)<.5f&&shutterTravel>=2.7f)p.x=Clamp(p.x,-2.85f,2.85f);
            else p.z=inside?Max(-9.39f,p.z):Min(-10.43f,p.z);
        }
        return p;
    }
    bool DoorControl(Ray ray,bool click){
        var box=new Bounds(room.transform.position+new V(3.56f,1.35f,-10),new V(.52f,.79f,.72f));
        if(!box.IntersectRay(ray,out var d)||d>2.8f)return false;
        doorHover=true;toolHint=openBay?"Click to close garage door":"Click to open garage door";
        if(click)ToggleEntrance();return true;
    }
 }
}
