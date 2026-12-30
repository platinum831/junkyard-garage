using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace JunkyardGarage {
 public sealed partial class GameManager {
    // Half-metre cells. The integral of a surface with a fixed zero border is
    // the sum of its interior heights times the cell area.
    const int NX=73,NZ=57;
    const float Cell=.5f,Area=Cell*Cell,BedCapacity=3f;
    static readonly V Pit=new V(-172,0,24);
    static readonly V[] Beds={new V(-181,0,30),new V(-163,0,30)};
    GameObject earthworks;
    Mesh dirtMesh;
    MeshCollider soilCollider;
    V[] soilVertices;
    Material earthMaterial;
    readonly Transform[] bedLoads=new Transform[2];
    YardEconomy earthOwner;
    float nextBake;
    HydraulicRig workingRig;
    Transform scoopLoad,hoeLoad;
    string soilHint="";
    float hintEnd;
    static float Capacity(int id,bool rear)=>rear?.25f:id==11?.20f:id==16?.5f:1f;

    // Short-lived visual clods share a pool. The height field owns the actual volume.
    readonly Transform[] clods=new Transform[48];
    readonly V[] clodVelocity=new V[48];
    readonly float[] speedY=new float[48], landing=new float[48];
    int nextClod;
    void Pour(V lip,float amount,int bed,V? destination=null){
        int count=Clamp(CeilToInt(amount*95),1,10);
        for(int i=0;i<count;i++){
            int n=nextClod;nextClod=(nextClod+1)%clods.Length;
            if(!clods[n])clods[n]=Heap(earthworks.transform,V.zero,V.one);
            var t=clods[n];t.gameObject.SetActive(true);
            float angle=n*2.4f;
            t.position=lip+new V(Cos(angle)*.15f,.04f*(n%4),Sin(angle)*.13f);
            t.localScale=new V(.13f,.106f,.11f)*(.7f+.18f*(n%5));
            speedY[n]=.5f;
            landing[n]=destination?.y??(bed>=0?bedLoads[bed].parent.position.y+1.5f+Y.bedSoil[bed]*.22f:0);
            clodVelocity[n]=V.zero;
            if(destination.HasValue){
                float flight=Max(.1f,(Sqrt(.25f+19.62f*Max(0,lip.y-landing[n]))-.5f)/9.81f);
                clodVelocity[n]=V.ProjectOnPlane(destination.Value-lip,V.up)/flight;
            }
        }
    }
    void Fall(){
        float dt=Time.deltaTime;
        for(int i=0;i<clods.Length;i++){
            var t=clods[i];if(!t||!t.gameObject.activeSelf)continue;
            speedY[i]+=9.81f*dt;
            t.position+=(clodVelocity[i]-V.up*speedY[i])*dt;
            if(t.position.y<=landing[i])t.gameObject.SetActive(false);
        }
    }
    Transform Heap(Transform parent,V local,V size){
        var heap=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        heap.name="Loose soil";
        heap.GetComponent<Collider>().enabled=false;
        heap.GetComponent<Renderer>().sharedMaterial=earthMaterial;
        heap.transform.SetParent(parent,false);
        heap.transform.localPosition=local;
        heap.transform.localScale=size;
        return heap.transform;
    }
    void FillBeds(){
        for(int k=0;k<2;k++){
            float fraction=Clamp01(Y.bedSoil[k]/BedCapacity);
            var t=bedLoads[k];
            TintMix(t,Y.aggregate[k]);
            t.gameObject.SetActive(fraction>.0001f);
            t.localScale=new V(1.85f,.15f+fraction*.92f,2.84f);
            t.localPosition=new V(0,1.48f+fraction*.36f,0);
        }
    }
    void EnsureEarth(){
        if(earthOwner==Y&&earthworks)return;
        if(earthworks){earthworks.SetActive(false);Destroy(earthworks);}
        if(dirtMesh)Destroy(dirtMesh);
        earthOwner=Y;
        earthworks=new GameObject("West Works earthmoving yard");
        earthworks.transform.SetParent(transform,false);
        if(!earthMaterial)earthMaterial=new Material(Mat.Lit(new Color(.37f,.195f,.083f),.08f));
        if(Y.bedSoil==null||Y.bedSoil.Length!=2)Y.bedSoil=new float[2];
        if(Y.aggregate==null||Y.aggregate.Length!=2)Y.aggregate=new int[2];
        RestoreFleet();
        for(int k=0;k<2;k++){
            var truck=trucks[k]=YardFleet.Create(SiteTruck(k),earthworks.transform);
            truck.transform.position=Y.truckPosition[k];
            truck.transform.rotation=Quaternion.Euler(0,Y.truckYaw[k],0);
            var box=truck.gameObject.AddComponent<BoxCollider>();
            box.center=V.up*.96f;box.size=new V(2.26f,1.92f,6.54f);
            bedLoads[k]=Heap(earthworks.transform,V.zero,V.one);
            bedLoads[k].SetParent(new GameObject("Truck "+(k+1)+" payload").transform,false);
            AttachPayload(k,truck.tippingBed);
        }
        FillBeds();
        var soil=new GameObject("Excavatable stockpile");
        soil.transform.SetParent(earthworks.transform,false);soil.transform.position=Pit+V.up*.012f;
        dirtMesh=new Mesh{name="West Works soil"};dirtMesh.MarkDynamic();
        soil.AddComponent<MeshFilter>().sharedMesh=dirtMesh;
        soil.AddComponent<MeshRenderer>().sharedMaterial=earthMaterial;
        soilCollider=soil.AddComponent<MeshCollider>();
        soilVertices=new V[NX*NZ];var faces=new int[(NX-1)*(NZ-1)*6];
        bool fresh=Y.soil==null||Y.soil.Length!=soilVertices.Length;
        if(fresh)Y.soil=new float[soilVertices.Length];
        int index=0;
        for(int z=0;z<NZ;z++)for(int x=0;x<NX;x++){
            int i=z*NX+x;
            float u=(x-NX/2)*Cell,v=(z-NZ/2)*Cell;
            if(fresh)Y.soil[i]=Max(0,2.65f-Sqrt(u*u*.69f+v*v)*(.62f+.03f*Sin(x*2+z)));
            soilVertices[i]=new V(u,Y.soil[i],v);
            if(x==NX-1||z==NZ-1)continue;
            foreach(int n in new[]{i,i+NX,i+1,i+1,i+NX,i+NX+1})faces[index++]=n;
        }
        dirtMesh.vertices=soilVertices;dirtMesh.triangles=faces;BakeSoil();RestoreGround();
    }
    void BakeSoil(){
        dirtMesh.vertices=soilVertices;dirtMesh.RecalculateNormals();dirtMesh.RecalculateBounds();
        soilCollider.sharedMesh=null;soilCollider.sharedMesh=dirtMesh;
        nextBake=Time.time+.1f;
    }
    bool dirtySoil;
    float ShiftSoil(V lip,float request,float radius,bool digging){
        if(!digging){
            float filled=ShapeLand(lip,request,radius,false);
            if(filled>0)return filled;
        }
        float loose=MoveLoose(lip,request,radius,digging);
        if(!digging||loose>0)return loose;
        return ShapeLand(lip,request,radius,true);
    }
    float MoveLoose(V lip,float request,float radius,bool digging){
        V p=lip-Pit;
        int cx=RoundToInt(p.x/Cell)+NX/2,cz=RoundToInt(p.z/Cell)+NZ/2;
        if(cx<2||cz<2||cx>=NX-2||cz>=NZ-2)return LooseSoil(lip,request,digging);
        float Weight(int i){
            V d=soilVertices[i]-p;
            float falloff=Max(0,1-(d.x*d.x+d.z*d.z)/(radius*radius));
            return digging?falloff*Max(0,d.y+.15f)*Clamp01(Y.soil[i]*10):falloff;
        }
        int range=CeilToInt(radius/Cell);
        float total=0,moved=0;
        for(int pass=0;pass<2;pass++)
        for(int z=Max(1,cz-range);z<=Min(NZ-2,cz+range);z++)
        for(int x=Max(1,cx-range);x<=Min(NX-2,cx+range);x++){
            int i=z*NX+x;
            float w=Weight(i);
            if(pass==0){total+=w;continue;}
            if(w<=0||total<=0)continue;
            float amount=request*w/total;
            if(digging)amount=Min(amount,Min(Y.soil[i],Max(0,soilVertices[i].y-p.y+.15f))*Area);
            Y.soil[i]+=amount*(digging?-1:1)/Area;soilVertices[i].y+=digging?-amount/Area:amount/Area;moved+=amount;
        }
        if(moved>0)dirtySoil=true;
        return moved;
    }
    int OverBed(V lip){
        for(int i=0;i<2;i++){
            V d=bedLoads[i].parent.InverseTransformPoint(lip);
            if(Abs(d.x)<1.01f&&Abs(d.z)<1.5f)return i;
        }
        return -1;
    }
    void DirtMessage(string text){soilHint=text;hintEnd=Time.time+1.2f;}
    void Transfer(V lip,float delta,float angle,float cap,ref float load){
        if(Abs(delta)<.0001f)return;
        int k=OverBed(lip);
        if(delta>0){
            if(load>=cap||k>=0)return;
            float cut=ShiftSoil(lip,Min(cap-load,cap*delta/24f),cap>.4f?1.06f:.68f,true);
            load+=cut;
            if(cut>0)DirtMessage("Digging");
            else DirtMessage("Lower the cutting edge to the ground");
        }else if(angle< -12&&load>.00001f){
            float amount=Min(load,-delta*cap/18f);
            if(k>=0){
                if(bedLoads[k].parent.InverseTransformPoint(lip).y<2.04f){DirtMessage("Lift above the truck rails");return;}
                if(Y.aggregate[k]!=0){DirtMessage("Empty purchased material first");return;}
                amount=Min(amount,Max(0,BedCapacity-Y.bedSoil[k]));
                Y.bedSoil[k]+=amount;FillBeds();
                DirtMessage(Y.bedSoil[k]>=2.999f?"Full   F at cab to drive or ENTER to sell":"Loading truck "+(k+1));
            }else{
                amount=ShiftSoil(lip,amount,.86f,false);
                DirtMessage(amount>0?"Dropped on ground":"Move over solid ground");
            }
            if(amount>0)Pour(lip,amount,k);
            load=Max(0,load-amount);
        }
    }
    internal void FitPlant(HydraulicRig rig,int kind){
        if(kind==0)return;
        bool loader=kind==2;
        if(!loader){
            foreach(var mesh in rig.Tool.GetComponentsInChildren<MeshRenderer>())mesh.enabled=false;
        }
        float width=loader?2.65f:kind==3?3.6f:2.9f;
        var blade=RigNode(ProjectCar.Machines[kind],rig.Tool);
        blade.position=rig.Lip(false);
        blade.localRotation=Quaternion.Euler(0,kind==3||kind==7?22:0,0);
        Piece(blade,new V(0,.06f,0),new V(width,.12f,.22f),0x43494b);
        if(kind==7){
            Piece(blade,new V(0,.43f,-.08f),new V(3.35f,.86f,.18f),0xc53f22);
            foreach(int side in new[]{-1,1})
                Piece(blade,new V(side*1.6f,.76f,0),new V(.055f,1.5f,.055f),0xffca33);
            return;
        }
        if(kind==5||kind==6){
            bool crane=kind==5;
            if(crane){
                Piece(blade,new V(0,1.2f,0),new V(.27f,2.4f,.3f),0xf2a32a);
                Piece(blade,new V(0,2.38f,1),new V(.28f,.28f,2.4f),0xf2a32a);
                Piece(blade,new V(0,1.45f,2),new V(.042f,1.86f,.042f),0x262728);
                Piece(blade,new V(0,.52f,2),new V(.24f,.26f,.19f),0xc94724);
            }else{
                for(int side=-1;side<=1;side+=2){
                    Piece(blade,new V(side*.49f,.85f,0),new V(.14f,1.7f,.14f),0x25282c);
                    Piece(blade,new V(side*.49f,0,.8f),new V(.14f,.09f,1.7f),0x393d42);
                }
            }
            rig.implementLoad=MakeLiftLoad(blade,kind);
            rig.implementLoad.localPosition=V.forward*(crane?2:.85f);
            rig.implementLoad.gameObject.SetActive(rig.machine.lifted);
            return;
        }
        if(kind==4){
            for(int side=-1;side<=1;side+=2){
                Piece(blade,new V(0,.37f,.46f+side*.38f),new V(.45f,.75f,.14f),0xf69622);
                Piece(blade,new V(0,.69f,.46f+side*.28f),new V(.43f,.15f,.27f),0x393e43);
            }
            rig.implementLoad=Piece(blade,new V(0,.39f,.46f),new V(3.8f,.43f,.43f),0x714325).transform;
            rig.implementLoad.gameObject.SetActive(rig.machine.timber);
            return;
        }
        if(loader){
            foreach(int side in new[]{-1,1})Piece(blade,new V(side*1.28f,.35f,-.43f),new V(.1f,.72f,.96f),0xe9a123);
            Piece(blade,new V(0,.4f,-.9f),new V(width,.8f,.11f),0xdf9018);
        }else Piece(blade,new V(0,.41f,-.09f),new V(width,.72f,.15f),0xd99721);
    }
    void PushBlade(V tip,int kind){
        if(Car.SpeedKmh<.6f||V.Dot(Car.Body.velocity,Car.transform.forward)<=0)return;
        var forward=Car.transform.forward;
        var right=Car.transform.right;
        bool grade=kind==3;
        float moved=ShiftSoil(tip,Min(Time.deltaTime,.1f)*(grade?.28f:.85f),grade?1.7f:1.35f,true);
        if(moved<=0)return;
        V target=tip+(grade?right*2.2f:forward*2.1f);
        float placed=ShiftSoil(target,moved,grade?1.4f:.95f,false);
        if(placed<moved)ShiftSoil(tip,moved-placed,1.35f,false);
        DirtMessage(grade?"Grading to right shoulder":"Pushing earth");
    }
    Transform roadMat;
    void BuildRoadSite(Transform root){
        V p=YardEconomy.RoadSite;p.y=WorldBuilder.Grade(p.x,p.z);
        Sign(p+V.right*4,"ACCESS ROAD");
        for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2)
            Piece(root,p+new V(3*s,.36f,5*t),new V(.21f,.72f,.21f),0xf49319);
        roadMat=RigNode("Construction layers",root);roadMat.position=p;
        Piece(roadMat,new V(0,.04f,0),new V(5.8f,.08f,10),0x98948f);
        Piece(roadMat,new V(0,.091f,0),new V(5.8f,.04f,10),0x313338);
        UpdateRoadMat();
    }
    void UpdateRoadMat(){
        if(!roadMat)return;
        for(int i=0;i<2;i++){
            Transform layer=roadMat.GetChild(i);
            float fraction=Clamp01(Y.roadLayer+Y.paving/3-i);
            layer.gameObject.SetActive(fraction>0);
            layer.localScale=new V(5.8f,i==0?.08f:.04f,10*fraction);
            layer.localPosition=new V(0,i==0?.04f:.091f,5*(fraction-1));
        }
    }
    readonly Transform[] stakes=new Transform[9];
    int readyPads;
    float nextSurvey;
    void BuildFootings(Transform root){
        Sign(new V(-173,WorldBuilder.Grade(-173,56),56),"FOUNDATION");
        for(int i=0;i<9;i++){
            float x=-180+i%3*2,z=54+i/3*2;
            stakes[i]=Piece(root,new V(x,WorldBuilder.Grade(x,z)+.32f,z),new V(.12f,.64f,.12f),0xe48e24).transform;
        }
    }
    void SurveyFootings(){
        if(!stakes[0]||Time.time<nextSurvey)return;
        nextSurvey=Time.time+.45f;
        readyPads=0;
        for(int i=0;i<9;i++){
            var p=stakes[i].position;
            int x=RoundToInt((p.x+300)/Cell),z=RoundToInt((p.z+260)/Cell);
            bool ready=true;
            for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++){
                float depth=Depth(x+u,z+v);
                if(depth<.25f||depth>.85f)ready=false;
            }
            if(ready)readyPads++;
            stakes[i].gameObject.SetActive(!ready&&!Y.footingsPaid);
        }
        if(Y.InspectFootings(Data,readyPads))UI.ShowToast("Foundation inspected +$950",4);
        if(!Y.footingsPaid&&driving&&Car&&GameBalance.FlatDistance(Car.transform.position,stakes[4].position)<14)
            DirtMessage("Footings "+readyPads+"/9  Cut 25-85 cm per stake");
    }
    Transform markedTree,heldTimber;
    void BuildWoodlot(Transform root){
        var p=new V(-116,WorldBuilder.Grade(-116,74),74);
        markedTree=RigNode("Marked pine",root);markedTree.position=p;
        Piece(markedTree,V.up*2,new V(.45f,4,.45f),0x714325);
        Piece(markedTree,V.up,new V(.47f,.15f,.47f),0xfb701e);
        for(int i=0;i<3;i++)Piece(markedTree,V.up*(3+i),new V(2.7f-i*.7f,1.5f,2.7f-i*.7f),0x335739).transform.localRotation=Quaternion.Euler(0,30*i,0);
        Sign(p+V.right*3,"MARKED TIMBER");
        p=new V(-134,WorldBuilder.Grade(-134,74),74);
        Sign(p+V.left*3,"LOG DECK");
        for(int j=-1;j<=1;j+=2)Piece(root,p+V.right*j,new V(.22f,.24f,4),0x835632);
    }
    void Forestry(ProjectCar unit,V tip){
        heldTimber.gameObject.SetActive(unit.timber);
        if(Y.logStamp==Y.day+1){DirtMessage("Logging complete");return;}
        DirtMessage(unit.timber?"Log deck (-134,74) / lower and tap 4":"Marked pine (-116,74) / lower and tap 6");
        if(GameKeys.Down(unit.timber?KeyCode.Keypad4:KeyCode.Keypad6)&&Y.TimberJob(Data,unit,tip)){
            heldTimber.gameObject.SetActive(unit.timber);
            UI.ShowToast(unit.timber?"Trunk secured. Lift with 8.":"Timber delivered +$650",3);
        }
    }
    readonly Transform[] stockLoads=new Transform[2];
    Transform MakeLiftLoad(Transform root,int kind){
        var load=RigNode(kind==5?"Steel beam":"Parts pallet",root);
        if(kind==5){
            Piece(load,V.up*.26f,new V(4,.42f,.09f),0x565f66);
            foreach(float h in new[]{.06f,.46f})Piece(load,V.up*h,new V(4,.08f,.43f),0x717a81);
        }else{
            Piece(load,V.up*.13f,new V(1.55f,.18f,1.27f),0xbd8340);
            Piece(load,V.up*.65f,new V(1.4f,.86f,1.17f),0x92856b);
            for(int i=-1;i<=1;i+=2)Piece(load,new V(.45f*i,.65f,0),new V(.07f,.87f,1.2f),0x2e3e40);
        }
        return load;
    }
    void BuildLiftJobs(Transform root){
        for(int k=5;k<=6;k++){
            int z=k==5?52:36;
            var load=stockLoads[k-5]=MakeLiftLoad(root,k);
            load.position=YardEconomy.WorkPoint(-116,z);
            Sign(load.position+V.right*3,k==5?"BEAM":"PALLET");
            V pad=YardEconomy.WorkPoint(-134,z);
            Sign(pad+V.left*3,"UNLOAD");
            Piece(root,pad+V.up*.03f,new V(4.7f,.06f,3),0xf4ae30);
        }
    }
    void LiftJob(ProjectCar unit,HydraulicRig rig){
        if(unit.plant==6&&!unit.lifted&&PalletRoute(unit,rig))return;
        if(Y.LiftPaid(unit.plant)){DirtMessage("Lift paid / return tomorrow");return;}
        V hook=rig.implementLoad.position;
        DirtMessage((unit.lifted?"4 unload at -134,":"6 hook at -116,")+(unit.plant==5?"52":"36")+" / lower first");
        if(GameKeys.Down(unit.lifted?KeyCode.Keypad4:KeyCode.Keypad6)&&Y.RigLoad(Data,unit,hook)){
            rig.implementLoad.gameObject.SetActive(unit.lifted);
            UI.ShowToast(unit.lifted?"Load secured / lift with 8":unit.plant==5?"Beam +$800":"Pallet +$500",3);
        }
    }
    readonly Transform[] drifts=new Transform[12],banks=new Transform[12];
    void BuildPlowRoute(Transform root){
        Sign(new V(-210,0,6),"PLOW START");
        Sign(new V(-174,0,6),"PLOW END");
        for(int i=0;i<12;i++){
            drifts[i]=Piece(root,new V(-208.5f+3*i,.1f,2),new V(3,.16f,3.3f),0xe7f2ff).transform;
            banks[i]=Piece(root,new V(-208.5f+3*i,.2f,5.4f),new V(3,.45f,1),0xd3dfed).transform;
            banks[i].localRotation=Quaternion.Euler(20,0,0);
        }
        SnowRoute();
    }
    void SnowRoute(){
        if(!drifts[0])return;
        bool open=Y.Season==3&&Y.snow>=.1f;
        for(int i=0;i<12;i++){
            bool cleared=(Y.plowMask&(1<<i))!=0;
            drifts[i].gameObject.SetActive(open&&!cleared);
            banks[i].gameObject.SetActive(open&&cleared);
        }
    }
    void DrivePlow(V tip){
        if(Y.Season!=3||Y.snow<.1f){DirtMessage("Requires winter and 3 cm of snow");return;}
        if(Y.Plow(Data,tip,V.Dot(Car.Body.velocity,Car.transform.forward))&&Y.plowMask==4095)
            UI.ShowToast("West road cleared +$750",4);
        DirtMessage("West road (-210,2) to (-174,2)  "+Y.ClearedLanes+"/12");
    }
    bool PalletRoute(ProjectCar unit,HydraulicRig rig){
        var tip=rig.implementLoad.position;
        var load=Y.ForkCargo;
        if(load!=null){
            if(load.visual)load.visual.SetPositionAndRotation(tip,rig.Tool.rotation);
            tip.y=WorldBuilder.Grade(tip.x,tip.z);
            load.ground=tip;
            DirtMessage("Parts pallet / 2 lower then 4 release");
            if(GameKeys.Down(KeyCode.Keypad4)&&rig.implementLoad.position.y<tip.y+.9f){
                load.SetDown(tip);UpdateShipment(load.OnBench?"Pallet delivered":"Pallet unloaded");
            }
            return true;
        }
        if(!GameKeys.Down(KeyCode.Keypad6))return false;
        foreach(var package in Y.Freight)if(Y.LoadPallet(unit,package,tip)){
            UpdateShipment("Parts pallet secured / lift with 8");return true;
        }
        return false;
    }
    void EarthTick(){
        if(Data==null||Y==null)return;
        Soak(Time.deltaTime);
        if(Car&&driving){
            float kg=0;V load=V.zero;
            if(haul>=0&&Y.bedSoil!=null){
                int mix=Y.aggregate[haul];
                kg=Y.bedSoil[haul]*(mix==4?2350:mix==3?2200:mix==1?1650:mix==2?1550:1450);
                load=new V(0,1.4f+Sin(bedAngle*Deg2Rad),-1.2f);
            }else if(rollingWreck&&Y.rollbackCargo>0){
                kg=wreckMass;
                load=Car.transform.InverseTransformPoint(rollingWreck.position)+V.up*.6f;
            }else if(Y.TruckCargo!=null){
                kg=Y.TruckCargo.part==4?230:32;load=new V(0,1.2f,-Spec.length*.29f);
            }else if(Y.Active!=null&&(Y.Active.lifted||Y.Active.timber||Y.ForkCargo!=null)){
                kg=Y.Active.timber?380:Y.Active.plant==5?480:210;
                load=workingRig&&workingRig.implementLoad?Car.transform.InverseTransformPoint(workingRig.implementLoad.position):V.forward*2;
            }
            Car.Weigh(kg,load);
        }
        if(earthworks)earthworks.SetActive(Y.heavyYard);
        if(!earthMaterial)earthMaterial=new Material(Mat.Lit(new Color(.37f,.195f,.083f),.08f));
        if(!Y.heavyYard){
            RestoreGround();TireTracks(Time.deltaTime);
            if(Time.time>=nextTerrain)FlushGround();
            return;
        }
        if(payload!=null&&payload.rented&&!Y.garage.Contains(payload)&&trailerBody){
            ReleaseCargo();UI.ShowToast("Dealer collected rental at midnight.",4);
        }
        for(int k=5;k<=6;k++){
            var load=stockLoads[k-5];
            if(!load)continue;
            bool paid=Y.LiftPaid(k);
            load.gameObject.SetActive(!Y.garage.Exists(u=>u.plant==k&&u.lifted));
            load.position=YardEconomy.WorkPoint(paid?-134:-116,k==5?52:36);
        }
        SnowRoute();
        if(markedTree)markedTree.gameObject.SetActive(Y.logStamp!=Y.day+1&&!Y.garage.Exists(unit=>unit.timber));
        var forkLoad=Y.ForkCargo;
        if(forkLoad!=null&&Y.Active?.uid!=forkLoad.carrier){
            forkLoad.SetDown(forkLoad.ground);
            if(yardObjects)UpdateShipment("Pallet left at last forklift position");
        }
        EnsureEarth();SurveyFootings();Fall();TireTracks(Time.deltaTime);
        if(Time.time>=nextTerrain)FlushGround();
        if(dirtySoil&&Time.time>=nextBake){BakeSoil();dirtySoil=false;}
        if(haul>=0){
            float up=GameKeys.Held(KeyCode.PageUp)||GameKeys.Held(KeyCode.Keypad8)?1:0;
            float down=GameKeys.Held(KeyCode.PageDown)||GameKeys.Held(KeyCode.Keypad2)?1:0;
            HaulControls(up-down,Time.deltaTime);
            return;
        }
        if(!driving||!Car||Y.Active==null)return;
        var rig=workingRig&&workingRig.transform.IsChildOf(Car.transform)&&workingRig.gameObject.activeInHierarchy?workingRig:Car.GetComponentInChildren<HydraulicRig>();
        if(!rig||!rig.IsDigger)return;
        if(workingRig!=rig){
            workingRig=rig;
            heldTimber=rig.implementLoad;
            scoopLoad=Heap(rig.Tool,rig.Payload(false),V.zero);
            if(rig.Rear)hoeLoad=Heap(rig.Rear,rig.Payload(true),V.zero);
        }
        var c=Y.Active;
        if(!c.HydraulicsLive){
            rig.stroke=rig.rearStroke=0;
            DirtMessage(c.HoseFailed?"Hose burst / park and replace in Business":"Reconnect hydraulic lines in Service");
            return;
        }
        float cap=c.ScoopCapacity;
        V tip=rig.Lip(false);
        if(c.plant==7)DrivePlow(tip);
        else if(c.plant==5||c.plant==6)LiftJob(c,rig);
        else if(c.plant==4)Forestry(c,tip);
        else if(c.plant==1||c.plant==3)PushBlade(tip,c.plant);
        else Transfer(tip,rig.stroke,rig.Angle(false),cap,ref c.frontSoil);
        scoopLoad.localScale=rig.LoadSize(false)*Pow(Clamp01(c.frontSoil/cap),.33333f);
        if(rig.Rear){
            float rearCap=Capacity(c.model,true);
            Transfer(rig.Lip(true),rig.rearStroke,rig.Angle(true),rearCap,ref c.rearSoil);
            hoeLoad.localScale=rig.LoadSize(true)*Pow(Clamp01(c.rearSoil/rearCap),.33333f);
        }
        rig.stroke=rig.rearStroke=0;
        if((GameKeys.Down(KeyCode.Return)||GameKeys.Down(KeyCode.KeypadEnter))&&V.Distance(Car.transform.position,Pit)<22)SendTruck();
    }
    void SendTruck(){
        for(int k=0;k<2;k++)if(Y.aggregate[k]==0&&Y.bedSoil[k]>=2.999f&&V.Distance(trucks[k].transform.position,Pit)<22){
            Y.bedSoil[k]=0;Data.money+=150;FillBeds();DirtMessage("Truck dispatched   +$150");return;
        }
    }
    static float FillDistance(V position){
        V offset=position-Pit;offset.y=0;return offset.magnitude;
    }
    void SoilHud(){
        if(haul>=0){
            float metres=FillDistance(Car.transform.TransformPoint(new V(0,0,-4.55f)));
            string ticket=Y.soilPaidDay==Y.day?"Daily fill paid   +$350":
                "Fill $350   "+Y.contractSoil.ToString("0.00")+" / 3 m3   |   "+FloorToInt(metres)+" / 50 m from pit";
            GUI.Box(new Rect(16,Screen.height*.39f+68,345,28),ticket);
            string tip=bedAngle>20?"Unloading   /   Page Down to lower":"Hold Page Up to tip   /   Page Down to lower";
            if(Time.time<hintEnd)tip=soilHint;
            GUI.Box(new Rect(16,Screen.height*.39f,345,65),TruckName(haul)+" "+YardEconomy.Mix[Y.aggregate[haul]]+" "+Y.bedSoil[haul].ToString("0.00")+" / 3 m\u00b3    "+RoundToInt(bedAngle)+" deg\n"+tip+"\nF   Park and exit");
            return;
        }
        if(!workingRig||!workingRig.gameObject.activeInHierarchy||!driving||!Car||!workingRig.transform.IsChildOf(Car.transform)||Y.Active==null||!Y.heavyYard)return;
        var c=Y.Active;var r=workingRig;
        float distance=V.Distance(Car.transform.position,Pit);
        if(distance<24||OverBed(r.Lip(false))>=0||(r.Rear&&OverBed(r.Lip(true))>=0)){
            void Mark(V point,string caption){
                V pos=camComponent.WorldToScreenPoint(point);
                if(pos.z>0)GUI.Box(new Rect(pos.x-48,Screen.height-pos.y-14,96,24),caption);
            }
            for(int i=0;i<2;i++)Mark(bedLoads[i].parent.position+V.up*2.22f,(i==0?"GOLD  ":"TEAL  ")+RoundToInt(100*Y.bedSoil[i]/BedCapacity)+"%");
        }
        V edge=r.Lip(false);
        if(r.Rear&&r.Lip(true).y<edge.y)edge=r.Lip(true);
        float depth=Depth(RoundToInt((edge.x+300)/Cell),RoundToInt((edge.z+260)/Cell));
        string line=distance>22?(depth<0?"Raised soil  ":"Ground cut  ")+Abs(depth).ToString("0.00")+" m     Yard  "+RoundToInt(distance)+" m":
            "Gold  "+Y.bedSoil[0].ToString("0.00")+" / 3     Teal  "+Y.bedSoil[1].ToString("0.00")+" / 3 m\u00b3";
        string guide="6 curl / 4 tip     8 raise / 2 lower";
        if(c.plant==7)guide="2 lower / 8 raise / drive along centre";
        if(c.plant==5||c.plant==6)guide="6 attach / 8 lift / 2 lower / 4 release";
        if(c.plant==4)guide="6 cut / 8 lift / 2 lower / 4 unload";
        if(c.hoseWear>.8f)guide="Hydraulic hose "+RoundToInt(c.hoseWear*100)+"% worn";
        if(r.Rear)guide+="     Rear 5 / 0";
        if(c.plant==1||c.plant==3)guide="2 lower / 8 raise    Drive forward to grade";
        string status="Bucket  "+c.frontSoil.ToString("0.00")+" / "+c.ScoopCapacity.ToString("0.00")+" m\u00b3";
        if(c.plant>0&&c.plant!=2)status=c.Name+" / hose "+RoundToInt(100*(1-c.hoseWear))+"%";
        if(r.Rear)status+="     Rear  "+c.rearSoil.ToString("0.00")+" / 0.25";
        int k=OverBed(r.Lip(false));if(k<0&&r.Rear)k=OverBed(r.Lip(true));
        string action=k>=0?"Over "+(k==0?"gold":"teal")+" bed   Raise above rails and tip":"Curl into dirt, lift and tip over a bed";
        if(k<0&&depth>0)action="Tip into the cut to backfill";
        if(r.Rear&&c.rearSoil>0)action="Rear   Hold 9 + 3 to lift, then 0 to empty";
        if(distance<22&&(Y.bedSoil[0]>=2.999f||Y.bedSoil[1]>=2.999f))action="F at cab to drive   /   ENTER sell for $150";
        if(c.plant==1||c.plant==3)action=c.plant==1?"Push earth ahead":"Cast earth to the right";
        GUI.Box(new Rect(16,Screen.height*.39f,342,88),line+"\n"+status+"\n"+guide+"\n"+(Time.time<hintEnd?soilHint:action));
    }
 }
}
