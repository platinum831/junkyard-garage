using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    readonly Dictionary<Transform,ProjectCar> recoverable=new Dictionary<Transform,ProjectCar>();
    readonly Dictionary<ProjectCar,Transform> parked=new Dictionary<ProjectCar,Transform>();
    LineRenderer rope;
    Rigidbody towTarget;
    Transform stake,hand,hookModel;
    bool carrying;
    V towPoint;
    string hookHint;
    float paidOut;
    const float Reach=2.65f;
    static readonly string[] RigNames={"Cable","Chain","Kinetic strap","Snatch block"};
    int Rig=>Clamp(Y?.recoveryRig??0,0,3);
    float MaxLine=>Rig==1?8:Rig==2?12:Rig==3?16:32;
    float RigRate=>Rig==3?1.3f:2.6f;
    float Tension(float stretch,float speed){
        float stiffness=Rig==1?46:Rig==2?7:17;
        return Max(0,stretch*stiffness-speed*(Rig==2?1.6f:3));
    }
    Transform pulley;
    void CycleRig(){
        if(carrying||towTarget||stake)return;
        Y.recoveryRig=(Rig+1)%4;
        SaveProgress(false);
        UI.ShowToast(RigNames[Rig]+"   /   "+MaxLine+" m",2);
    }
    bool JeepReady=>Mode==GameMode.Playing&&haul<0&&Y?.Active?.model==34&&Car&&Car.Body;
    V Fairlead=>Car.transform.TransformPoint(0,.52f,2.31f);
    V Hook=>carrying?hand.position:stake?stake.position:towTarget.transform.TransformPoint(towPoint);
    static readonly V[] FindSpots={
        new V(-63,.04f,56),new V(84,.04f,-133),new V(-227,.04f,-79),
        new V(175,.04f,129),new V(226,.04f,-155),new V(-117,.04f,166),new V(-65,.04f,148),new V(196,.04f,-148)};
    void FindBarn(Transform root,V pos){
        Transform barn=new GameObject("Old salvage barn").transform;
        barn.SetParent(root,false);barn.position=pos;
        void Board(V p,V dims,int color,bool solid=false){
            var board=Piece(barn,p,dims,color);
            if(solid)board.AddComponent<BoxCollider>();
        }
        Board(new V(0,1.8f,5),new V(8,3.6f,.18f),0x873e30,true);
        for(int s=-1;s<=1;s+=2){
            Board(new V(s*4,1.8f,0),new V(.17f,3.6f,10),0x863f32,true);
            Board(new V(s*3,1.8f,-5),new V(2,3.6f,.18f),0x72392b,true);
            for(int j=-5;j<=5;j++)
                Board(new V(s*4.1f,1.8f,j),new V(.13f,3.6f,.14f),0x542f21);
            var roof=Piece(barn,new V(s*2.14f,4.22f,0),new V(4.62f,.17f,10.8f),0x4c555e);
            roof.transform.localRotation=Quaternion.Euler(0,0,-s*18);
            Board(new V(s*2,1.85f,-5.13f),new V(.18f,3.7f,.2f),0xe5cd96);
        }
        Board(new V(0,3.55f,-5.13f),new V(8.24f,.22f,.25f),0xe5cd96);
    }
    readonly Dictionary<Transform,int> hiddenCars=new Dictionary<Transform,int>();
    Transform FindNear(V point,float range){
        Transform best=null;
        foreach(var pair in hiddenCars){
            if(!pair.Key||!pair.Key.gameObject.activeInHierarchy)continue;
            float dist=V.Distance(point,pair.Key.position);
            if(dist<range){best=pair.Key;range=dist;}
        }
        return best;
    }
    string FindPrompt(){
        if(driving||!Player||Y==null)return null;
        var t=FindNear(Player.transform.position,3.6f);
        if(!t)return null;
        if(hiddenCars[t]>=6&&Y.RoomFor(recoverable[t]))return "E   Recover barn find   /   Condition unknown";
        return Y.RoomFor(recoverable[t])?"E   Recover abandoned "+recoverable[t].Name+" to garage":"Free a bay to recover this wreck";
    }
    bool ClaimNearby(){
        if(driving||!GameKeys.Down(KeyCode.E))return false;
        var t=FindNear(Player.transform.position,3.6f);
        if(!t)return false;
        var found=Y.RecoverFind(hiddenCars[t]);
        if(found==null){UI.ShowToast("Free a bay first.",2);return true;}
        Unhook();hiddenCars.Remove(t);recoverable.Remove(t);t.gameObject.SetActive(false);
        SaveProgress(false);RefreshTown();UI.ShowToast(found.Name+" recovered. Open My bays to inspect it.",4);return true;
    }
    float wreckMass;
    Transform rollbackDeck,rollingWreck;
    float deckCycle;
    bool unloading;
    V pickupPosition;
    Quaternion pickupRotation;
    bool HasRollback=>Y?.Active!=null&&Y.Active.Rollback&&Car&&Car.Body;
    void PoseDeck(float tilt){
        rollbackDeck.localPosition=new V(0,1.32f-.59f*tilt,-2.18f-2.45f*tilt);
        rollbackDeck.localRotation=Quaternion.Euler(-14*tilt,0,0);
    }
    void SetUpRollback(){
        if(rollbackDeck)Destroy(rollbackDeck.gameObject);
        rollbackDeck=null;rollingWreck=null;deckCycle=0;
        if(Y.rollbackCargo!=0&&(!HasRollback||Y.rollbackOwner!=Y.active)){
            Y.rollbackCargo=Y.rollbackOwner=0;
        }
        if(!HasRollback)return;
        Car.Body.mass=Spec.mass+Y.Active.TubeMass;
        rollbackDeck=RigNode("Hydraulic rollback",Car.transform);
        Piece(rollbackDeck,V.zero,new V(2.28f,.13f,5.38f),0x41484c);
        foreach(int sign in new[]{-1,1}){
            Piece(rollbackDeck,new V(sign*1.11f,.12f,0),new V(.065f,.16f,5.34f),0xe89524);
            for(int j=-4;j<=4;j++)Piece(rollbackDeck,new V(sign*1.15f,.12f,j*.58f),new V(.02f,.055f,.21f),0xffdb89,true);
        }
        Piece(rollbackDeck,new V(0,.24f,2.58f),new V(2.15f,.48f,.1f),0x252b30);
        PoseDeck(0);
        if(Y.rollbackCargo==0)return;
        var cargoCar=new ProjectCar{model=YardEconomy.FindModels[Y.rollbackCargo-1],mud=.72f};
        rollingWreck=YardFleet.Create(cargoCar,rollbackDeck).transform;
        rollingWreck.localPosition=V.up*.08f;rollingWreck.localRotation=Quaternion.identity;
        wreckMass=VehicleCatalog.Get(YardFleet.Class(cargoCar)).mass;Car.Body.mass+=wreckMass;
    }
    bool RollbackInput(){
        if(!HasRollback||!driving||!rollbackDeck)return false;
        if(deckCycle<=0){
            if(!GameKeys.Down(KeyCode.U))return false;
            if(trailerBody||Car.SpeedKmh>1){UI.ShowToast("Stop and unhitch before using the rollback.",3);return true;}
            unloading=Y.rollbackCargo!=0;
            if(unloading){
                if(GameBalance.FlatDistance(Car.transform.position,RoadStall(0))>23||Y.RoadCount>=Y.slots){
                    UI.ShowToast("Stop at the garage with a free road bay.",3);return true;
                }
            }else{
                var t=FindNear(Car.transform.TransformPoint(0,0,-7),3.7f);
                if(!t||!Y.LoadFind(hiddenCars[t])){UI.ShowToast("Back up to a wreck, 4–10 m behind the cab. Keep a bay free.",3);return true;}
                pickupPosition=t.position;pickupRotation=t.rotation;
                hiddenCars.Remove(t);recoverable.Remove(t);t.gameObject.SetActive(false);
                SetUpRollback();
            }
            deckCycle=.001f;
        }
        Car.Body.velocity=V.zero;Car.Body.angularVelocity=V.zero;
        deckCycle+=Time.deltaTime;
        float time=Min(deckCycle,4);
        PoseDeck(Clamp01(Min(time,4-time)));
        float slide=SmoothStep(0,1,(time-1)*.5f);
        if(unloading)rollingWreck.localPosition=new V(0,.08f,-4.6f*slide);
        else{
            rollingWreck.position=V.Lerp(pickupPosition,rollbackDeck.TransformPoint(V.up*.08f),slide);
            rollingWreck.rotation=Quaternion.Slerp(pickupRotation,rollbackDeck.rotation,slide);
        }
        if(time>=4){
            deckCycle=0;
            if(unloading){
                var delivered=Y.UnloadFind(Data);
                RefreshTown();UI.ShowToast(delivered!=null?"Recovered to My bays   +$250":"Free a bay before unloading.",3);
            }else UI.ShowToast("Load secured. Return to Bay 01 and press U.",3);
            SaveProgress(false);
        }
        return true;
    }
    void RecoverySites(Transform root){
        SetUpRollback();
        hiddenCars.Clear();
        for(int i=0;i<FindSpots.Length;i++){
            if(i>=6)FindBarn(root,FindSpots[i]);
            if(Y.rollbackCargo==i+1)continue;
            if((Y.collectedSites&(1<<i))!=0)continue;
            var wreck=new ProjectCar{model=YardEconomy.FindModels[i],mud=.72f,rust=.26f+i*.025f};
            if(i==1||i==3)wreck.MarkIncident(1);
            if(i==2||i==4)wreck.MarkIncident(2);
            var t=YardFleet.Create(wreck,root).transform;
            t.SetPositionAndRotation(FindSpots[i],Quaternion.Euler(0,i>=6?180:37*i+18,0));
            hiddenCars[t]=i;recoverable[t]=wreck;
        }
        for(int side=-1;side<=1;side+=2){
            var c=new ProjectCar{model=side<0?5:0,paint=side<0?0x984530:0x37778a};
            var t=YardFleet.Create(c,root).transform;
            t.position=new V(side*75,.035f,15);
            recoverable[t]=c;
            Plaque(t,new V(0,2.2f,0),0,2,.45f,"RECOVERY");
        }
    }
    void Unhook(){
        if(pulley)pulley.gameObject.SetActive(false);
        carrying=false;
        if(hand)hand.gameObject.SetActive(false);
        if(hookModel)hookModel.gameObject.SetActive(false);
        if(rope){rope.enabled=false;rope.gameObject.SetActive(false);}
        if(stake)Destroy(stake.gameObject);
        if(towTarget){towTarget.velocity=V.zero;towTarget.isKinematic=true;}
        stake=null;towTarget=null;
    }
    void MakeHook(){
        if(!hand){
            hand=new GameObject("Winch glove").transform;
            hand.SetParent(camComponent.transform,false);
            hand.localPosition=new V(.19f,-.126f,.49f);
            Piece(hand,new V(.06f,-.079f,-.138f),new V(.105f,.105f,.294f),0x344c57).transform.localRotation=Quaternion.Euler(-28,-21,0);
            Piece(hand,new V(.025f,-.02f,-.02f),new V(.081f,.096f,.1f),0x543523);
            for(int i=0;i<4;i++)Piece(hand,new V(-.018f,.011f-i*.02f,.012f),new V(.048f,.017f,.042f),0xbc7937);
            hookModel=new GameObject("Forged recovery hook").transform;
            hookModel.SetParent(transform,false);
            Piece(hookModel,new V(0,.048f,0),new V(.022f,.118f,.026f),0xffa32c);
            for(int i=0;i<=8;i++){
                float angle=i*PI/8;
                Piece(hookModel,new V(-.039f+.039f*Cos(angle),.106f+.039f*Sin(angle),0),new V(.023f,.025f,.024f),0xffa32c).transform.localRotation=Quaternion.Euler(0,0,angle*Rad2Deg);
            }
            Piece(hookModel,new V(-.04f,.079f,0),new V(.08f,.011f,.015f),0x89949a).transform.localRotation=Quaternion.Euler(0,0,-31);
            hand.gameObject.SetActive(false);
        }
    }
    void TakeCable(){
        MakeHook();
        carrying=true;hand.gameObject.SetActive(true);hookModel.gameObject.SetActive(true);
        if(!rope){
            rope=new GameObject("Winch cable").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform,false);rope.positionCount=2;rope.widthMultiplier=.033f;
            rope.sharedMaterial=Mat.Unlit(YardFleet.Tint(0xf5bc52));
        }
        rope.gameObject.SetActive(true);rope.enabled=true;
        paidOut=V.Distance(Fairlead,Hook);DrawCable();
    }
    void DrawCable(){
        bool doubled=Rig==3&&!carrying;
        rope.positionCount=doubled?3:2;
        rope.widthMultiplier=Rig==2?.085f:Rig==1?.05f:.033f;
        rope.startColor=rope.endColor=Rig==1?Color.gray:Rig==2?new Color(1,.36f,.04f):Color.white;
        rope.SetPosition(0,Fairlead);rope.SetPosition(1,Hook);
        if(doubled){
            rope.SetPosition(2,Fairlead+Car.transform.right*.54f);
            if(!pulley){
                pulley=RigNode("Double line block",transform);
                AirShape(pulley,PrimitiveType.Cylinder,V.zero,new V(.25f,.065f,.25f),0x41474e);
                Piece(pulley,V.up*.07f,new V(.17f,.025f,.27f),0xe88a19);
            }
            pulley.gameObject.SetActive(true);pulley.position=Hook;
        }
        if(carrying){
            hookModel.SetParent(hand,false);
            hookModel.localPosition=V.zero;hookModel.localRotation=Quaternion.identity;
        }else{
            hookModel.SetParent(transform,true);
            hookModel.SetPositionAndRotation(Hook,Quaternion.LookRotation((Fairlead-Hook).normalized));
        }
    }
    void AttachCable(Transform best,V point,bool tree){
        if(V.Distance(Fairlead,point)>MaxLine){UI.ShowToast("Out of cable. Move the Jeep closer.",2);return;}
        if(tree){
            stake=Piece(transform,V.zero,new V(.14f,.1f,.14f),0xffa428).transform;
            stake.position=point;
            var strap=stake.gameObject.AddComponent<LineRenderer>();
            strap.widthMultiplier=.077f;strap.positionCount=20;strap.loop=true;
            strap.sharedMaterial=Mat.Unlit(YardFleet.Tint(0xff8c28));
            V center=new V(best.position.x,point.y,best.position.z);
            for(int i=0;i<20;i++){
                float t=i*PI/10;
                strap.SetPosition(i,center+new V(Cos(t),0,Sin(t))*V.Distance(point,center));
            }
        }else{
            towPoint=best.InverseTransformPoint(point);
            towTarget=best.GetComponent<Rigidbody>();
            if(!towTarget){
                var spec=VehicleCatalog.Get(YardFleet.Class(recoverable[best]));
                var box=best.gameObject.AddComponent<BoxCollider>();
                box.size=new V(spec.width,.98f,spec.length);box.center=V.up*.49f;
                towTarget=best.gameObject.AddComponent<Rigidbody>();towTarget.mass=spec.mass;
                box.material.dynamicFriction=.19f;box.material.staticFriction=.18f;box.material.frictionCombine=PhysicMaterialCombine.Minimum;
                towTarget.drag=1.7f;towTarget.angularDrag=4;
                towTarget.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            }
            towTarget.isKinematic=false;
        }
        hookModel.SetParent(transform,true);carrying=false;hand.gameObject.SetActive(false);paidOut=V.Distance(Fairlead,Hook);DrawCable();
        UI.ShowToast("Hook secured. Return to the Jeep.",3);
    }
    bool CableAim(Ray ray,bool click){
        hookHint=null;
        bool Near(V p)=>new Bounds(p,V.one*.57f).IntersectRay(ray,out float t)&&t<Reach;
        if(!carrying){
            bool linked=stake||towTarget;
            if(!Near(Fairlead)&&!(linked&&Near(Hook)))return false;
            hookHint=linked?"Click to stow cable":"Click to grab winch hook";
            if(click){
                if(linked)Unhook();
                else if(trailerBody||Car.SpeedKmh>2)UI.ShowToast("Stop and unhitch the trailer first.",2);
                else TakeCable();
            }
            return true;
        }
        hookHint="Aim at a bumper or tree trunk   /   V stow";
        float closest=Reach;
        Transform best=null;V point=V.zero;bool tree=false;
        if(Physics.Raycast(ray,out var hit,Reach,~(1<<GameBalance.PlayerLayer),QueryTriggerInteraction.Ignore)){
            closest=hit.distance+.06f;
            for(var t=hit.transform;t;t=t.parent){
                if(t.name!="ParkTree"&&t.name!="SideTree"&&t.name!="TreeLine"&&t.name!="Valley pine"&&t.name!="Riverside")continue;
                V offset=V.ProjectOnPlane(hit.point-t.position,V.up);
                if(offset.magnitude>.95f||hit.point.y-t.position.y>2.4f)break;
                best=t;tree=true;
                point=t.position+V.up*.85f+offset.normalized*Max(.23f,offset.magnitude+.025f);
                break;
            }
        }
        foreach(var pair in recoverable){
            var t=pair.Key;
            if(!t||!t.gameObject.activeInHierarchy||pair.Value.Type.c)continue;
            var spec=VehicleCatalog.Get(YardFleet.Class(pair.Value));
            var local=new Ray(t.InverseTransformPoint(ray.origin),t.InverseTransformDirection(ray.direction));
            for(int end=-1;end<=1;end+=2){
                V mount=new V(0,.49f,end*(spec.length*.5f+.15f));
                if(!new Bounds(mount,new V(spec.width,1,.67f)).IntersectRay(local,out float d)||d>closest)continue;
                closest=d;best=t;point=t.TransformPoint(mount);tree=false;
            }
        }
        if(!best)return false;
        hookHint=tree?"Click to wrap strap around tree":"Click to hook "+recoverable[best].Name;
        if(click)AttachCable(best,point,tree);
        return true;
    }
    bool WinchInput(){
        Cam.RecoveryView=JeepReady&&!driving;
        if(!JeepReady){
            if(rope&&rope.enabled)Unhook();
            if(hookModel)hookModel.gameObject.SetActive(false);
            return false;
        }
        if(!carrying&&!stake&&!towTarget){
            if(!driving&&V.Distance(Player.transform.position,Fairlead)<3.5f&&GameKeys.Down(KeyCode.U)){CycleRig();return true;}
            MakeHook();
            hookModel.SetParent(transform,true);
            hookModel.gameObject.SetActive(!driving);
            hookModel.SetPositionAndRotation(Fairlead,Car.transform.rotation*Quaternion.Euler(0,0,180));
        }
        if(driving){
            if(carrying||GameKeys.Down(KeyCode.V))Unhook();
        }else{
            if((carrying||stake||towTarget)&&GameKeys.Down(KeyCode.V)){Unhook();return true;}
            if(carrying&&GameKeys.Down(KeyCode.F)){UI.ShowToast("Attach or stow the cable first.",2);return true;}
            bool click=Input.GetMouseButtonDown(0);
            var aim=camComponent.ViewportPointToRay(new V(.5f,.5f,0));
            if(!Cam.FootFirst){
                var eye=Player.transform.position+V.up*1.59f;
                aim.origin=aim.GetPoint(Mathf.Max(0,V.Dot(eye-aim.origin,aim.direction)));
            }
            if(CableAim(aim,click)&&click)return true;
        }
        if(rope&&rope.enabled&&(carrying||stake||towTarget))DrawCable();
        return false;
    }
    void WinchStep(bool reel){
        if(Y!=null&&(Y.winchCutout||!reel||!driving||carrying||!rope||!rope.enabled)){
            Y.WinchDuty(Time.fixedDeltaTime,0);
            if(Y.winchCutout)reel=false;
        }
        if(!rope||!rope.enabled)return;
        if(!JeepReady||(!carrying&&!stake&&!towTarget)||trailerBody){Unhook();return;}
        V delta=Hook-Fairlead;
        float length=delta.magnitude;
        if(length>MaxLine){Unhook();UI.ShowToast("Cable limit reached. Hook returned to Jeep.",3);return;}
        if(!carrying&&length<(stake?1.6f:1.05f)){Unhook();return;}
        if(carrying||!driving){paidOut=length;return;}
        if(Rig==1||Rig==2){
            var direction=delta.normalized;
            float separation=V.Dot((towTarget?towTarget.velocity:V.zero)-Car.Body.velocity,direction);
            float force=length<=paidOut?0:Min(24,Tension(length-paidOut,-separation));
            Car.Body.AddForce(direction*force,ForceMode.Acceleration);
            if(towTarget)towTarget.AddForce(-direction*force*Car.Body.mass,ForceMode.Force);
            return;
        }
        if(!reel){paidOut=length;return;}
        paidOut=Max(1,Min(length,paidOut)-Time.fixedDeltaTime*RigRate);
        var body=towTarget?towTarget:Car.Body;
        V axis=delta.normalized*(towTarget?-1:1);
        float speed=V.Dot(body.velocity,axis);
        float multiplier=Rig==3?2:1;
        float pull=Min(Tension(length-paidOut,speed)*multiplier,(stake?20:13)*multiplier);
        pull=Min(pull,Max(0,4-speed)/Time.fixedDeltaTime);
        Y.WinchDuty(Time.fixedDeltaTime,Max(.1f,pull/((stake?20:13)*multiplier)));
        if(Y.winchCutout){paidOut=length;return;}
        if(stake){
            // Limit the cable's radial speed while retaining lateral and vertical movement.
            float takeUp=Min(RigRate,Max(0,(length-paidOut)*6));
            body.velocity+=axis*Clamp(takeUp-speed,0,1.8f*multiplier);
        }else body.AddForce(axis*pull,ForceMode.Acceleration);
        if(towTarget)Car.Body.AddForce(delta.normalized*pull*.24f,ForceMode.Acceleration);
    }
    void WinchHud(){
        if(driving&&HasRollback)GUI.Box(new Rect(Screen.width*.5f-245,58,490,27),
            deckCycle>0?"Hydraulics operating":Y.rollbackCargo!=0?"U   Unload at Bay 01   /   +$250":"U   Load wreck behind truck   /   Stop first");
        if(!JeepReady)return;
        bool linked=stake||towTarget;
        string msg;
        if(driving)msg=linked?(stake?"Tree":"Vehicle")+"   "+paidOut.ToString("0.0")+" m   /   Hold H to reel   /   V release":"F   Exit and grab the front winch hook";
        else{
            GUI.Label(new Rect(Screen.width*.5f-5,Screen.height*.5f-10,20,20),"+");
            msg=hookHint??(linked?"F   Get in the Jeep to reel":"Move mouse to look   /   Click the front winch");
            if(carrying)msg=paidOut.ToString("0.0")+" / "+MaxLine+" m    "+msg;
            else if(!linked&&V.Distance(Player.transform.position,Fairlead)<3.5f)msg="U   "+RigNames[Rig]+"   /   Click hook";

        }
        if(driving&&linked){
            if(Rig==1||Rig==2)msg=RigNames[Rig]+"   /   Reverse gently to tension   /   V release";
            if(Rig==3)msg="Snatch block   /   Hold H for double line   /   V release";
            if(Y.winchCutout)msg="Winch cooling   /   Resumes at 35%   /   V release";
            GUI.Box(new Rect((Screen.width-210)/2,82,210,26),"Winch heat   "+RoundToInt(Y.winchHeat*100)+"%");
        }
        GUI.Box(new Rect((Screen.width-480)/2,54,480,26),GameKeys.Hint(msg,driving?1:0));
    }
 }
}
