using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    VehicleController trackCar;
    WheelCollider[] trackWheels;
    V[] lastPrint;
    static bool SoftLand(V p){
        float x=p.x,z=p.z,a=Abs(x),b=Abs(z);
        if(a<38&&b<38||a<59&&b<37||x>107&&x<145)return false;
        if(a<247&&Abs(z-2)<7||a<236&&Abs(b-180)<7||Abs(a-240)<7&&b<164)return false;
        if(b<187&&(Abs(a-96)<7||Abs(x-162)<7||z>0&&Abs(x+28)<7||z<0&&a<7))return false;
        if(a>213&&a<249&&b>151&&b<189)return false;
        if(x< -110&&x> -225&&z< -9&&z> -107||Abs(x+152)<36&&Abs(z+142)<15)return false;
        if(Abs(x+144)<13&&Abs(z-39)<14||Abs(x+172)<19&&Abs(z-24)<15)return false;
        return true;
    }
    void Soak(float dt){
        Y.groundWet=MoveTowards(Y.groundWet,Y.rain?1:0,dt/(Y.rain?24f:90f));
        Shader.SetGlobalFloat("_CountyWet",Y.groundWet);
        if(earthMaterial){
            earthMaterial.color=Color.Lerp(new Color(.37f,.195f,.083f),new Color(.166f,.092f,.048f),Y.groundWet);
            earthMaterial.SetFloat("_Glossiness",.08f+.55f*Y.groundWet);
        }
    }
    void Stamp(V p,float pressure){
        int cx=RoundToInt((p.x+300)/Cell),cz=RoundToInt((p.z+260)/Cell);
        for(int z=cz-1;z<=cz+1;z++)for(int x=cx-1;x<=cx+1;x++){
            if(!Diggable(x,z))continue;
            V g=GroundVertex(x,z,0);
            float weight=1-((p.x-g.x)*(p.x-g.x)+(p.z-g.z)*(p.z-g.z))/.17f;
            if(weight<=0||!SoftLand(g))continue;
            float old=Depth(x,z);
            float limit=.045f+Y.groundWet*.135f;
            if(old>=limit)continue;
            int key=Index(x,z);
            if(!cuts.TryGetValue(key,out var cut)){
                cuts[key]=cut=new EarthCut{x=x,z=z};Y.cuts.Add(cut);
            }
            cut.depth=Min(limit,old+pressure*weight*(1+Y.groundWet*3));MarkCut(cut);
        }
    }
    void TireTracks(){
        if(!Car||!Car.Body)return;
        Car.MudResistance=0;
        if(!driving)return;
        if(trackCar!=Car||trackWheels==null){
            trackCar=Car;trackWheels=Car.GetComponentsInChildren<WheelCollider>();
            lastPrint=new V[trackWheels.Length];
        }
        for(int i=0;i<trackWheels.Length;i++){
            var wheel=trackWheels[i];
            if(!wheel){trackCar=null;return;}
            if(!wheel.GetGroundHit(out var hit)||!SoftLand(hit.point)||!(hit.collider==flats||hit.collider.name.StartsWith("Excavated ground"))){
                lastPrint[i]=V.zero;continue;
            }
            var p=hit.point;
            bool trailTires=Y.Active?.treadStyle==2||(Y.Active?.model==34&&Y.Active.treadStyle==0);
            float grip=trailTires?.58f:1f;
            Car.MudResistance=Max(Car.MudResistance,Y.groundWet*grip);
            float distance=V.Distance(lastPrint[i],p);
            if(distance<.26f||Car.SpeedKmh<.9f)continue;
            if(Y.groundWet>.15f&&Car.CurrentFleet){
                float travel=lastPrint[i]==V.zero||distance>4?.26f:distance;
                Car.CurrentFleet.Splash(travel*Y.groundWet/(trackWheels.Length*65f));
            }
            int steps=distance>4?1:CeilToInt(distance/.36f);
            for(int k=1;k<=steps;k++)Stamp(V.Lerp(lastPrint[i],p,k/(float)steps),.009f);
            lastPrint[i]=p;
        }
    }
 }
}
