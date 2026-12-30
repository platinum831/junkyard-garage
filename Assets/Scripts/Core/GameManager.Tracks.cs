using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    VehicleController trackCar;
    WheelCollider[] trackWheels;
    V[] lastPrint;
    float[] spinTravel;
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
        Y.ApplyVisibility();
        Y.Accumulate(dt);
        Shader.SetGlobalFloat("_CountySnow",Y.snow);
        Shader.SetGlobalFloat("_CountySeason",Y.Season);
        Shader.SetGlobalFloat("_CountyWet",Y.groundWet);
        if(earthMaterial){
            earthMaterial.SetFloat("_Surface",5);
            earthMaterial.color=Color.Lerp(new Color(.37f,.195f,.083f),new Color(.166f,.092f,.048f),Y.groundWet);
            earthMaterial.SetFloat("_Glossiness",.08f+.55f*Y.groundWet);
        }
    }
    // Track shoulders share the ground mesh and colliders with excavator cuts.
    // Soil that cannot spread onto a protected surface stays compacted.
    void Shoulder(int x,int z,float amount){
        if(!Diggable(x,z)||!SoftLand(GroundVertex(x,z,0)))return;
        float depth=Depth(x,z);
        if(depth>0||depth<=-.095f)return;
        int key=Index(x,z);
        if(!cuts.TryGetValue(key,out var cut)){
            cuts[key]=cut=new EarthCut{x=x,z=z};Y.cuts.Add(cut);
        }
        cut.depth=Max(-.095f,depth-amount);
        MarkCut(cut);
    }
    void Bank(V point,float amount){
        // Spread displaced material between samples, including diagonal tracks.
        float gx=(point.x+300)/Cell,gz=(point.z+260)/Cell;
        int x=FloorToInt(gx),z=FloorToInt(gz);
        float u=gx-x,v=gz-z;
        for(int i=0;i<2;i++)for(int j=0;j<2;j++){
            float delta=amount*(i==0?1-u:u)*(j==0?1-v:v);
            if(delta>.00001f)Shoulder(x+i,z+j,delta);
        }
    }
    void Stamp(V p,float pressure,V side){
        if(pressure<=0||!SoftLand(p))return;
        side.y=0;
        side=side.sqrMagnitude<.001f?V.right:side.normalized;
        int cx=RoundToInt((p.x+300)/Cell),cz=RoundToInt((p.z+260)/Cell);
        float wet=Clamp01(Y.groundWet);
        float width=.38f+.085f*wet;
        float limit=.045f+.18f*wet;
        float raised=0;
        for(int z=cz-1;z<=cz+1;z++)for(int x=cx-1;x<=cx+1;x++){
            if(!Diggable(x,z))continue;
            V g=GroundVertex(x,z,0),d=g-p;
            float across=V.Dot(d,side)/width;
            float along=(d.z*side.x-d.x*side.z)/.57f;
            float weight=1-across*across-along*along;
            if(weight<=0||!SoftLand(g))continue;
            float old=Depth(x,z);
            if(old>=limit)continue;
            // Compacted soil resists repeated passes instead of sinking linearly.
            float drag=1-.79f*Clamp01(old/limit);
            float next=Min(limit,old+pressure*weight*drag*(1+wet*3));
            SetDepth(x,z,next);
            raised+=(next-old)*(.17f+.27f*wet);
        }
        if(raised>0){
            V margin=side*(width+.18f);
            Bank(p+margin,raised);
            Bank(p-margin,raised);
        }
    }
    void TireTracks(float dt){
        if(!Car||!Car.Body)return;
        Car.SnowCover=Y.snow;
        Car.MudResistance=0;
        Car.SurfaceWetness=driving?Clamp01(Y.groundWet):0;
        if(!driving)return;
        if(trackCar!=Car||trackWheels==null){
            trackCar=Car;trackWheels=Car.GetComponentsInChildren<WheelCollider>();
            lastPrint=new V[trackWheels.Length];spinTravel=new float[trackWheels.Length];
        }
        for(int i=0;i<trackWheels.Length;i++){
            var wheel=trackWheels[i];
            if(!wheel){trackCar=null;return;}
            if(!wheel.GetGroundHit(out var hit)||!SoftLand(hit.point)||!(hit.collider==flats||hit.collider.name.StartsWith("Excavated ground"))){
                lastPrint[i]=V.zero;spinTravel[i]=0;continue;
            }
            var p=hit.point;
            bool trailTires=Y.Active?.treadStyle==2||(Y.Active?.model==34&&Y.Active.treadStyle==0);
            float grip=trailTires?.58f:1f;
            float sunk=Clamp01(Depth(RoundToInt((p.x+300)/Cell),RoundToInt((p.z+260)/Cell))/.225f);
            Car.MudResistance=Max(Car.MudResistance,Clamp01(Y.groundWet*grip*(.8f+.4f*sunk)));
            float distance=V.Distance(lastPrint[i],p);
            float speed=Car.Body.GetPointVelocity(p).magnitude;
            float slip=Max(0,Abs(wheel.rpm)*wheel.radius*PI/30f-speed-.35f);
            spinTravel[i]+=Min(slip,12f)*dt;
            bool churn=spinTravel[i]>=.35f;
            if(!churn&&(distance<.26f||speed<.25f))continue;
            float spin=Min(1f,spinTravel[i]);spinTravel[i]=0;
            float load=Clamp(hit.force/3000f,.55f,2.25f);
            float pressure=.009f*Sqrt(load)*(1+spin*1.8f);
            V side=V.ProjectOnPlane(hit.sidewaysDir,V.up).normalized;
            if(Y.groundWet>.15f&&Car.CurrentFleet){
                float travel=lastPrint[i]==V.zero||distance>4?.26f:distance;
                Car.CurrentFleet.Splash((travel+spin)*Y.groundWet/(trackWheels.Length*65f));
            }
            int steps=distance>4||lastPrint[i]==V.zero?1:Max(1,CeilToInt(distance/.36f));
            for(int k=1;k<=steps;k++)Stamp(V.Lerp(lastPrint[i],p,k/(float)steps),pressure,side);
            lastPrint[i]=p;
        }
    }
 }
}
