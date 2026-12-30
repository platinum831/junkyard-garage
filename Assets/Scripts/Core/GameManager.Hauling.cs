using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 [System.Serializable] public class SoilDrop {
    public V center;
    public int mix;
    public float volume;
    [System.NonSerialized] public Transform mound;
 }
 public sealed partial class GameManager {
    int haul=-1;
    VehicleController parkedMachine;
    readonly YardFleet[] trucks=new YardFleet[2];
    Transform hoist,gate;
    float bedAngle;
    static ProjectCar SiteTruck(int i)=>new ProjectCar{model=31,paint=i==0?0xe3a321:0x328a98,siteTruck=true};
    static string TruckName(int k)=>k==0?"Gold dump truck":"Teal dump truck";
    void RestoreFleet(){
        if(Y.truckPosition==null||Y.truckPosition.Length!=2)
            Y.truckPosition=new[]{Beds[0]+V.forward*1.67f,Beds[1]+V.forward*1.67f};
        if(Y.truckYaw==null||Y.truckYaw.Length!=2)Y.truckYaw=new float[2];
        if(Y.drops==null)Y.drops=new List<SoilDrop>();
        foreach(var drop in Y.drops)ShowDrop(drop);
    }
    int NearbyTruck(){
        if(driving||!Player||Y==null||!Y.heavyYard||earthOwner!=Y)return -1;
        for(int i=0;i<2;i++)if(trucks[i]){
            V local=trucks[i].transform.InverseTransformPoint(Player.transform.position);
            if(Abs(local.x)<3.15f&&Abs(local.y)<3&&local.z>-.45f&&local.z<4.1f)return i;
        }
        return -1;
    }
    void BoardTruck(int i){
        if(haul>=0||driving||!trucks[i])return;
        if(trailerBody){UI.ShowToast("Stow your trailer first.",3);return;}
        haul=i;parkedMachine=Car;
        trucks[i].gameObject.SetActive(false);
        var obj=new GameObject(TruckName(i));obj.transform.SetParent(transform,false);
        Car=obj.AddComponent<VehicleController>();
        PrepareProject(SiteTruck(i));
        Spec.displayName=TruckName(i);
        Car.Teleport(Y.truckPosition[i]+V.up*.06f,Y.truckYaw[i]);
        var fleet=Car.GetComponentInChildren<YardFleet>();
        hoist=fleet.tippingBed;gate=fleet.tailgate;
        AttachPayload(i,hoist);FillBeds();
        Cam.SetVehicle(Car,Spec);EnterCar();
    }
    void AttachPayload(int k,Transform bed){
        var pivot=bedLoads[k].parent;
        pivot.SetParent(bed,false);
        pivot.localPosition=new V(0,-1.41f,1.63f);
        pivot.localRotation=Quaternion.identity;
    }
    void CaptureTruck(){
        if(haul<0||!Car||Y!=earthOwner)return;
        Y.truckPosition[haul]=Car.transform.position;
        Y.truckYaw[haul]=Car.transform.eulerAngles.y;
    }
    void ParkTruck(){
        if(haul<0)return;
        CaptureTruck();
        var truck=trucks[haul];
        truck.transform.SetPositionAndRotation(Y.truckPosition[haul],Quaternion.Euler(0,Y.truckYaw[haul],0));
        AttachPayload(haul,truck.tippingBed);
        truck.gameObject.SetActive(true);
        Car.gameObject.SetActive(false);Destroy(Car.gameObject);
        Car=parkedMachine;Spec=Car.Spec;parkedMachine=null;
        haul=-1;bedAngle=0;hoist=gate=null;
        Cam.SetVehicle(Car,Spec);
    }
    void HaulControls(float direction,float dt){
        if(haul<0)return;
        if(Car.SpeedKmh>4&&direction>0){DirtMessage("Slow to walking speed to raise bed");direction=0;}
        if(Car.SpeedKmh>6)direction=-1;
        bedAngle=Clamp(bedAngle+direction*dt*28,0,52);
        hoist.localRotation=Quaternion.Euler(-bedAngle,0,0);
        gate.localRotation=Quaternion.Euler(bedAngle*1.45f,0,0);
        if(bedAngle<21||Y.bedSoil[haul]<=0)return;
        V outlet=hoist.TransformPoint(new V(0,.13f,-.14f));
        V at=Car.transform.TransformPoint(new V(0,0,-4.55f));
        float amount=Min(Y.bedSoil[haul],dt*1.55f*InverseLerp(20,52,bedAngle));
        if(!GroundForSoil(ref at)){DirtMessage("Move the tailgate over clear ground");return;}
        int mix=Y.aggregate[haul];
        bool paving=Y.Pave(Data,at,mix,amount);
        if(paving){
            UpdateRoadMat();
            DirtMessage(Y.roadLayer==2?"Access road paid +$1100":YardEconomy.Mix[Y.RequiredMix]+" "+Y.paving.ToString("0.00")+" / 3");
        }
        float moved=paving?amount:mix==0?ShiftSoil(at,amount,1.28f,false):LooseSoil(at,amount,false,mix);
        if(moved<=0)return;
        Y.bedSoil[haul]=Max(0,Y.bedSoil[haul]-moved);
        if(Y.bedSoil[haul]<.0001f){Y.bedSoil[haul]=0;Y.aggregate[haul]=0;}
        Pour(outlet,moved,-1,at);FillBeds();
        if(mix!=0)return;
        if(Y.CreditFill(Data,moved,FillDistance(at)))UI.ShowToast("County fill contract complete   +$350",4);
    }
    bool GroundForSoil(ref V at){
        float best=float.PositiveInfinity;
        foreach(var hit in Physics.RaycastAll(at+V.up*3,V.down,16,~0,QueryTriggerInteraction.Ignore)){
            if(hit.transform.IsChildOf(Car.transform)||hit.collider.GetComponentInParent<YardFleet>()||
               hit.collider.transform.IsChildOf(earthworks.transform)||hit.normal.y<.5f)continue;
            if(hit.distance<best){best=hit.distance;at.y=hit.point.y;}
        }
        return best<float.PositiveInfinity;
    }
    // Outside the yard, keep sparse piles instead of allocating a county-sized grid.
    void TintMix(Transform target,int mix){
        var renderer=target.GetComponent<Renderer>();
        if(!renderer)return;
        var props=new MaterialPropertyBlock();
        if(mix!=0)props.SetColor("_Color",mix==1?Color.gray:mix==2?new Color(.86f,.69f,.4f):mix==3?new Color(.1f,.11f,.12f):new Color(.78f,.76f,.71f));
        renderer.SetPropertyBlock(props);
    }
    void ShowDrop(SoilDrop drop){
        if(!drop.mound){
            var o=new GameObject("Dumped soil");
            o.transform.SetParent(earthworks.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=PileShape();
            o.AddComponent<MeshRenderer>().sharedMaterial=earthMaterial;
            o.AddComponent<MeshCollider>().sharedMesh=pileShape;
            drop.mound=o.transform;TintMix(drop.mound,drop.mix);
        }
        float radius=Pow(drop.volume*1.48f,1f/3f);
        drop.mound.position=drop.center+V.up*.01f;
        drop.mound.localScale=new V(radius,radius*.64f,radius);
    }
    Mesh pileShape;
    Mesh PileShape(){
        if(pileShape)return pileShape;
        const int n=20;
        var v=new V[n+1];var triangles=new int[n*3];v[n]=V.up;
        for(int i=0;i<n;i++){
            float a=2*PI*i/n;
            v[i]=new V(Sin(a),0,Cos(a))*(1+.055f*Sin(7*a));
            triangles[i*3]=n;triangles[i*3+1]=i;triangles[i*3+2]=(i+1)%n;
        }
        pileShape=new Mesh{name="Soil slope",vertices=v,triangles=triangles};
        pileShape.RecalculateNormals();return pileShape;
    }
    float LooseSoil(V point,float amount,bool cut,int mix=0){
        SoilDrop closest=null;float best=float.PositiveInfinity;
        foreach(var drop in Y.drops){
            if(!cut&&drop.mix!=mix)continue;
            float distance=GameBalance.FlatDistance(point,drop.center);
            float r=drop.mound.localScale.x;
            if(cut){
                if(distance>r+.35f||point.y>drop.center.y+.64f*Max(0,r-distance)+.2f)continue;
            }else if(distance>1.1f||Abs(point.y-drop.center.y)>1.25f)continue;
            if(distance<best){best=distance;closest=drop;}
        }
        if(closest==null){
            if(cut||!GroundForSoil(ref point))return 0;
            closest=new SoilDrop{center=point,mix=mix};Y.drops.Add(closest);
        }
        if(cut)amount=Min(amount,closest.volume);
        closest.volume+=cut?-amount:amount;
        if(closest.volume<=.00001f){
            Destroy(closest.mound.gameObject);Y.drops.Remove(closest);
        }else ShowDrop(closest);
        return amount;
    }
 }
}
