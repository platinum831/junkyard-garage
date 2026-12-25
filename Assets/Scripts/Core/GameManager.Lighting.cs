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
        Plaque(b.root,new V(4.4f,2.55f,-9.69f),180,.88f,.21f,"BRIGHTNESS");
        Rod(b.root,DimCenter-V.forward*.32f,DimCenter-V.forward*.04f,.69f,Steel);
        Rod(b.root,DimCenter-V.forward*.04f,DimCenter,.65f,Rubber);
        for(int n=1;n<=10;n++){
            var tick=Piece(b.root,DimCenter+DimAngle(n)*V.up*.263f,new V(.035f,.078f,.024f),n==10?0xffb037:0xfff0c0,true);
            tick.transform.localRotation=DimAngle(n);
        }
        Rod(b.root,DimCenter,DimCenter+V.forward*.045f,.39f,Steel);
        b.dimmer=Node(b.root,"Brightness pointer",DimCenter);
        Piece(b.dimmer,new V(0,.147f,.054f),new V(.025f,.08f,.018f),0xffb037,true);
        b.percentage=Node(b.root,"Brightness readout",DimCenter+V.forward*.065f,180).gameObject.AddComponent<TextMesh>();
        b.percentage.anchor=TextAnchor.MiddleCenter;
        // Fit once at the widest reading. WallText depth-tests against the garage.
        b.percentage.fontSize=64;
        b.percentage.text="100%";
        WallText.Fit(b.percentage,.22f,.085f);
        b.offer=new GameObject("RGB upgrade").transform;
        b.offer.SetParent(b.root,false);
        Plaque(b.offer,new V(5.48f,1.35f,-9.62f),180,1.16f,.45f,"RGB  $"+RgbPrice);
        b.palette=new GameObject("RGB dial").transform;
        b.palette.SetParent(b.root,false);
        Plaque(b.palette,new V(5.48f,1.85f,-9.69f),180,1.16f,.21f,"RGB DIAL");
        Rod(b.palette,DialCenter-V.forward*.31f,DialCenter-V.forward*.045f,.74f,Steel);
        Rod(b.palette,DialCenter-V.forward*.045f,DialCenter,.7f,Rubber);
        for(int i=0;i<ColorsRGB.Length;i++){
            var tick=Piece(b.palette,DialCenter+DialDirection(i)*.269f,new V(.14f,.123f,.032f),ColorsRGB[i],true);
            tick.transform.localRotation=DialRotation(i);
        }
        Rod(b.palette,DialCenter,DialCenter+V.forward*.06f,.37f,Steel);
        b.marker=Node(b.palette,"Dial pointer",DialCenter);
        Piece(b.marker,new V(0,.1f,.066f),new V(.028f,.15f,.018f),0xffffff,true);
        RefreshLights(b);
    }
    static readonly V DimCenter=new V(4.4f,2.05f,-9.53f);
    static Quaternion DimAngle(int step)=>Quaternion.Euler(0,0,-135+30*(step-1));
    static int Brightness(int saved)=>saved<=0?10:Mathf.Min(10,saved);
    bool DimControl(DriveBay b,V point,bool click){
        var offset=point-DimCenter;
        if(offset.magnitude>.35f)return false;
        int current=Brightness(b.heavy?Y.worksBrightness:Y.bayBrightness);
        float angle=Mathf.Atan2(-offset.x,offset.y)*Mathf.Rad2Deg;
        int step=offset.magnitude<.18f?current%10+1:Mathf.Clamp(1+Mathf.RoundToInt((angle+135)/30),1,10);
        toolHint="Click to set brightness to "+step*10+"%";
        if(click&&!practicing&&step!=current){
            if(b.heavy)Y.worksBrightness=step;else Y.bayBrightness=step;
            RefreshLights(b);
            SaveProgress(false);
        }
        return true;
    }
    void RefreshLights(DriveBay b){
        bool lit=(Y.ceilingOff&(b.heavy?2:1))==0;
        b.offer.gameObject.SetActive(!Y.rgbOwned);
        b.palette.gameObject.SetActive(Y.rgbOwned);
        int index=Y.rgbOwned?Mathf.Clamp(b.heavy?Y.worksColor:Y.bayColor,0,ColorsRGB.Length-1):0;
        b.marker.localRotation=DialRotation(index);
        var color=YardFleet.Tint(ColorsRGB[index]);
        int step=Brightness(b.heavy?Y.worksBrightness:Y.bayBrightness);
        b.dimmer.localRotation=DimAngle(step);
        b.percentage.text=step*10+"%";
        float brightness=step*.1f;
        foreach(var lamp in b.ceiling){lamp.intensity=1.06f*brightness;lamp.color=color;lamp.enabled=lit;}
        var material=lit?Mat.Unlit(new Color(color.r*brightness,color.g*brightness,color.b*brightness)):Mat.Lit(YardFleet.Tint(0x667078));
        foreach(var bulb in b.bulbs)bulb.sharedMaterial=material;
        b.rocker.localRotation=Quaternion.Euler(lit?-21:21,0,0);
    }
    void LightingNotice(string message){
        if(onLift!=null)ShopNotice(message);else UI.ShowToast(message,3);
    }
    const int RgbPrice=250;
    static readonly int[] ColorsRGB={0xf7f2dd,0xffffff,0xff3737,0xff922d,0xffdf42,0x41fa76,0x27f3ef,0x447aff,0xab58ff,0xff509c};
    static readonly V DialCenter=new V(5.48f,1.35f,-9.53f);
    static Quaternion DialRotation(int i)=>Quaternion.Euler(0,0,360f*i/ColorsRGB.Length);
    static V DialDirection(int i)=>DialRotation(i)*V.up;
    DriveBay confirmRgb;
    float confirmUntil;
    bool PaletteControl(DriveBay b,V p,bool click){
        if(!Y.rgbOwned&&(Mathf.Abs(p.x-5.48f)>.58f||Mathf.Abs(p.y-1.35f)>.23f))return false;
        if(!Y.rgbOwned){
            toolHint="Click to upgrade both garages to RGB for $"+RgbPrice;
            if(!click||practicing)return true;
            if(confirmRgb!=b||Time.unscaledTime>=confirmUntil){
                confirmRgb=b;confirmUntil=Time.unscaledTime+3;
                LightingNotice("Click again to buy RGB for both garages ($"+RgbPrice+")");
                return true;
            }
            confirmRgb=null;
            if(!Y.Pay(Data,RgbPrice)){LightingNotice("Not enough cash for RGB.");return true;}
            Y.rgbOwned=true;
            RefreshLights(townBay);
            if(worksBay!=null)RefreshLights(worksBay);
            LightingNotice("RGB installed in both garages. Click a color.");
            SaveProgress(false);
            return true;
        }
        V offset=p-DialCenter;
        float radius=offset.magnitude;
        if(radius>.37f)return false;
        int count=ColorsRGB.Length;
        int current=b.heavy?Y.worksColor:Y.bayColor;
        bool center=radius<.18f;
        int choice=center?(current+1)%count:
            (Mathf.RoundToInt(Mathf.Atan2(-offset.x,offset.y)*count/(2*Mathf.PI))+count)%count;
        toolHint=center?"Click knob for next color":"Click to turn dial to this color";
        if(click&&!practicing){
            if(b.heavy)Y.worksColor=choice;else Y.bayColor=choice;
            Y.ceilingOff&=~(b.heavy?2:1);
            RefreshLights(b);
            SaveProgress(false);
        }
        return true;
    }
    bool LightControl(Ray ray,bool click){
        var b=currentBay;
        if(b.Local(ray.origin).z<=-9.6f||ray.direction.z>=0)return false;
        float distance=(-9.53f-b.Local(ray.origin).z)/ray.direction.z;
        if(distance<0||distance>2.8f)return false;
        var p=b.Local(ray.GetPoint(distance));
        if(DimControl(b,p,click)||PaletteControl(b,p,click))return true;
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
