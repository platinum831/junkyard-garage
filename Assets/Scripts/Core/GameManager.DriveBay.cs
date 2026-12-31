using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    sealed class DriveBay {
        public Transform root;
        public readonly Supply[] supplies=new Supply[2];
        public readonly Transform[] panels=new Transform[14],lights=new Transform[2];
        public Light daylight;
        public float pressure;
        public bool pump,charging;
        public Transform needle;
        public Transform dimmer,compressorRocker,runLamp;
        public TextMesh percentage;
        public Transform rocker,offer,palette,marker;
        public readonly System.Collections.Generic.List<Light> ceiling=new System.Collections.Generic.List<Light>();
        public readonly System.Collections.Generic.List<Renderer> bulbs=new System.Collections.Generic.List<Renderer>();
        public BoxCollider gate;
        public float travel;
        public bool open,heavy;
        public V Center=>root.position;
        public V Local(V point)=>point-Center;
        public bool Inside(V point){
            V p=Local(point);return Abs(p.x)<8.5f&&Abs(p.z)<10;
        }
        public bool Aligned(V point){
            V p=Local(point);return Abs(p.x)<1.48f&&Abs(p.z)<3.9f;
        }
    }
    DriveBay townBay,worksBay,currentBay;
    static V TownLift=>new V(-11,.029f,13.5f);
    static V WorksLift=>new V(-144,.029f,39);
    bool roadService;
    void EnsureDriveBays(){
        if(townBay==null)townBay=CreateDriveBay(false);
        if(Y.heavyYard&&worksBay==null)worksBay=CreateDriveBay(true);
        if(worksBay!=null)worksBay.root.gameObject.SetActive(Y.heavyYard);
    }
    DriveBay CreateDriveBay(bool heavy){
        var b=new DriveBay{heavy=heavy,root=new GameObject(heavy?"West Works":"Bay 01").transform};
        b.root.SetParent(transform,false);b.root.position=heavy?WorksLift:TownLift;
        var previous=currentBay;currentBay=b;
        WorkshopRoom(b.root,heavy);
        BuildGauge(b);
        BoxCollider Wall(float x,float y,float z,float w,float h,float d){
            var o=new GameObject("Shop collision");o.transform.SetParent(b.root,false);
            o.transform.localPosition=new V(x,y,z);var c=o.AddComponent<BoxCollider>();c.size=new V(w,h,d);return c;
        }
        foreach(int s in new[]{-1,1}){
            Wall(s*8.5f,3,0,.15f,6,20);
            Wall(s*5.8f,3,-10,5.55f,6,.26f);
            Wall(s*2.23f,2,-1.05f,.39f,4,.47f);
            Wall(s*7.86f,.6f,0,1.38f,1.2f,8);
        }
        Wall(0,3,10,17,6,.18f);Wall(0,5.18f,-10,6.2f,1.68f,.22f);
        Wall(0,4.08f,-1.05f,4.72f,.18f,.43f);
        Wall(0,6,0,17,.16f,20);
        b.gate=Wall(0,2.17f,-9.78f,6.17f,4.34f,.13f);
        var label=new GameObject("Fascia").AddComponent<TextMesh>();
        label.transform.SetParent(b.root,false);label.transform.localPosition=new V(0,5.22f,-10.32f);
        label.text=heavy?"WEST WORKS    /    HEAVY":"JUNKYARD GARAGE    /    01";
        label.fontSize=80;label.characterSize=.078f;label.anchor=TextAnchor.MiddleCenter;label.color=Orange;
        WallText.Fit(label,9.8f,.74f);
        for(int side=-1;side<=1;side+=2)
            Plaque(b.root,new V(side*8.66f,2.64f,0),-90*side,10,1.18f,heavy?"WEST WORKS":"JUNKYARD GARAGE");
        for(int i=-2;i<=2;i++)
            Piece(b.root,new V(i*.65f,.012f,0),new V(.46f,.014f,.11f),0xfac350);
        // Keep the apron clear and show the lane through the open door.
        foreach(int s in new[]{-1,1})Piece(b.root,new V(1.78f*s,.012f,-10.2f),new V(.066f,.012f,10.4f),0xffbf42);
        b.open=heavy?Y.worksOpen:Y.bayOpen;
        if(Blocking(b))b.open=true;
        b.travel=b.open?travelMax:0;
        PoseEntrance(b);
        InstallSwitch(b);currentBay=previous;
        return b;
    }
    bool Blocking(DriveBay b){
        var zone=new Bounds(b.Center+new V(0,2,-9.85f),new V(6.52f,4.7f,1.52f));
        if(Car&&Car.gameObject.activeInHierarchy&&zone.Intersects(Car.GetComponent<BoxCollider>().bounds))return true;
        if(trailerBody&&zone.Intersects(trailerBody.GetComponent<BoxCollider>().bounds))return true;
        return Player&&Player.gameObject.activeInHierarchy&&zone.Contains(Player.transform.position+V.up);
    }
    DriveBay NearbyBay(){
        if(townBay==null)return null;
        V p=driving?Car.transform.position:Player.transform.position;
        var b=worksBay!=null&&Y.heavyYard&&p.x< -80?worksBay:townBay;
        var local=b.Local(p);
        return Abs(local.x)<8.5f&&local.z>=-22&&local.z<10?b:null;
    }
    void RestoreDoor(DriveBay b,bool savedOpen){
        RefreshLights(b);b.open=savedOpen||Blocking(b);
        b.travel=b.open?travelMax:0;
        PoseEntrance(b);
    }
    void RoadGateTick(DriveBay b){
        if(b==null||!b.root.gameObject.activeSelf)return;
        if(!b.open&&Blocking(b)&&b.travel>0){b.open=true;UI.ShowToast("Doorway occupied. Reopening.",2);}
        if(b.heavy)Y.worksOpen=b.open;else Y.bayOpen=b.open;
        float before=b.travel;
        b.travel=MoveTowards(before,b.open?travelMax:0,Time.deltaTime*2.18f);
        if(before!=b.travel)PoseEntrance(b);
    }
    // Keep the camera crosshair on target, but measure reach at player depth.
    Ray BayAim(){
        var ray=camComponent.ViewportPointToRay(new V(.5f,.5f,0));
        var eye=Player.transform.position+V.up*1.59f;
        ray.origin=ray.GetPoint(Mathf.Max(0,V.Dot(eye-ray.origin,ray.direction)));
        return ray;
    }
    bool BayControls(){
        EnsureDriveBays();
        RoadGateTick(townBay);RoadGateTick(worksBay);
        var b=NearbyBay();
        if(RoadPower(b))return true;
        if(b==null)return false;
        if(!driving){
            currentBay=b;
            var ray=BayAim();
            if(carriedPlug<0&&DoorControl(ray,false))powerHint=toolHint;
        }
        if(!driving&&carriedPlug<0&&Input.GetMouseButtonDown(0)){
            var ray=BayAim();
            if(LightControl(ray,true)||DoorControl(ray,true))return true;
            if(LiftControl(ray,false)){
                if(!HasVehicle||!b.Aligned(Car.transform.position))UI.ShowToast("Park on the lift first.",2);
                else {StartRoadService(b);if(onLift!=null)LiftControl(ray,true);}
                return true;
            }
        }
        if(!HasVehicle||!b.Aligned(Car.transform.position))return false;
        if(!GameKeys.Down(KeyCode.G))return false;
        StartRoadService(b);return true;
    }
    void StartRoadService(DriveBay b){
        if(!b.Aligned(Car.transform.position)||Car.Body.velocity.magnitude>.55f){
            UI.ShowToast("Stop between the yellow lines on the lift.",3);return;
        }
        if(trailerBody){UI.ShowToast("Press J to stow the trailer first.",3);return;}
        var c=Y.Active;
        if(c==null){OpenGarage();return;}
        if(c.Type.c!=b.heavy){UI.ShowToast(c.Type.c?"Heavy equipment needs West Works.":"Use Bay 01 for road vehicles.",3);return;}
        if(!driving&&GameBalance.FlatDistance(Player.transform.position,Car.transform.position)>6){
            UI.ShowToast("Walk closer to the lift.",2);return;
        }
        if(driving)ExitCar();
        OpenBusiness(1);selection=Y.garage.IndexOf(c);
        EnsureStudio();
        roadService=true;EnterShop(c);
    }
    string DriveHint(){
        if(!driving&&powerHint!=null)return powerHint;
        var b=NearbyBay();if(b==null)return null;
        if(HasVehicle&&b.Aligned(Car.transform.position)){
            if(driving&&Car.SpeedKmh>2)return "Stop on the lift";
            return "G   Service   /   F   "+(driving?"Get out":"Drive")+"";
        }
        if(Abs(b.Local(driving?Car.transform.position:Player.transform.position).x)>4.6f)return null;
        if(b.open&&b.travel<4.34f)return "Opening garage   /   Wait for clearance";
        return driving?(b.open?"Park between the yellow lines":"F   Get out to open the door"):"Aim and click door buttons   /   Green up, red down";
    }
    bool hiddenCar,hiddenPlayer;
    void BeginBayScene(ProjectCar c){
        ReleaseCord();
        EnsureDriveBays();currentBay=c.Type.c?worksBay:townBay;
        for(int i=0;i<2;i++)PresentCord(currentBay,i);
        room.transform.position=currentBay.Center;
        studioBackdrop=studio.backgroundColor;
        studio.backgroundColor=new Color(.52f,.74f,.86f);
        hiddenCar=Car&&Car.gameObject.activeSelf&&currentBay.Inside(Car.transform.position);
        hiddenPlayer=Player&&Player.gameObject.activeSelf;
        if(hiddenCar)Car.gameObject.SetActive(false);
        if(hiddenPlayer)Player.gameObject.SetActive(false);
    }
    void RestoreBayScene(){
        if(hiddenCar&&Car)Car.gameObject.SetActive(true);
        if(hiddenPlayer&&Player)Player.gameObject.SetActive(true);
        hiddenCar=hiddenPlayer=false;
        if(currentBay.heavy)Y.worksOpen=openBay;else Y.bayOpen=openBay;
        roadService=false;
    }
    void FinishDriveBay(bool drive,bool walk){
        if(drive&&onLift.EngineDead){ShopNotice("Engine failure. Pull the engine and rebuild it on the stand.");return;}
        if(drive&&(onLift.Incomplete||liftHeight>.02f||liftGoal>.02f)){
            ShopNotice(onLift.Incomplete?"Finish assembly before driving.":"Lower the lift using the post first.");return;
        }
        if(drive&&trailerBody){ShopNotice("Stow your trailer in town before changing vehicles.");return;}
        bool facingOut=roadService&&Car.transform.forward.z<0;
        var b=currentBay;var c=onLift;
        V feet=walk?studio.transform.position:new V(b.Center.x+3.15f,0,b.Center.z+.25f);
        float heading=walk?yaw:-90;
        if(drive||walk){openBay=true;shutterTravel=travelMax;PoseEntrance(b);}
        CloseShop();
        if(driving)ExitCar();
        if(!c.Incomplete){
            if(Y.Active!=c){Y.active=c.uid;Spec=VehicleCatalog.Get(Data.vehicleIndex);SpawnCar();}
            // The service stand faces north. Reverse down the marked apron to leave.
            Car.Teleport(b.Center+V.up*.065f,facingOut?180:0);
        }else if(c==Y.Active){
            Y.active=-1;Spec=VehicleCatalog.Get(Data.vehicleIndex);SpawnCar();
            Car.Teleport(BaySpawn(),GameBalance.BayYaw);
        }
        Player.Teleport(GroundPoint(feet.x,feet.z),heading);
        Cam.SetFootYaw(heading);Cam.SetMode(CameraMode.Foot);
        if(drive)EnterCar();
        LeaveDesk();
        UI.ShowToast(drive?(facingOut?"W   Drive out":"S   Reverse out of the bay"):c.Incomplete?"Unfinished project stored in My bays.":"F   Drive    /    G   Resume service",3);
    }
 }
}
