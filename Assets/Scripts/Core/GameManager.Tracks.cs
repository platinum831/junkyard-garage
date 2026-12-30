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
        if(LakeBed(p.x,p.z)>0)return false;
        float x=p.x,z=p.z,a=Abs(x),b=Abs(z);
        if(a<38&&b<38||a<59&&b<37||x>107&&x<145)return false;
        if(a<247&&Abs(z-2)<7||a<236&&Abs(b-180)<7||Abs(a-240)<7&&b<164)return false;
        if(b<187&&(Abs(a-96)<7||Abs(x-162)<7||z>0&&Abs(x+28)<7||z<0&&a<7))return false;
        if(a>213&&a<249&&b>151&&b<189)return false;
        if(x< -110&&x> -225&&z< -9&&z> -107||Abs(x+152)<36&&Abs(z+142)<15)return false;
        if(Abs(x+144)<13&&Abs(z-39)<14||Abs(x+172)<19&&Abs(z-24)<15)return false;
        return true;
    }
    readonly Transform[] floes=new Transform[98];
    void BuildLakes(Transform root){
        for(int lake=0;lake<2;lake++){
            var center=Lakes[lake];
            Piece(root,center-V.up*.18f,new V(30,.12f,30),0x275469);
            if(Y.Season!=3)continue;
            Y.CrackIce(0,0);
            for(int k=0;k<49;k++){
                int id=lake*49+k;
                if(Y.iceStress[id]>=1)continue;
                var tile=Piece(root,center+new V((k%7-3)*4,-.05f,(k/7-3)*4),new V(3.985f,.12f,3.985f),k%3==0?0x98c3ce:0xbad9e0);
                tile.AddComponent<BoxCollider>();
                floes[id]=tile.transform;
            }
        }
    }
    static readonly V[] CrawlGates={
        new V(-220,0,51),new V(-227,0,72),new V(-218,0,92),new V(-225,0,112),
        new V(-218,0,136),new V(-225,0,154)};
    int crawlNext;
    float crawlStart;
    void BuildCrawl(Transform root){
        crawlNext=0;
        for(int i=0;i<CrawlGates.Length;i++){
            V center=CrawlGates[i];
            foreach(int side in new[]{-1,1}){
                V pos=center+V.right*side*3;
                Piece(root,pos+V.up*.82f,new V(.13f,1.64f,.13f),0x614938);
                Piece(root,pos+V.up*1.5f,new V(.35f,.4f,.18f),i==0?0x51ca78:i==5?0xe95c2e:0xffb538,true);
            }
            if(i==0)continue;
            var prev=CrawlGates[i-1];
            for(int j=1;j<12;j++){
                float u=j/12f;
                V mid=V.Lerp(prev,center,u);
                var path=Piece(root,mid+V.up*.009f,new V(4.3f,.012f,2.35f),0x846b4c);
                path.transform.rotation=Quaternion.LookRotation(center-prev);
                float width=.65f+.23f*(j%4),high=.17f+.044f*((i+j)%5);
                var stone=AirShape(root,PrimitiveType.Sphere,mid+V.right*(Sin(i*3+j*7)*1.74f),
                    new V(width*1.6f,high*2,width),j%2==0?0x6b6b64:0x888680);
                stone.localRotation=Quaternion.Euler(0,j*51,0);
                stone.gameObject.AddComponent<MeshCollider>().sharedMesh=stone.GetComponent<MeshFilter>().sharedMesh;
            }
        }
    }
    void CrawlTick(){
        if(!driving||Y.Active==null||entrant!=null){crawlNext=0;return;}
        var p=Car.transform.position;
        if(crawlNext>0&&GameBalance.FlatDistance(p,CrawlGates[crawlNext])>42){crawlNext=0;UI.ShowToast("Trail left. Restart at green posts.",2);}
        if(GameBalance.FlatDistance(p,CrawlGates[crawlNext])>3)return;
        if(crawlNext==0)crawlStart=Time.time;
        if(++crawlNext<CrawlGates.Length){UI.ShowToast("Rock trail   /   Gate "+crawlNext+" of 6",2);return;}
        float duration=Time.time-crawlStart;
        bool paid=Y.FinishTrail(Data,duration);
        crawlNext=0;SaveProgress(false);
        UI.ShowToast("Trail   "+duration.ToString("F1")+" s   /   Best "+Y.trailBest.ToString("F1")+(paid?"   +$180":""),4);
    }
    void LakeDrive(float dt){
        var p=Car.transform.position;
        if(LakeBed(p.x,p.z)<=0)return;
        int lake=p.z>0?0:1;
        V d=p-Lakes[lake];
        int x=FloorToInt((d.x+14)/4),z=FloorToInt((d.z+14)/4);
        if(x<0||x>6||z<0||z>6)return;
        int id=lake*49+z*7+x;
        if(Y.Season==3&&floes[id]){
            Car.SnowCover=1;
            float load=Car.Body.mass/1500f;
            float stress=Y.iceStress[id];
            if(Y.CrackIce(id,dt*load*(.43f+Car.SpeedKmh*.007f))){
                floes[id].gameObject.SetActive(false);floes[id]=null;
                UI.ShowToast("Ice gave way. Head for the bank.",2);
            }else if(stress<=.5f&&Y.iceStress[id]>.5f)floes[id].GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(0x537d96));
        }else{
            Car.MudResistance=.86f;Car.SurfaceWetness=1;
        }
    }
    Transform riverSurface;
    bool inFlood;
    void RiverLevel(){
        if(!riverSurface)riverSurface=transform.Find("Town/Mill River");
        if(!riverSurface)return;
        riverSurface.localPosition=new V(126,-2.25f+Y.riverRise,0);
        riverSurface.localScale=new V(36+130*Y.FloodDepth,.5f,660);
    }
    void FloodDrive(){
        bool wet=Y.InFlood(Car.transform.position);
        if(wet&&!inFlood)UI.ShowToast("Flooded road   /   Water drag and reduced grip",3);
        inFlood=wet;
        if(!wet)return;
        Car.SurfaceWetness=1;
        Car.MudResistance=Max(Car.MudResistance,Y.FloodDepth*1.7f);
    }
    void Soak(float dt){
        Y.ApplyVisibility();
        Y.Accumulate(dt);RiverLevel();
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
    static readonly V[] BadPavement={
        new V(-95,0,74),new V(97,0,-96),new V(163,0,72),new V(-61,0,181),
        new V(-239,0,36),new V(64,0,-179),new V(-29,0,109),new V(241,0,-61),
        new V(-126,0,3),new V(-1,0,-122),new V(202,0,1),new V(95,0,147)};
    void WearRoads(){
        if(terrainOwner!=Y||Y.wearDay==Y.day)return;
        Y.wearDay=Y.day;
        for(int i=0;i<BadPavement.Length;i++){
            if(i>=2&&i%3!=Y.day%3)continue;
            var spot=BadPavement[i];
            int cx=RoundToInt((spot.x+300)/Cell),cz=RoundToInt((spot.z+260)/Cell);
            float before=Depth(cx,cz);
            if(before<0||before>=.19f)continue;
            float next=Min(.19f,before+Y.RoadWear*(Y.InFlood(spot)?2:1));
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                float target=next*(1-.48f*x*x-.41f*z*z);
                float old=Depth(cx+x,cz+z);
                if(old>=0&&old<target)SetDepth(cx+x,cz+z,target);
            }
        }
    }
    void TireTracks(float dt){
        WearRoads();
        if(!Car||!Car.Body)return;
        Car.SnowCover=Y.LocalSnow(Car.transform.position);
        Car.MudResistance=0;
        Car.SurfaceWetness=driving?Clamp01(Y.groundWet):0;
        if(!driving)return;
        LakeDrive(dt);FloodDrive();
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
