using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using JunkyardGarage;

[InitializeOnLoad]
public static class StripComparisonCheck {
    const string Key="JG.StripCheck";
    static StripComparisonCheck(){EditorApplication.playModeStateChanged+=Check;}
    public static void Run(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Require(bool ok,string name){if(!ok)throw new System.Exception(name);}
    static void CareerChecks(){
        if(!Application.isBatchMode)throw new System.Exception("Isolated batch save required");
        var game=GameManager.Instance;
        Require(game!=null,"Game bootstrap");
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        object Call(string name,params object[] args)=>typeof(GameManager).GetMethod(name,flags).Invoke(game,args);
        void Set(string name,object v)=>typeof(GameManager).GetField(name,flags).SetValue(game,v);
        game.StartNewGame();
        var yard=game.Data.yard;
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            float delivery10=sim10.FuelStep(.02f,2500,1,18,0);
            Require(delivery10>.99f&&sim10.returnRate>0&&Mathf.Abs(sim10.fuelUsed-.02f*sim10.injectedRate)<.00001f,"Regulated feed and return balance");
            sim10.ToggleLine(1);
            Require(sim10.FuelStep(.02f,3000,1,18,0)==0&&sim10.feedRate==0,"Relay cut");
            sim10.ToggleLine(1);sim10.filterClog=1;
            for(int i=0;i<100;i++)delivery10=sim10.FuelStep(.02f,4500,1,25,0);
            Require(delivery10<.4f,"Restricted supply");
            sim10.FuelRepair(1);
            for(int i=0;i<70;i++)delivery10=sim10.FuelStep(.02f,2000,.25f,10,0);
            Require(delivery10>.95f,"Pressure recovery");
            sim10.fuelUsed=sim10.Tank-.5f;sim10.FuelStep(.02f,3000,1,20,20);
            Require(sim10.feedRate==0,"Low tank pickup starvation");
            sim10.lineLeak=.5f;var reload10=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sim10));
            Require(reload10.lineLeak==.5f&&reload10.railBar>0,"Fuel save");
            reload10.fuelUsed=reload10.Tank;
            Require(reload10.FuelStep(.02f,3000,1,20,0)==0,"Dry system");
            Debug.Log("PASS Phase 10 fuel delivery");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            sim10.StrikeCorner(new Vector3(-1,0,1),20);
            sim10.StrikeCorner(new Vector3(1,0,-1),11);
            Require(sim10.CornerBill(0)==285&&sim10.ArmBias(0)==5&&sim10.CornerDamping(3)<1&&sim10.CornerSpring(3)==1,"Independent corner failures");
            sim10.RestoreCorner(0);Require(sim10.CornerBill(0)==0&&sim10.CornerBill(3)==70,"Repair one corner");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            var mass10=VehicleController.Balance(1000,Vector3.zero,500,new Vector3(0,1.5f,-1.5f));
            Require(Mathf.Abs(mass10.z+.5f)<.001f&&Mathf.Abs(mass10.y-.5f)<.001f,"Loaded rear axle and raised center");
            Require(VehicleController.Balance(1000,Vector3.zero,0,Vector3.left)==Vector3.zero,"Unloaded balance");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            sim10.cage=1;sim10.tubeStage=2;
            sim10.StressCycle(.6f);
            var stress10=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sim10));
            stress10.StressCycle(.5f);
            Require(stress10.brokenJoints==1&&stress10.cage==0&&stress10.tubeStage==2,"Saved fatigue and cage failure");
            stress10.StressCycle(1);Require(stress10.tubeStage==1&&stress10.metalStress>0,"Chassis failure");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            float newLimit10=sim10.ClutchLimit;
            sim10.AccrueWear(6000,1,1,.5f,1);
            var savedWear10=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sim10));
            Require(savedWear10.ClutchLimit<newLimit10&&savedWear10.padWear>.3f&&savedWear10.treadWear>.1f,"Wear retained");
            Require(savedWear10.Renew(2)&&!savedWear10.Renew(2)&&savedWear10.ClutchLimit==newLimit10&&savedWear10.odometerKm>5.99f,"Selective repair");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            var fleet10=YardFleet.Create(sim10,game.transform);
            var tire10=fleet10.wheels[0].GetComponent<MeshFilter>().sharedMesh;
            tire10.RecalculateBounds();float base10=tire10.bounds.min.y;
            fleet10.FlexTire(0,Vector3.up,6000,.1f);
            Require(tire10.bounds.min.y>base10+.005f,"Tire contact compression "+base10+" -> "+tire10.bounds.min.y+" vertices "+tire10.vertexCount);
            fleet10.FlexTire(0,Vector3.up,0,.1f);
            Require(Mathf.Abs(tire10.bounds.min.y-base10)<.001f,"Tire unload");
            UnityEngine.Object.Destroy(fleet10.gameObject);
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            sim10.ToggleLine(1);sim10.ToggleLine(2);
            Require(!sim10.IgnitionLive&&!sim10.Connected(2)&&sim10.Connected(3),"Independent circuits");
            sim10.ToggleLine(1);Require(sim10.IgnitionLive,"Reconnect pump");
            sim10.model=16;sim10.ToggleLine(6);
            Require(!sim10.HydraulicsLive&&sim10.Connected(5),"Hydraulic return");
            sim10.ToggleLine(6);Require(sim10.HydraulicsLive,"Hydraulic continuity");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            sim10.MountShock(new Vector3(-1,0,1),24);
            Require(sim10.LooseMount&&sim10.rightMount==0&&sim10.boxMount==0&&sim10.MountDrive<1,"Independent engine mounts");
            Require(ProjectCar.Bushing(.02f,0,1)<ProjectCar.Bushing(.02f,0,0)&&ProjectCar.Bushing(-.02f,0,0)<0,"Restoring force");
            sim10.MountShock(Vector3.back,24);Require(sim10.MountDrive<.5f,"Gearbox mount damage");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            sim10.ImpactDamage(Vector3.forward,Vector3.back,25,1);
            Require(sim10.ImpactBill==0,"Glancing contact");
            sim10.ImpactDamage(Vector3.forward,Vector3.back,19,19);
            sim10.ImpactDamage(Vector3.left,Vector3.right,11,11);
            Require(sim10.CrashPower<.4f&&sim10.crushSide<0&&sim10.crushRear==0&&sim10.ImpactBill>300,"Directional crash loss");
        }
        {
            var sim10=new ProjectCar{model=0,uid=99};
            var yard10=new YardEconomy{day=1,slots=2};
            yard10.garage.Add(sim10);
            var funds10=new SaveData{money=10000};
            var shell10=YardFleet.Create(sim10,game.transform);
            var mesh10=shell10.GetComponent<MeshFilter>().sharedMesh;
            Vector3 point10=mesh10.vertices[0];
            shell10.Crush(point10,Vector3.back,12);
            for(int i10=0;i10<50;i10++)shell10.Flex(.02f);
            Require(mesh10.vertices[0].z<point10.z-.1f,"Permanent crush");
            var clone10=YardFleet.Create(JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sim10)),game.transform);
            Require(Vector3.Distance(mesh10.vertices[0],clone10.GetComponent<MeshFilter>().sharedMesh.vertices[0])<.001f,"Persistent shape");
            UnityEngine.Object.Destroy(shell10.gameObject);UnityEngine.Object.Destroy(clone10.gameObject);
        }
        {
            var profile9=new YardEconomy{day=1,slots=2};
            var bank9=new SaveData{money=20000};
            Require(!profile9.PersonalPay(bank9,1)&&!profile9.TransferCash(bank9,-2,true),"No personal overdraft");
            Require(profile9.TransferCash(bank9,500,true)&&profile9.personalCash==500&&bank9.money==19500,"Draw funds");
            Require(profile9.Enroll(bank9,0)&&bank9.money==19500&&profile9.personalCash==380,"Personal tuition");
            Require(!profile9.TransferCash(bank9,381,false)&&profile9.TransferCash(bank9,100,false)&&bank9.money==19600,"Deposit guard");
            var loaded9=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(profile9));
            Require(loaded9.personalCash==280&&loaded9.enrolled==1&&loaded9.inbox.Count==2,"Account persistence");
            Debug.Log("PASS Phase 9 player life");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            profile9.AwakeHours(24);Require(profile9.hunger==0&&profile9.PaceFactor==1,"Optional needs default");
            profile9.needsEnabled=true;profile9.AwakeHours(24);
            Require(profile9.PaceFactor<.6f&&profile9.Meal(bank9)&&profile9.hunger==40,"Hunger and meal");
            profile9.Slept(8);Require(profile9.fatigue==0&&profile9.PaceFactor==1&&profile9.personalCash==19992,"Sleep recovery");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            Require(profile9.Dress(bank9,1)&&profile9.Dress(bank9,0)&&profile9.Dress(bank9,1)&&profile9.personalCash==19955,"Jacket purchase once");
            Require(profile9.Dress(bank9,3)&&profile9.visor&&profile9.Dress(bank9,3)&&!profile9.visor&&profile9.personalCash==19860,"Visor toggle");
            var skin9=game.Player.GetComponentInChildren<SkinnedMeshRenderer>(true);
            game.Player.WearJacket(2);
            Require(skin9&&System.Array.Exists(skin9.sharedMesh.colors32,v=>v.r==245&&v.g==213&&v.b==43),"Visible jacket");
            game.Player.WearJacket(0);
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            Require(profile9.Enroll(bank9,1)&&!profile9.Enroll(bank9,1),"One tuition fee");
            for(int i9=0;i9<4;i9++){
                var training9=new ProjectCar{model=0};training9.issues.Add(6);training9.issues.Add(4);
                profile9.Fix(bank9,training9,6,true,i9==0);
            }
            Require(profile9.hoursLogged[1]==3&&profile9.TrainingRate(6)==.85f&&profile9.TrainingRate(4)==1&&profile9.personalCash==19880,"Personal certification only");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            profile9.personalCash=profile9.ListingCost(2);
            var listed9=profile9.BuyListing(bank9,2);
            Require(listed9!=null&&listed9.Full&&profile9.ListingSold(2)&&profile9.personalCash==0,"Marketplace purchase");
            Require(profile9.AcceptBid(bank9,listed9)&&!profile9.AcceptBid(bank9,listed9)&&profile9.personalCash==profile9.PrivateBid(listed9),"Single private payment");
            profile9.day++;Require(!profile9.ListingSold(2),"Fresh listings");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            var ride9=new ProjectCar{model=0,uid=9,fuelUsed=8};
            profile9.garage.Add(ride9);profile9.active=9;
            Require(profile9.CallFuel(bank9)&&ride9.fuelUsed==3&&profile9.personalCash==19975,"Phone delivery");
            ride9.fuelUsed=10;Require(!profile9.CallFuel(bank9),"Daily service");
            for(int j=0;j<15;j++)profile9.TextPhone("SMS "+j);
            Require(profile9.inbox.Count==12&&profile9.inbox[0].EndsWith("14"),"Phone message history");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            int retail9=profile9.Retail(0);profile9.personalCash=retail9;profile9.slots=1;
            var car9=profile9.BuyPersonal(bank9,0);
            Require(car9.personal&&car9.Full&&profile9.personalCash==0&&!profile9.CanCrush(car9),"Personal purchase");
            profile9.active=car9.uid;profile9.Sell(bank9,car9);Require(profile9.Active==car9,"Active vehicle protected");
            profile9.active=-1;profile9.Sell(bank9,car9);Require(profile9.personalCash==profile9.Price(car9)&&profile9.sold==0,"Personal sale");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            Require(profile9.Lease(bank9,true)&&profile9.personalCash==20000,"First rental day free");
            profile9.day++;profile9.CollectRent(bank9);profile9.CollectRent(bank9);
            Require(profile9.tenant&&profile9.personalCash==19965,"Daily rent once");
            profile9.personalCash=0;profile9.day++;profile9.CollectRent(bank9);
            Require(!profile9.tenant&&profile9.personalCash==0,"No negative rent balance");
        }
        {
            var profile9=new YardEconomy{day=1,slots=2,personalCash=20000};
            var bank9=new SaveData{money=20000};
            Require(!profile9.FurnishHome(bank9,0)&&profile9.BuyHome(bank9)&&!profile9.BuyHome(bank9),"House deed");
            for(int j9=0;j9<4;j9++)Require(profile9.FurnishHome(bank9,j9)&&!profile9.FurnishHome(bank9,j9),"Furniture placement");
            Require(profile9.furniture==15&&profile9.personalCash==14660,"Home balance");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            Require(!ledger8.SupplyMod(cash8,auto8,7,2,400,"Transmission")&&cash8.money==29600,"Order before swap");
            var gearbox8=ledger8.Accessory(auto8,3,7);
            Require(gearbox8.Matches("Transmission")&&!ledger8.SupplyMod(cash8,auto8,7,2,400,"Transmission")&&cash8.money==29600,"No double charge");
            gearbox8.Unpack();gearbox8.SetDown(YardEconomy.Shipment.Bench);
            Require(!ledger8.SupplyMod(cash8,auto8,7,1,400,"Transmission")&&ledger8.SupplyMod(cash8,auto8,7,2,400,"Transmission")&&auto8.spent==400,"Fit matching upgrade");
            Require(ledger8.SupplyMod(cash8,auto8,7,0,0,"Factory")&&ledger8.Freight.Count==0,"Free refit");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            Require(ledger8.UpgradeOrder(cash8,auto8,2,2,1),"Body kit order");
            var kit8=ledger8.Accessory(auto8,2,2);
            Require(kit8!=null&&kit8.Unpack()&&ledger8.TakePart(kit8)&&auto8.kit[2]==0,"Boxed body kit");
            kit8.SetDown(YardEconomy.Shipment.Bench);
            Require(ledger8.UpgradeOrder(cash8,auto8,2,2,1)&&auto8.kit[2]==1&&ledger8.Freight.Count==0,"Body kit installation");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            auto8.issues.Clear();
            Require(ledger8.UpgradeOrder(cash8,auto8,1,0,1),"Physical engine upgrade");
            var crate8=ledger8.Accessory(auto8,1,0);float paid8=cash8.money;
            Require(crate8!=null&&!ledger8.UpgradeOrder(cash8,auto8,1,0,1)&&auto8.engine==0,"No installation before delivery");
            crate8.Unpack();ledger8.SlingEngine(crate8);crate8.SetDown(YardEconomy.Shipment.Bench);
            Require(ledger8.UpgradeOrder(cash8,auto8,1,0,1)&&auto8.engine==1&&cash8.money==paid8,"Prepaid engine fitted");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var lookup8=ledger8.OrderPart(cash8,auto8,1);
            Require(lookup8.Matches("dock")&&lookup8.Matches("#1")&&!lookup8.Matches("shelf"),"Computer search");
            lookup8.Unpack();ledger8.TakePart(lookup8);ledger8.StowPart(lookup8,0);
            Require(lookup8.Matches("shelf")&&!lookup8.Matches("dock"),"Live bin lookup");
            var saved8=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(ledger8));
            var found8=saved8.Freight[0];
            Require(found8.Matches("Shelf 1")&&saved8.TakePart(found8),"Persistent storage");
            found8.SetDown(YardEconomy.Shipment.Bench);
            var mock8=new GameObject("Order preview");
            Call("DrawOrder",mock8.transform,found8);
            Require(mock8.GetComponentsInChildren<MeshRenderer>().Length>3,"Physical part geometry");
            UnityEngine.Object.Destroy(mock8);
            Require(saved8.InstallOrder(cash8,saved8.garage[0],found8)&&saved8.Freight.Count==0,"Saved delivery to fitment");
            Debug.Log("PASS Phase 8 physical logistics");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var mismatch8=ledger8.OrderPart(cash8,auto8,1,1);
            mismatch8.Unpack();mismatch8.SetDown(YardEconomy.Shipment.Bench);
            Require(!ledger8.InstallOrder(cash8,auto8,mismatch8)&&!ledger8.RefundOrder(cash8,mismatch8,Vector3.zero),"Mismatch blocked");
            ledger8.TakePart(mismatch8);
            Require(ledger8.RefundOrder(cash8,mismatch8,YardEconomy.Shipment.Dock)&&!ledger8.RefundOrder(cash8,mismatch8,YardEconomy.Shipment.Dock)&&cash8.money==30000,"Return once");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var slip8=new YardEconomy.Shipment{place=5};
            Require(!slip8.ShiftCargo(15,1,5)&&slip8.ShiftCargo(65,10,1),"Unsecured cargo loss");
            slip8.Ratchet();Require(!slip8.ShiftCargo(65,6,1)&&slip8.ShiftCargo(110,18,1),"Single strap limits");
            slip8.Ratchet();Require(!slip8.ShiftCargo(135,24,4)&&slip8.slide==0,"Both straps secure");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var tied8=ledger8.OrderPart(cash8,auto8,1);tied8.Unpack();
            Require(ledger8.TakePart(tied8)&&ledger8.LoadBed(tied8,auto8,Vector3.zero)&&ledger8.TruckCargo==tied8,"Bed load");
            Require(tied8.Ratchet()&&tied8.Ratchet()&&!tied8.Ratchet(),"Two tie downs");
            tied8.SetDown(Vector3.zero);Require(ledger8.TruckCargo==null&&tied8.straps==0,"Release straps");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            for(int b8=0;b8<5;b8++){
                var stored8=new YardEconomy.Shipment{id=b8,place=1,unpacked=true};
                ledger8.Freight.Add(stored8);
                Require(ledger8.StowPart(stored8,0)==(b8<4),"Shelf limit");
            }
            var carry8=ledger8.HeldPart;
            Require(ledger8.StowPart(carry8,1)&&ledger8.TakePart(carry8)&&ledger8.StowPart(carry8,2)&&carry8.place==8,"Move between stores");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var box8=ledger8.OrderPart(cash8,auto8,1);
            var forklift8=new ProjectCar{plant=6,uid=15};
            Require(!ledger8.LoadPallet(forklift8,box8,Vector3.zero)&&ledger8.LoadPallet(forklift8,box8,box8.Position),"Fork alignment");
            Require(!ledger8.LoadPallet(forklift8,box8,box8.Position)&&ledger8.ForkCargo==box8,"Single fork load");
            box8.SetDown(YardEconomy.Shipment.Bench);
            Require(!box8.Ready&&box8.Unpack()&&box8.Ready,"Sealed pallet delivery");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var motor8=ledger8.OrderPart(cash8,auto8,4);
            Require(!ledger8.SlingEngine(motor8)&&motor8.Unpack()&&!ledger8.TakePart(motor8)&&ledger8.SlingEngine(motor8),"Engine hoist only");
            Require(!motor8.Ready&&motor8.place==3,"Suspended engine");
            motor8.SetDown(YardEconomy.Shipment.Bench);Require(motor8.Ready,"Engine landed");
        }
        {
            var ledger8=new YardEconomy{day=1};
            var cash8=new SaveData{money=30000};
            var auto8=new ProjectCar{model=0,uid=1234};
            auto8.issues.Add(1);auto8.issues.Add(4);
            ledger8.garage.Add(auto8);
            for(int tool8=0;tool8<ledger8.tools.Length;tool8++)ledger8.tools[tool8]=1;
            var order8=ledger8.OrderPart(cash8,auto8,1);
            Require(order8!=null&&cash8.money==30000-order8.price&&ledger8.OrderPart(cash8,auto8,1)==null,"Unique paid shipment");
            Require(JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(ledger8)).Freight[0].id==order8.id,"Saved shipment");
            Require(!ledger8.InstallOrder(cash8,auto8,order8)&&order8.Unpack()&&!order8.Unpack(),"Open box once before fitting");
            Require(ledger8.TakePart(order8)&&!ledger8.TakePart(order8)&&!order8.Ready,"One hand load");
            order8.SetDown(Vector3.zero);Require(ledger8.TakePart(order8),"Recover dropped item");
            order8.SetDown(YardEconomy.Shipment.Bench);
            Require(ledger8.InstallOrder(cash8,auto8,order8)&&!ledger8.InstallOrder(cash8,auto8,order8)&&auto8.spent==order8.price,"Fit paid part once");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            for(int id7=0;id7<2;id7++){
                var branch7=deeds.Lots[id7];branch7.owned=true;branch7.plan=1;branch7.finish=7;
                Require(!deeds.OpenLocation(funds7,id7)&&deeds.StaffSite(funds7,branch7,id7+1)&&deeds.OpenLocation(funds7,id7),"Staffed launch");
            }
            deeds.day++;deeds.TradeLocations(funds7);deeds.TradeLocations(funds7);
            Require(funds7.money==19100&&plot7.revenue==85&&deeds.Lots[1].revenue==115,"Independent location income once");
            plot7.arrears=10;deeds.Lots[1].completedShift=1;deeds.day++;deeds.TradeLocations(funds7);
            Require(funds7.money==19100,"Arrears and busy staff prevent trade");
            var save7=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(deeds));
            Require(save7.Lots[1].Trading&&save7.Lots[1].ReadyBays==1&&save7.Lots[0].revenue==85,"Branch persistence");
            var testBay7=new GameObject("Phase 7 fitout");
            Call("AssembleBay",testBay7.transform,save7.Lots[1],0,Vector3.zero);
            Require(testBay7.GetComponentsInChildren<Light>().Length==1&&testBay7.GetComponentsInChildren<BoxCollider>().Length>=6,"Commissioned bay geometry");
            UnityEngine.Object.Destroy(testBay7);
            Debug.Log("PASS Phase 7 location operations");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            plot7.owned=true;plot7.ToggleBay(0,0);
            Require(!deeds.StaffSite(funds7,plot7,1),"No staff before utilities");
            plot7.finish=7;Require(deeds.StaffSite(funds7,plot7,2),"Hire painter");
            var secondLot7=deeds.Lots[1];secondLot7.owned=true;secondLot7.plan=1;secondLot7.finish=7;
            Require(!deeds.StaffSite(funds7,secondLot7,2),"Unique staff");
            var paintJob7=new ProjectCar{model=0,uid=101};paintJob7.issues.Add(6);paintJob7.issues.Add(4);
            deeds.garage.Add(paintJob7);
            for(int j=0;j<deeds.tools.Length;j++)deeds.tools[j]=1;
            deeds.WorkShift(funds7,plot7);
            Require(paintJob7.done.Contains(6)&&!paintJob7.done.Contains(4)&&funds7.money==19810&&deeds.tradeXP[2]==1,"Specialist repair and wage");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            plot7.owned=true;plot7.ToggleBay(0,0);plot7.finish=7;
            funds7.money=20;deeds.BillProperties(funds7);
            Require(plot7.lastTax==15&&plot7.lastMeter==15&&plot7.arrears==10&&funds7.money==0&&deeds.Lots[1].arrears==0,"Tax and installed services");
            funds7.money=25;plot7.Settle(funds7);Require(plot7.arrears==0&&funds7.money==15,"Settle bills");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            funds7.money=0;
            Require(deeds.Finance(funds7,5000)&&funds7.money==5000&&!deeds.Finance(funds7,2000),"One loan");
            funds7.money=100;deeds.ServiceNote(funds7,false);
            Require(deeds.missedPayment==450&&funds7.money==0,"Partial installment");
            funds7.money=6000;deeds.ServiceNote(funds7,false);
            Require(deeds.principalDue==4400&&deeds.missedPayment==0,"Arrears recovery");
            deeds.ServiceNote(funds7,true);Require(funds7.money==600&&deeds.principalDue==0,"Payoff");
            Require(deeds.Finance(funds7,2000),"Small loan");
            for(int j7=0;j7<10;j7++)deeds.ServiceNote(funds7,false);
            Require(funds7.money==400&&deeds.principalDue==0,"Ten installments");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            plot7.owned=true;plot7.ToggleBay(0,0);
            deeds.PurchaseKit(funds7,plot7,0,0);deeds.PurchaseKit(funds7,plot7,1);
            Require(plot7.ArrivalCount==1&&plot7.CarryCount==1&&!plot7.Install(0,0),"Kits not on site yet");
            plot7.Receive(true);Require(plot7.Install(0,0)&&!plot7.Install(0,1),"Counter pickup only");
            plot7.Receive(false);plot7.Receive(false);
            Require(plot7.Install(0,1)&&plot7.stock[1]==0,"Scheduled order once");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            plot7.owned=true;plot7.ToggleBay(0,0);
            Require(!deeds.PurchaseKit(funds7,plot7,4,0)&&!deeds.PurchaseKit(funds7,plot7,0,1),"Specialty counters");
            Require(deeds.PurchaseKit(funds7,plot7,4,1)&&deeds.PurchaseKit(funds7,plot7,0,0)&&funds7.money==19755,"Store pricing");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            plot7.owned=true;plot7.ToggleBay(0,0);plot7.finish=4;
            for(int j7=4;j7<=6;j7++){
                Require(!plot7.Connect(0,false)&&deeds.PurchaseKit(funds7,plot7,j7),"Utility supply");
                plot7.Receive(false);
                Require(!plot7.Connect(0,true)&&plot7.Connect(0,false)&&!plot7.Connect(0,false)&&plot7.Connect(0,true),"Line direction");
            }
            Require(plot7.ReadyBays==1&&funds7.money==19765,"Commissioned services");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            deeds.BuyLand(funds7,0);plot7.ToggleBay(8,0);
            Require(!plot7.Install(8,0),"Materials required");
            for(int part7=0;part7<4;part7++){
                Require(deeds.PurchaseKit(funds7,plot7,part7)&&!deeds.PurchaseKit(funds7,plot7,part7),"Buy once");
                plot7.Receive(false);
                Require(plot7.Install(8,part7)&&plot7.At(8)==part7+1&&plot7.stock[part7]==0,"Installation order");
            }
            Require(funds7.money==17860&&!plot7.Install(8,0),"Shell cost");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            Require(!plot7.ToggleBay(1,0),"No build on unowned land");
            deeds.BuyLand(funds7,0);
            for(int n=0;n<3;n++)Require(plot7.ToggleBay(n,0),"Residential plan");
            Require(!plot7.ToggleBay(4,0)&&plot7.ToggleBay(1,0)&&plot7.ToggleBay(8,0)&&plot7.Bays==3,"Zone limit and redesign");
            plot7.finish=1;Require(!plot7.ToggleBay(8,0),"Lock footprint");
        }
        {
            var deeds=new YardEconomy{day=1};
            var funds7=new SaveData{money=20000};
            var plot7=deeds.Lots[0];
            Require(deeds.BuyLand(funds7,0)&&!deeds.BuyLand(funds7,0)&&funds7.money==18500,"Deed cost and duplicate protection");
            Require(deeds.BuyLand(funds7,1)&&deeds.BuyLand(funds7,2)&&funds7.money==11000,"Three land zones");
            Require(JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(deeds)).Lots[2].owned,"Saved title");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var plowEntry=new Vector3(-209,.1f,2);
            Require(!worksYard.Plow(wallet,plowEntry,3),"No summer plowing");
            worksYard.seasonShift=3;worksYard.snow=.65f;
            Require(!worksYard.Plow(wallet,plowEntry+Vector3.up,3)&&!worksYard.Plow(wallet,plowEntry,0),"Blade height and motion");
            for(int i=0;i<12;i++)Require(worksYard.Plow(wallet,plowEntry+Vector3.right*3*i,2),"Clear winter segment");
            Require(wallet.money==20750&&!worksYard.Plow(wallet,plowEntry,2)&&worksYard.LocalSnow(plowEntry)==0&&worksYard.LocalSnow(Vector3.zero)>0,"Plow pay and traction");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            for(int k=1;k<ProjectCar.Machines.Length;k++){
                worksYard.garage.Clear();wallet.money=10000;
                var liftUnit=worksYard.OrderPlant(wallet,k);
                var demoFleet=YardFleet.Create(liftUnit,game.transform);
                var actuator=demoFleet.hydraulics;
                Require(actuator&&actuator.Tool.Find(liftUnit.Name),"Attachment fitted "+k);
                float lowLip=actuator.Lip(false).y;
                actuator.Move(1,0,.3f);
                Require(actuator.Lip(false).y>lowLip,"Working hydraulic lift "+k);
                UnityEngine.Object.Destroy(demoFleet.gameObject);
                if(k!=5&&k!=6)continue;
                int rackZ=k==5?52:36;
                Require(worksYard.RigLoad(wallet,liftUnit,YardEconomy.WorkPoint(-116,rackZ))&&liftUnit.lifted,"Secure load");
                Require(worksYard.RigLoad(wallet,liftUnit,YardEconomy.WorkPoint(-134,rackZ))&&worksYard.LiftPaid(k)&&wallet.money==(k==5?6300:6000),"Deliver load");
            }
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var harvester=worksYard.OrderPlant(wallet,4);
            var pineSpot=YardEconomy.WorkPoint(-116,74);
            Require(!worksYard.TimberJob(wallet,harvester,Vector3.zero)&&worksYard.TimberJob(wallet,harvester,pineSpot),"Marked timber");
            Require(worksYard.TimberJob(wallet,harvester,YardEconomy.WorkPoint(-134,74))&&!worksYard.TimberJob(wallet,harvester,pineSpot)&&wallet.money==16150,"Logging delivery");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            Require(!worksYard.LicensedHaul&&worksYard.BuyPermit(wallet)&&!worksYard.BuyPermit(wallet)&&wallet.money==19925,"Permit fee once");
            worksYard.day++;
            Require(!worksYard.LicensedHaul&&worksYard.BuyPermit(wallet),"Permit renewal");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var pressureUnit=worksYard.OrderPlant(wallet,2);
            Require(worksYard.Price(pressureUnit)==3600,"Dealer resale");
            pressureUnit.PumpHours(299);
            Require(!pressureUnit.HoseFailed,"Working hydraulics");
            pressureUnit.PumpHours(2);
            Require(pressureUnit.HoseFailed&&worksYard.ReplaceHose(wallet,pressureUnit)&&!pressureUnit.HoseFailed&&wallet.money==15415,"Hose service");
            Require(!worksYard.ReplaceHose(wallet,pressureUnit),"No charge on fresh hose");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            Require(!worksYard.InspectFootings(wallet,8)&&worksYard.InspectFootings(wallet,9)&&!worksYard.InspectFootings(wallet,9)&&wallet.money==20950,"Nine foundation pads, one payment");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var roadZone=YardEconomy.RoadSite;
            Require(!worksYard.Pave(wallet,roadZone,3,3)&&!worksYard.Pave(wallet,Vector3.zero,1,3),"Road order and site");
            Require(worksYard.Pave(wallet,roadZone,1,3)&&worksYard.Pave(wallet,roadZone,3,3),"Road layers");
            Require(!worksYard.Pave(wallet,roadZone,3,3)&&wallet.money==21100,"Road payout once");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            worksYard.bedSoil=new float[2];
            for(int m=1;m<=4;m++){
                Require(worksYard.BuyMix(wallet,0,m)&&worksYard.aggregate[0]==m,"Material delivery");
                Require(!worksYard.BuyMix(wallet,0,2),"No mixed loads");
                worksYard.bedSoil[0]=0;
            }
            Require(wallet.money==19100,"Material invoice");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var lease=worksYard.OrderPlant(wallet,1,true);
            worksYard.Sell(wallet,lease);
            Require(wallet.money==19750&&worksYard.garage.Contains(lease),"Rental resale blocked");
            worksYard.active=lease.uid;
            worksYard.RecallRentals();
            Require(worksYard.Active==null&&worksYard.MachineCount==0,"Dealer collection");
        }
        {
            var worksYard=new YardEconomy{heavyYard=true};
            var wallet=new SaveData{money=20000};
            var loader=worksYard.OrderPlant(wallet,2);
            var bladeUnit=worksYard.OrderPlant(wallet,3);
            Require(loader.Type.c&&loader.ScoopCapacity>1&&bladeUnit.Type.c&&worksYard.MachineCount==2,"Heavy chassis and bucket");
            Require(worksYard.OrderPlant(wallet,1)==null&&wallet.money==11000,"West Works capacity");
            worksYard.garage.Clear();
            Require(worksYard.OrderPlant(wallet,1).Name=="Bulldozer","Dozer order");
        }
        {
            Call("RefreshTown");
            Transform FirstActor(string key)=>((System.Collections.Generic.List<Transform>)typeof(GameManager).GetField(key,flags).GetValue(game))[0];
            var doe=FirstActor("deer");
            var walkerStart=game.Player.transform.position;
            var origin=doe.position;
            game.Player.transform.position=origin-Vector3.right*4;
            Call("MoveWildlife",.1f);
            game.Player.transform.position=walkerStart;
            Require(doe.position.x>origin.x+.7f,"Deer flees approaching player");
            var motor=FirstActor("traffic");
            var walker=FirstActor("people");
            walker.position=motor.position+motor.forward*6;
            Require((bool)Call("YieldToWalker",motor),"Traffic yields to crossing pedestrian");
            Debug.Log("PASS wildlife and pedestrian yielding");
        }
        {
            var contender=new ProjectCar{model=34,paint=0x112233,clean=true,windowFilm=1};
            Require(contender.ShowScore>=50,"Meet points");
            Require(contender.SprintResult(1,12,true)==210&&contender.SprintResult(1,11,true)==0&&contender.bestSprint==11&&contender.bestET==0,"Separate sprint results");
            Require(contender.DerbyAward(1)==450&&contender.DerbyAward(1)==0&&contender.DerbyAward(2)==450,"Daily derby payout");
            Debug.Log("PASS meet sprint derby rewards");
        }
        {
            var trails=new YardEconomy{day=2};
            var payout=new SaveData{money=0};
            Require(trails.FinishTrail(payout,41)&&!trails.FinishTrail(payout,32)&&trails.trailBest==32&&payout.money==180,"Trail times and payout");
            trails.day++;Require(trails.FinishTrail(payout,46)&&trails.trailBest==32,"New trail day");
            Debug.Log("PASS rock trail");
        }
        {
            var callYard=new YardEconomy{day=1};
            var cash=new SaveData{money=0};
            Require(callYard.Assist(cash)&&!callYard.Assist(cash)&&cash.money==125,"Single roadside payout");
            callYard.day++;Require(callYard.RoadCall,"New call tomorrow");
            var ai=new GameObject("AI test").transform;
            Require((bool)Call("TrafficObstacle",ai,Vector3.forward*7)&&!(bool)Call("TrafficObstacle",ai,Vector3.back*2),"Vehicle obstacle direction");
            Object.Destroy(ai.gameObject);
            Debug.Log("PASS traffic and assistance");
        }
        {
            var tank=new ProjectCar{model=34};
            var wallet=new SaveData{money=6};
            tank.Burn(2000,1);
            Require(tank.Litres==44&&tank.Refuel(wallet,1)==3&&wallet.money==0,"Metered fuel");
            wallet.money=100;
            float dispensed=tank.Refuel(wallet,10);
            Require(Mathf.Abs(dispensed-3)<.0001f&&Mathf.Abs(wallet.money-94)<.0001f&&tank.fuelUsed==0&&tank.Litres==50,"Auto shutoff "+dispensed.ToString("R")+" / "+wallet.money.ToString("R"));
            tank.Burn(50000,1);Require(tank.Litres==0,"Empty tank");
            Debug.Log("PASS manual pump");
        }
        {
            float dryWear=yard.RoadWear;
            yard.groundWet=1;yard.snow=1;
            Require(yard.RoadWear>dryWear,"Weather increases wear");
            Call("EarthTick");Call("WearRoads");
            float depression=(float)Call("Depth",410,668);
            Require(depression>0&&depression<=.19f,"Physical road depression");
            Call("WearRoads");
            Require((float)Call("Depth",410,668)==depression,"One wear update per day");
            yard.groundWet=yard.snow=0;
            Debug.Log("PASS road deterioration");
        }
        {
            var river=new YardEconomy{rain=true,day=1};
            river.Accumulate(30);
            Require(river.riverRise>1&&river.FloodDepth==0,"Within banks");
            river.Accumulate(40);
            Require(river.InFlood(new Vector3(96,0,2))&&!river.InFlood(Vector3.zero),"Overbank limits");
            river.rain=false;river.Accumulate(140);
            Require(river.riverRise==0,"Flood recedes");
            river.day=22;river.Accumulate(80);
            Require(river.riverRise==0,"Snow stored until thaw");
            Debug.Log("PASS river flood");
        }
        {
            var ice=new YardEconomy{day=22};
            Require(!ice.CrackIce(8,.6f)&&ice.CrackIce(8,.5f),"Ice fracture");
            var frozen=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(ice));
            Require(frozen.iceStress[8]==1&&frozen.iceStress[9]==0&&!frozen.CrackIce(8,1),"Isolated broken plate");
            frozen.day++;Require(!frozen.CrackIce(8,.1f)&&frozen.iceStress[8]<.2f,"Overnight ice");
            frozen.day=29;Require(!frozen.CrackIce(9,2),"Spring open water");
            Debug.Log("PASS lake ice");
        }
        {
            var climate=new YardEconomy{day=22,rain=true};
            climate.Accumulate(35);
            Require(climate.Snowing&&Mathf.Abs(climate.snow-.5f)<.01f,"Half snowpack");
            climate.Accumulate(80);climate.rain=false;climate.Accumulate(80);
            Require(climate.snow==1,"Winter cover");
            climate.day=29;climate.Accumulate(35);
            Require(climate.Season==0&&climate.snow<1&&climate.groundWet>0,"Spring thaw");
            Debug.Log("PASS seasonal snow");
        }
        {
            var titles=new YardEconomy{day=5,slots=2};
            var find=titles.RecoverFind(0);
            find.issues.Add(3);
            Require(!find.RoadLegal&&!titles.InspectTitle(find),"Unsafe salvage rejected");
            find.done=new System.Collections.Generic.List<int>(find.issues);
            find.frameChecks=15;find.railMm=new[]{0,0,3,0};
            Require(!titles.InspectTitle(find),"Alignment required");
            find.railMm[2]=2;
            Require(!titles.InspectTitle(find),"Missing F7 tests");
            find.meterChecks=(1<<3)|(1<<4)|(1<<12);find.meterFailed=1<<4;
            Require(!titles.InspectTitle(find),"Compression failed");
            find.meterFailed=0;
            Require(titles.InspectTitle(find)&&find.RoadLegal&&find.inspectedDay==5,"Rebuilt title");
            var certified=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(find));
            Require(certified.RoadLegal,"Title reload");
            certified.fluidDeficit=10;
            Require(!certified.RoadLegal&&new ProjectCar().RoadLegal,"Unsafe rebuild and standard vehicle");
            Debug.Log("PASS salvage title inspection");
        }
        {
            var recycler=new YardEconomy{slots=2};
            var wreck=recycler.RecoverFind(0);
            var wallet=new SaveData{money=0};
            int kg=recycler.ScrapWeight(wreck);
            recycler.active=wreck.uid;
            Require(!recycler.Crush(wallet,wreck),"Active car protected");
            recycler.active=-1;wreck.fee=100;
            Require(!recycler.Crush(wallet,wreck),"Customer protected");
            wreck.fee=0;
            Require(recycler.Crush(wallet,wreck)&&!recycler.Crush(wallet,wreck),"Scrap once");
            Require(recycler.scrapKg==kg&&wallet.money==kg/5&&recycler.cores[4]==1&&recycler.garage.Count==0,"Scrap yields");
            Debug.Log("PASS vehicle recycling");
        }
        {
            var towYard=new YardEconomy{slots=2,active=4};
            towYard.garage.Add(new ProjectCar{model=43,uid=4});
            var pay=new SaveData{money=0};
            Require(towYard.LoadFind(0)&&!towYard.LoadFind(1)&&towYard.RecoverFind(0)==null,"Exclusive load");
            var restoredTow=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(towYard));
            Require(restoredTow.UnloadFind(pay)!=null&&pay.money==250&&restoredTow.UnloadFind(pay)==null,"One paid tow");
            Require(!restoredTow.LoadFind(0)&&restoredTow.garage.Count==2,"Delivered wreck");
            Debug.Log("PASS rollback delivery");
        }
        {
            var shop=new YardEconomy{slots=2};
            var wallet=new SaveData{money=0};
            foreach(int site in new[]{1,2}){
                var wreck=shop.RecoverFind(site);
                Require(wreck.UnsafeSalvage&&wreck.issues.Contains(3)&&shop.Remediate(wallet,wreck),"Incident isolation");
                Require(!shop.Remediate(wallet,wreck),"No credit");
                wallet.money=site==1?85:140;
                Require(shop.Remediate(wallet,wreck)&&wallet.money==0&&!wreck.UnsafeSalvage&&wreck.fluidDeficit==(site==1?100:12800),"Flush refill and cost");
                Require(!shop.Remediate(wallet,wreck),"No repeat charge");
            }
            Debug.Log("PASS flood and fire");
        }
        {
            var auction=new YardEconomy{day=1,slots=2};
            var cash=new SaveData{money=100};
            Require(!auction.BidImpound(cash)&&cash.money==100,"Bid affordability");
            cash.money=900;
            Require(auction.BidImpound(cash)&&cash.money==900&&auction.ImpoundPrice==250,"Rival counterbid");
            auction=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(auction));
            for(int i=0;i<5&&!auction.ImpoundSold;i++)auction.BidImpound(cash);
            Require(auction.garage.Count==1&&cash.money==900-auction.garage[0].buy&&!auction.BidImpound(cash),"One sale per auction");
            auction.day++;
            Require(!auction.ImpoundSold&&auction.ImpoundPrice==150,"Next auction");
            Debug.Log("PASS impound bidding");
        }
        {
            var barnYard=new YardEconomy{slots=2};
            var mystery=barnYard.RecoverFind(6);
            Require(mystery.barnFind&&mystery.uninspected&&mystery.issues.Count>=2&&mystery.issues.Count<=7,"Barn condition");
            var stored=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(mystery));
            stored.SurveyBarn();
            Require(!stored.uninspected&&stored.issues.Count==mystery.issues.Count&&stored.inspections!=0,"Barn survey persisted");
            Debug.Log("PASS barn survey");
        }
        {
            var finds=new YardEconomy{slots=1};
            Require(finds.RecoverFind(-1)==null,"Invalid find");
            var recovered=finds.RecoverFind(0);
            Require(recovered!=null&&recovered.issues.Count==4&&finds.RecoverFind(1)==null,"Wreck and capacity");
            var copy=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(finds));
            copy.slots=2;
            Require(copy.RecoverFind(0)==null&&copy.RecoverFind(1)!=null,"No duplicate recoveries");
            Debug.Log("PASS hidden vehicles");
        }
        Require(!game.IsDriving&&yard.garage.Count==0&&VehicleCatalog.Daisy.price==300,"On foot, empty career and Daisy price");
        var jeep=new ProjectCar{model=34,uid=++yard.serial,paint=0x03489f};
        yard.garage.Add(jeep);
        game.OpenBusiness(1);
        Set("workshop",1);
        Require(GameManager.TryPaintHex("Ab00fF",out int preview)&&preview==0xab00ff,"Mixed case paint preview");
        Require(GameManager.TryPaintHex("000000",out preview)&&preview==0&&GameManager.TryPaintHex("FFFFFF",out preview)&&preview==0xffffff,"Black and white previews");
        foreach(string invalid in new[]{"","12345"," 12345","abcdef0","FF00GG","12345\0"})
            Require(!GameManager.TryPaintHex(invalid,out _),"Reject invalid paint preview");
        Require(jeep.paint==0x03489f,"Preview leaves paint unchanged");
        Require(yard.SampleFinish(jeep,0),"Sample Jeep");
        Require(!jeep.BendHoop(70)&&!jeep.BendHoop(181)&&jeep.BendHoop(140),"Bender limits");
        jeep.cage=1;
        Require(!jeep.BendHoop(100),"No bending welded hoop");
        jeep.windowFilm=2;
        Set("paintTarget",1);
        try{Call("SetColor",jeep,yard.paintSample-1);}
        catch(System.Reflection.TargetInvocationException ex) when(ex.InnerException is ExitGUIException){}
        game.ContinueGame();
        yard=game.Data.yard;
        jeep=yard.garage[0];
        Require(jeep.hoopRadius==140&&jeep.cage==1,"Bent hoop saved");
        var coach=typeof(GameManager).Assembly.GetType("JunkyardGarage.Coachwork");
        Mesh Hoop(int radius){
            var mock=new ProjectCar{model=34,hoopRadius=radius};
            var builder=System.Activator.CreateInstance(coach,mock,VehicleCatalog.Get(0));
            return (Mesh)coach.GetMethod("Cabin").Invoke(builder,new object[]{true});
        }
        var stock=Hoop(0);var custom=Hoop(140);
        Require(custom.vertexCount>stock.vertexCount,"Curved hoop geometry");
        Object.Destroy(stock);Object.Destroy(custom);
        Debug.Log("PASS custom cage bend");
        Require(jeep.windowFilm==2,"Film saved with vehicle");
        Require(jeep.roof==0x03489f&&yard.paintSample==jeep.roof+1,"Applied paint after disk reload");
        Debug.Log("CAREER 1 paint applied and reloaded");
        var job=new ProjectCar{uid=++yard.serial,model=0,fee=1000,spent=1040,materials=true,owner="Test",kind="Rush",due=yard.day+3};
        job.issues.Add(3);
        yard.garage.Add(job);
        yard.QuoteJob(job);
        Require(!job.quoted,"Missing diagnosis");
        job.diagnosed=1<<3;
        yard.QuoteJob(job);
        job.quoteStep=job.BreakEvenStep(job.estimate);
        yard.SubmitRevision(job);
        Require(job.AgreedFee==1050,"Customer approval");
        game.SaveProgress(false);
        game.ContinueGame();
        yard=game.Data.yard;
        job=yard.garage[1];jeep=yard.garage[0];
        Require(job.AgreedFee==1050&&job.estimate==1040,"Saved agreement");
        Debug.Log("CAREER 2 diagnosis, quote approval and reload");
        jeep.springTune=-1;jeep.damperTune=1;
        game.Dispatch(jeep,true);
        var axle=game.Car.GetComponentsInChildren<WheelCollider>();
        Require(axle.Length>=4,"Jeep wheels");
        foreach(var wheel in axle){
            var j=wheel.suspensionSpring;
            Require(Mathf.Abs(j.spring/GameBalance.Spring(game.Car.Spec,new CarState())-.85f)<.002f,"Dispatched springs");
            Require(Mathf.Abs(j.damper/GameBalance.Damper(game.Car.Spec,new CarState())-1.15f)<.002f,"Dispatched damping");
        }
        Debug.Log("CAREER 3 Jeep dispatched with tuned axles");
        float originalTravel=axle[0].suspensionDistance;
        float originalHeight=axle[0].transform.localPosition.y;
        jeep.suspensionKit=3;jeep.frontRide=2;jeep.rearRide=-2;
        game.Car.FitProject(jeep);
        var liveWheels=(WheelCollider[])typeof(VehicleController).GetField("wheels",flags).GetValue(game.Car);
        Require(Mathf.Abs(liveWheels[0].suspensionDistance-originalTravel*1.4f)<.001f,"Long travel");
        Require(Mathf.Abs(liveWheels[2].transform.localPosition.y-liveWheels[0].transform.localPosition.y-.04f)<.001f,"Independent axle height");
        jeep.suspensionKit=jeep.frontRide=jeep.rearRide=0;
        game.Car.FitProject(jeep);
        Require(Mathf.Abs(liveWheels[0].transform.localPosition.y-originalHeight)<.001f,"Stock height restored");
        Debug.Log("PASS ride height and travel");
        Call("CycleRig");
        float chain=(float)Call("Tension",.3f,0f);
        Call("CycleRig");
        Require(chain>(float)Call("Tension",.3f,0f),"Strap stretch");
        Call("CycleRig");
        Require(yard.recoveryRig==3,"Select double line");
        Call("TakeCable");
        Call("CycleRig");
        Require(yard.recoveryRig==3,"Rig locked while carrying");
        var tree=new GameObject("Winch test anchor").transform;
        tree.position=game.Car.transform.TransformPoint(0,.5f,15);
        Call("AttachCable",tree,tree.position+Vector3.right*.3f,true);
        var cable=(LineRenderer)typeof(GameManager).GetField("rope",flags).GetValue(game);
        Require(cable.positionCount==3,"Return line to Jeep");
        Call("Unhook");Call("CycleRig");Call("TakeCable");
        Call("AttachCable",tree,tree.position+Vector3.right*.3f,true);
        Require(cable.positionCount==2&&yard.recoveryRig==0,"Back to steel cable");
        Debug.Log("PASS recovery rigs");
        for(int i=0;i<1000&&!yard.winchCutout;i++){
            game.Car.Body.velocity=Vector3.zero;
            Call("WinchStep",true);
        }
        Require(yard.winchCutout,"Overload while stuck");
        Call("Unhook");
        for(int i=0;i<Mathf.CeilToInt(9f/Time.fixedDeltaTime);i++)Call("FixedUpdate");
        Require(!yard.winchCutout&&yard.winchHeat<.35f,"Detached cooldown");
        Debug.Log("CAREER 4 stuck Jeep tripped and cooled after release");
        yard.rain=true;yard.fogLevel=2;
        Call("Soak",10f);
        float wet=yard.groundWet;
        game.SaveProgress(false);
        game.ContinueGame();
        yard=game.Data.yard;
        Call("Soak",.1f);
        Require(yard.groundWet>=wet&&yard.rain&&RenderSettings.fogEndDistance==75,"Weather carried through reload");
        Debug.Log("CAREER 5 rain, fog and ground wetness");
        if(game.IsDriving)Call("ExitCar");
        game.Dispatch(null,false);
        yard.heavyYard=true;
        Call("EnsureEarth");
        yard.bedSoil[0]=3;
        game.Player.Teleport(yard.truckPosition[0]+Vector3.forward,0);
        Call("ToggleVehicle");
        Require(game.IsDriving&&game.Car.IsDriven,"West Works truck with no active road vehicle");
        game.Car.Teleport(new Vector3(72,.3f,62),0);
        Physics.SyncTransforms();
        float start=game.Data.money;
        for(int n=0;n<100;n++)Call("HaulControls",1f,.05f);
        Require(yard.bedSoil[0]<.001f&&game.Data.money==start+350,"Truck drop and ticket, remaining "+yard.bedSoil[0]+" money "+(game.Data.money-start));
        Call("ToggleVehicle");
        Require(!game.IsDriving&&SaveSystem.Load().yard.soilPaidDay==yard.day,"Park and save truck");
        jeep=yard.garage[0];
        game.Dispatch(jeep,false);
        jeep.removed=1;
        game.EnterCar();
        Require(!game.IsDriving,"Incomplete personal vehicle must stay parked");
        game.Player.Teleport(yard.truckPosition[1]+Vector3.forward,0);
        Call("ToggleVehicle");
        Require(game.IsDriving&&game.Car.IsDriven,"Second truck while project is disassembled");
        Call("ToggleVehicle");
        Require(!game.IsDriving,"Leave second truck");
        jeep.removed=0;
        Debug.Log("CAREER 6 both trucks, dump bed and payout");
        job=yard.garage[1];job.done.Add(3);
        yard.Sell(game.Data,job);
        yard.Sell(game.Data,job);
        game.SaveProgress(false);
        var saved=SaveSystem.Load().yard;
        Require(saved.ledger.Count==1&&saved.ledger[0].jobs==1&&saved.ledger[0].Net==10,"Close exactly once");
        Require(saved.soilPaidDay==saved.day&&!saved.CreditFill(game.Data,3,80),"No duplicate fill payout");
        Debug.Log("CAREER 7 completed job and checked ledger on disk");
        game.OpenBusiness(1);
        jeep.rust=.4f;
        Call("EnterShop",jeep);
        {
            float cashBefore=game.Data.money;
            int spentBefore=jeep.spent;
            jeep.removed=1<<17;
            Call("OpenStand");
            Require(!(bool)Call("FitInternal",1,2),"Cannot replace installed crank");
            Call("StartMotorStep");
            Call("Stroke",0,105f,true);
            Require(jeep.turns[0]==0,"Reverse stroke ignored");
            Call("RatchetPointer",EventType.MouseDown,new Vector2(720,450));
            Call("RatchetPointer",EventType.MouseDrag,new Vector2(665,450));
            Call("RatchetPointer",EventType.MouseUp,new Vector2(560,450));
            Call("RatchetPointer",EventType.MouseUp,new Vector2(500,450));
            Require(jeep.turns[0]>.33f&&jeep.turns[0]<.34f,"Fast release counts exactly one stroke");
            Call("CancelTool");
            Require(jeep.toolJob==32,"Pulley can resume");
            Call("StartMotorStep");
            Call("Stroke",0,-105f,true);Call("Stroke",0,-105f,true);
            Call("CompleteTool");
            Require(jeep.motorDepth==1&&jeep.toolJob==0,"Three quick strokes remove crank pulley");
            var steps=(System.Collections.IList)Get("stages");
            for(int g=0;g<12;g++)Require((int)Call("StripTo",g)>0,"Stand exposes engine set "+g);
            jeep.motorDepth=steps.Count;
            game.Data.money=0;
            Require(!(bool)Call("StartBareBuild"),"Cannot buy an unaffordable core");
            game.Data.money=20000;
            Require((bool)Call("StartBareBuild")&&jeep.EngineDead&&(bool)Call("NeedsBenchPart"),"Bare build blocks partial assembly");
            Require(!(bool)Call("StartBareBuild")&&game.Data.money==19540,"No duplicate bare block charge");
            for(int g=0;g<12;g++)Require((bool)Call("FitInternal",g,2),"Race internals fit "+g);
            Require(!jeep.EngineDead&&jeep.Build.Output(6200)>1.2f&&jeep.runInStage==1,"Complete build requires break-in");
            Require(!(bool)Call("FitInternal",2,2),"No duplicate purchase");
            var restoredMotor=SaveSystem.Load().yard.garage[0];
            Require(restoredMotor.Build.grade[6]==2&&restoredMotor.motorDepth==steps.Count,"Stand build persists on disk");
            jeep.Build.Hurt(2,4);
            Require(jeep.EngineDead&&!jeep.IgnitionLive&&jeep.PowerFactor(3500)==0&&jeep.Build.damage[0]==1,"Rod through block stops engine");
            Require((bool)Call("FitInternal",2,0)&&jeep.EngineDead,"Rod alone cannot fix broken block");
            foreach(int g in new[]{0,1,3})Require((bool)Call("FitInternal",g,0),"Replace collision damage");
            Require(!jeep.EngineDead,"Rebuilt bottom end");
            jeep.coolantC=129;jeep.Build.Hurt(8,4);
            Require(jeep.EngineDead&&(bool)Call("FitInternal",8,1)&&!jeep.EngineDead&&jeep.coolantC==82,"Gasket service cools the engine");
            Call("LeaveStand");
            jeep.motorDepth=0;
            var donorMotor=new ProjectCar{model=jeep.model,uid=9876,removed=1<<17};
            donorMotor.Build.Hurt(0,2);
            yard.garage.Add(donorMotor);
            Call("ExchangeEngine",donorMotor);
            Require(jeep.EngineDead&&!donorMotor.EngineDead&&donorMotor.Build.grade[6]==2,"Damage and modifications follow swapped engines");
            Call("ExchangeEngine",donorMotor);
            yard.garage.Remove(donorMotor);
            // Stand integration coverage, separate from the manual career playthrough.
            int savedEngine=jeep.engine,savedModel=jeep.model;
            var catalog=YardCatalog.Get.engines;
            for(int variant=0;variant<=catalog.Length;variant++){
                jeep.model=variant==catalog.Length?57:savedModel;
                jeep.engine=variant%catalog.Length;
                Call("OpenStand");
                var sequence=(System.Collections.IList)Get("stages");
                int bolts=0,grips=0;
                for(int pass=0;pass<2;pass++){
                    bool fit=pass==1;
                    Set("building",fit);Call("RefreshStand");
                    for(int step=0;step<sequence.Count;step++){
                        var part=sequence[fit?sequence.Count-1-step:step];
                        string title=((Mesh)part.GetType().GetField("mesh").GetValue(part)).name;
                        bool bolt=(int)part.GetType().GetField("size").GetValue(part)>0;
                        string context=variant+" "+title+" fit="+fit;
                        int journal=(int)typeof(GameManager).GetMethod("Journal",flags|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{title});
                        if(fit&&journal>=0){
                            Require(jeep.FitBearing(journal,0),context+" gauge");
                            for(int n=0;n<3&&!jeep.BearingOK(journal);n++)
                                Require(jeep.FitBearing(journal,jeep.Clearance(journal)<30?-1:1),context+" shell");
                        }
                        Call("StartMotorStep");
                        var seats=(System.Collections.IList)Get("sockets");
                        Require(jeep.toolJob>=32&&seats.Count>0,context+" open");
                        if(bolt&&fit)Set("torqueDial",typeof(GameManager).GetProperty("SpecTorque",flags).GetValue(game));
                        for(int k=0;k<seats.Count;k++){
                            int idx=fit&&bolt?(int)typeof(GameManager).GetMethod("NextFastener",flags|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{jeep.turns}):k;
                            var seat=seats[idx];
                            var head=(Transform)seat.GetType().GetField("head").GetValue(seat);
                            for(int stroke=0;stroke<(bolt?3:1);stroke++){
                                var at=(Vector2)Call("ScreenPoint",head.position);
                                var delta=bolt?new Vector2(fit?110:-110,0):new Vector2(0,110);
                                Call("RatchetPointer",EventType.MouseDown,at);
                                Call("RatchetPointer",EventType.MouseDrag,at+delta*.5f);
                                Call("RatchetPointer",EventType.MouseUp,at+delta);
                            }
                            Require(jeep.turns[idx]>=1,context+" fastener "+idx+" progress "+jeep.turns[idx]);
                            if(bolt)bolts++;else grips++;
                        }
                        Call("CompleteTool");
                        Require(jeep.motorDepth==(fit?sequence.Count-step-1:step+1),context+" complete");
                    }
                }
                Debug.Log("PASS mouse sequence "+variant+" "+catalog[jeep.engine].n+" stages "+sequence.Count+" bolt operations "+bolts+" grips "+grips);
                Call("LeaveStand");
            }
            jeep.engine=savedEngine;jeep.model=savedModel;
            jeep.removed=jeep.motorDepth=jeep.runInStage=0;
            jeep.engineBuild=null;jeep.spent=spentBefore;game.Data.money=cashBefore;
            Debug.Log("PASS engine stand catalog, bare build, damage, rebuild and reload");
        }
        var cleanBuild=new ProjectCar{model=0,buy=2000};
        int cleanPrice=yard.Price(cleanBuild);
        cleanBuild.issues.Add(4);cleanBuild.done.Add(4);
        Require(cleanPrice>0&&cleanPrice==yard.Price(cleanBuild),"Fault-free engine build has full resale value");
        bool foundFilm=false;
        foreach(var m in ((Component)typeof(GameManager).GetField("lifted",flags).GetValue(game)).GetComponentsInChildren<MeshFilter>(true)){
            if(!m.sharedMesh||!m.sharedMesh.isReadable)continue;
            foreach(var color in m.sharedMesh.colors32)
                if(color.a==228&&color.r==140&&color.g==0)foundFilm=true;
        }
        Require(foundFilm,"Tinted vehicle glass mesh");
        Debug.Log("PASS film on workshop glass");
        Call("OpenPanelWork");
        object Get(string name)=>typeof(GameManager).GetField(name,flags).GetValue(game);
        Require((bool)Get("panelWork"),"Open rusty Jeep panel");
        Call("CycleMedia");
        Require(jeep.blastMedia==1,"Sand selected");
        var pressure=typeof(GameManager).GetProperty("psi",flags);
        void Sweep(float dt){
            var point=(Vector3)Call("WorkPoint",(bool)Get("spraying")?jeep.coatStep%16:jeep.panelStep);
            var normal=(Vector3)typeof(GameManager).GetProperty("Outside",flags).GetValue(game);
            Call("WorkRay",new Ray(point+normal,-normal),true,dt);
        }
        pressure.SetValue(game,100f);
        Set("airSocket",-1);
        Sweep(.1f);
        Require(jeep.panelStep==0,"No air hose");
        yard.shopPlugs|=2;
        Set("airSocket",0);
        pressure.SetValue(game,60f);
        Sweep(.1f);
        Require(jeep.panelStep==0,"Sand requires 70 PSI");
        pressure.SetValue(game,110f);
        Call("WorkRay",new Ray(Vector3.up*500,Vector3.up),true,.1f);
        Require(jeep.panelStep==0,"Off target");
        Sweep(.1f);
        Require(jeep.panelStep==1&&(float)pressure.GetValue(game)<110f,"Sand pass");
        Call("CycleMedia");
        pressure.SetValue(game,60f);
        Sweep(.1f);
        Require(jeep.panelStep==1,"Beads need more time");
        Sweep(.1f);
        Require(jeep.panelStep==2,"Bead pass");
        Call("SavePanelCheckpoint");
        var restored=SaveSystem.Load().yard.garage[0];
        Require(restored.blastMedia==2&&restored.panelStep==2,"Saved media and panel");
        pressure.SetValue(game,120f);
        for(int n=2;n<16;n++)Sweep(.2f);
        Call("CycleMedia");
        Require(jeep.panelStep==16&&jeep.blastMedia==2,"Transition to cutting");
        Debug.Log("PASS media blasting");
        yard.shopPlugs|=1;
        for(int step=16;step<76;step++){
            pressure.SetValue(game,120f);
            if(step==44){
                void AimPatch(){
                    int target=(int)typeof(GameManager).GetProperty("SheetTarget",flags).GetValue(game);
                    var normal=(Vector3)typeof(GameManager).GetProperty("Outside",flags).GetValue(game);
                    var point=(Vector3)Call("WorkPoint",target);
                    Call("WorkRay",new Ray(point+normal,-normal),true,.3f);
                }
                Call("WorkRay",new Ray(Vector3.up*500,Vector3.up),true,.3f);
                Require(jeep.sheetMarks==0,"Off-target measurement");
                Require(!jeep.scrapRemoved,"Miss leaves scrap in place");
                var centerPt=(Vector3)typeof(GameManager).GetProperty("WorkCenter",flags).GetValue(game);
                var axis=(Vector3)typeof(GameManager).GetProperty("Outside",flags).GetValue(game);
                var grab=new Ray(centerPt+axis,-axis);
                Call("WorkRay",grab,true,.2f);
                Require(!jeep.scrapRemoved,"Short grab");
                Call("WorkRay",grab,true,.3f);
                Require(SaveSystem.Load().yard.garage[0].scrapRemoved&&jeep.sheetMarks==0,"Cutout removed before measuring");
                for(int i=0;i<4;i++)AimPatch();
                Require(jeep.sheetMarks==4&&jeep.panelStep==44,"Measure all four corners");
                AimPatch();
                Require(jeep.sheetCuts==0,"Reject oversized blank");
                Call("SizeSheet",-6,-4,true);
                AimPatch();AimPatch();
                Require(jeep.sheetCuts==2&&jeep.sheetGauge==1,"Custom sheet cuts");
                var trim=(Transform[])Get("sheetTrim");
                Require(!trim[0].gameObject.activeSelf&&!trim[1].gameObject.activeSelf&&trim[2].gameObject.activeSelf&&trim[3].gameObject.activeSelf,"Only uncut stock remains");
                Call("SizeSheet",1,1,true);
                Require(jeep.sheetGauge==1,"Gauge locked after cutting");
                Call("FinishSurface");Set("panelWork",false);
                jeep=SaveSystem.Load().yard.garage[0];yard.garage[0]=jeep;Set("onLift",jeep);
                Call("OpenPanelWork");
                Require(jeep.sheetCuts==2&&jeep.sheetGauge==1,"Saved cutting progress");
                AimPatch();AimPatch();
                Require(jeep.sheetCuts==4&&((Mesh)Get("sheetMesh")).vertexCount==25,"Patch formed");
                Debug.Log("PASS custom sheet metal fabrication");
            }
            if(step>=48)Call("WorkRay",new Ray(Vector3.up*500,Vector3.up),false,.4f);
            Sweep(.26f);
            Require(jeep.panelStep==step+1,"Cut, clamp or weld "+step);
            if(step==48)Require(Mathf.Approximately((float)Get("panelHeat"),.11f),"Thicker sheet heat");
        }
        pressure.SetValue(game,0f);
        for(int k=0;k<16;k++)Sweep(.21f);
        Require(jeep.panelStep==92,"Filler without compressed air");
        Sweep(.25f);
        Require(jeep.panelStep==92,"Block dry sander");
        pressure.SetValue(game,120f);
        for(int k=0;k<16;k++)Sweep(.13f);
        Require(jeep.panelStep==108&&jeep.Incomplete,"Coarse sanding");
        for(int k=0;k<8;k++)Sweep(.18f);
        Call("SavePanelCheckpoint");
        Require(SaveSystem.Load().yard.garage[0].panelStep==116,"Fine sanding saved");
        for(int k=0;k<8;k++)Sweep(.18f);
        int zone=jeep.panelZone;
        Require(jeep.panelStep==124&&jeep.Incomplete&&jeep.rust==.4f,"Unsealed repair");
        Set("airSocket",-1);
        Call("StartSpray");
        Require(!(bool)Get("spraying"),"Primer needs hose");
        Set("airSocket",0);
        Call("StartSpray");
        Require((bool)Get("spraying")&&zone==jeep.panelZone,"Primer handoff");
        Call("CycleBlend");
        int blend=jeep.blendChoice;
        Require(blend!=0,"Select adjacent blend");
        Sweep(.15f);
        Require(jeep.coatStep==0,"Fan interlock");
        Call("ToggleExtractor");
        pressure.SetValue(game,120f);
        for(int k=0;k<8;k++)Sweep(.15f);
        Call("SavePanelCheckpoint");
        restored=SaveSystem.Load().yard.garage[0];
        Require(restored.coatStep==8&&restored.panelStep==124&&restored.panelZone==zone,"Mid-primer reload");
        Require(restored.blendChoice==blend,"Saved blend");
        Call("FinishSurface");
        Set("panelWork",false);
        jeep=restored;
        yard.garage[0]=jeep;
        Set("onLift",jeep);
        Call("OpenPanelWork");
        Require((bool)Get("spraying")&&jeep.panelZone==zone&&jeep.coatStep==8,"Resume same spray target");
        Call("CycleBlend");
        Require(jeep.blendChoice==blend,"Blend locked after first pass");
        Call("ToggleExtractor");
        for(int k=0;k<8;k++)Sweep(.15f);
        Require(jeep.sheetCuts==0&&jeep.sheetMarks==0&&jeep.panelStep==0&&jeep.coatStep==16&&Mathf.Approximately(jeep.rust,.3f),"Primer seals once");
        pressure.SetValue(game,120f);
        for(int k=0;k<32;k++)Sweep(.15f);
        Require(jeep.coatStep==48&&jeep.Incomplete&&SaveSystem.Load().yard.garage[0].cureSeconds==12,"Wet clear saved");
        Call("SprayPass",false,false,4f);
        Call("ToggleExtractor");
        Call("SprayPass",false,false,15f);
        Require(jeep.cureSeconds==8&&jeep.Incomplete,"Exhaust paused");
        Call("ToggleExtractor");
        Call("SprayPass",false,false,8f);
        Debug.Log("PASS extraction and clear curing");
        Call("StartSpray");
        Require((bool)Get("spraying")&&!(bool)Get("extractor"),"New booth session starts with fan off");
        Call("ToggleExtractor");
        int priorZone=jeep.panelZone;
        Call("NextWorkPanel");
        Require(jeep.panelZone!=priorZone&&(bool)Get("extractor"),"Panel switch preserves running fan");
        Call("ToggleExtractor");
        Call("NextWorkPanel");
        Require(!(bool)Get("extractor"),"Panel switch preserves stopped fan");
        Call("ToggleExtractor");
        Call("FinishSurface");
        Require(!(bool)Get("extractor"),"Exiting turns off extraction");
        Require(jeep.coatStep==0&&!jeep.Incomplete&&Mathf.Approximately(jeep.rust,.3f),"Base and clear finish");
        Debug.Log("PASS filler, 80 and 180 grit, primer, base and clear");
        jeep.railMm=new[]{-7,2,0,-2};
        Set("panelWork",false);
        var sampleCar=new ProjectCar{model=34,uid=994};
        Set("onLift",sampleCar);
        Set("blackLead",0);Set("redLead",1);
        Require((float)Call("ProbeVoltage")==12.6f,"Battery rest");
        Set("meterLoad",true);
        Require((float)Call("ProbeVoltage")==14.2f,"Alternator charging");
        sampleCar.issues.Add(3);
        Set("blackLead",1);Set("redLead",0);
        Require((float)Call("ProbeVoltage")==-11.7f,"Weak charging reversed probes");
        Set("redLead",1);
        Require((float)Call("ProbeVoltage")==0f,"Same terminal");
        Set("meterLoad",false);Set("blackLead",0);
        Debug.Log("PASS multimeter");
        yard.garage.Add(sampleCar);
        sampleCar.issues.Add(4);
        Call("ScanCodes",false);
        Require(sampleCar.storedCodes==24&&sampleCar.diagnosed==24,"Dual code scan");
        sampleCar.done.Add(3);
        Require((int)Call("ActiveCodes")==16&&sampleCar.storedCodes==24,"History retained");
        Call("ScanCodes",true);
        Require(sampleCar.storedCodes==16&&!sampleCar.done.Contains(4),"Cannot clear active codes");
        Require((string)Get("scannerResult")=="Resolved codes cleared.","OBD clear confirmation");
        sampleCar.done.Add(4);
        Call("ScanCodes",false);
        Require((string)Get("scannerResult")=="Scan complete. No active faults."&&sampleCar.storedCodes==16,"Clean scan retains history");
        sampleCar.done.Remove(4);
        int low=sampleCar.uid%4;
        Set("testMode",0);
        Require((float)Call("Reading",low,true)<140,"Low compression");
        pressure.SetValue(game,75f);
        Call("TestLeak",low);
        Require(sampleCar.leakTested==0,"Insufficient pressure");
        pressure.SetValue(game,120f);
        Call("TestLeak",low);
        Require(sampleCar.leakFailed==(1<<low),"Compression matches leak-down");
        sampleCar.done.Add(4);
        Call("TestLeak",low);
        Require(sampleCar.leakFailed==0&&sampleCar.leakTested!=0,"Verified leak repair");
        Debug.Log("PASS leak-down");
        for(int i=0;i<9;i++){
            Require(!sampleCar.BearingOK(i)&&!sampleCar.FitBearing(i,1),"Gauge first");
            sampleCar.FitBearing(i,0);
            for(int k=0;k<3&&!sampleCar.BearingOK(i);k++)
                sampleCar.FitBearing(i,sampleCar.Clearance(i)<30?-1:1);
            Require(sampleCar.BearingOK(i),"Journal "+i);
        }
        var bench=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sampleCar));
        Require(bench.gauged==511&&bench.BearingOK(8)&&bench.BearingOK(0),"Bearing reload");
        Debug.Log("PASS bearing shells");
        var nextBolt=typeof(GameManager).GetMethod("NextFastener",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        for(int n=1;n<=24;n++){
            var turns=new float[n];
            for(int k=0;k<n;k++){
                int index=(int)nextBolt.Invoke(null,new object[]{turns});
                Require(index>=0&&turns[index]==0,"Unique tightening sequence");
                turns[index]=1;
            }
            Require((int)nextBolt.Invoke(null,new object[]{turns})==-1,"Sequence complete");
        }
        var mount=System.Activator.CreateInstance(typeof(GameManager).GetNestedType("Mount",System.Reflection.BindingFlags.NonPublic),true);
        mount.GetType().GetField("mm").SetValue(mount,17);
        mount.GetType().GetField("name").SetValue(mount,"Main cap 1");
        Set("targetMount",mount);Set("installing",true);Set("impact",false);
        sampleCar.turns=new float[2];
        Set("torqueDial",40);
        Require((float)Call("TightenLimit",0)==.8f&&(float)Call("TightenLimit",1)==0,"Wrong setting and order blocked");
        Set("torqueDial",75);
        Require((float)Call("TightenLimit",0)==1,"Cap target torque");
        Set("impact",true);
        Require((float)Call("TightenLimit",0)==.8f,"Impact cannot finish");
        Set("targetMount",null);Set("impact",false);Set("installing",false);
        Debug.Log("PASS torque and order");
        sampleCar.turns[0]=.8f;
        Require(!sampleCar.OverTorque(0,5)&&sampleCar.OverTorque(0,15)&&sampleCar.extractionStep==2,"Stripped fastener");
        sampleCar.ExtractStep();
        Require(sampleCar.failedBolt==0&&sampleCar.turns[0]==0,"Extractor resets damaged head");
        sampleCar.turns[0]=.8f;
        Require(sampleCar.OverTorque(0,35)&&sampleCar.extractionStep==1,"Snapped fastener");
        var broken=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(sampleCar));
        broken.ExtractStep();
        Require(broken.failedBolt==1&&broken.extractionStep==2,"Pilot drilled after reload");
        broken.ExtractStep();
        Require(broken.failedBolt==0&&broken.turns[0]==0,"Replacement ready");
        Debug.Log("PASS broken bolt extraction");
        sampleCar.issues.Add(0);sampleCar.issues.Add(12);
        yard.baySpills[2]=7;
        Call("SpillTick",12f);
        Require((int)Call("FluidLevel",0)==99&&(int)Call("FluidLevel",1)==99,"Oil and coolant drain");
        Require(SaveSystem.Load().yard.baySpills[0]==1&&yard.baySpills[1]==1,"Puddles persist");
        sampleCar.done.Add(0);sampleCar.done.Add(12);
        Call("SpillTick",12f);
        Require(yard.baySpills[0]==1&&yard.baySpills[1]==1,"Leak stopped");
        Call("AbsorbSpills");
        Require(yard.baySpills[0]==0&&yard.baySpills[1]==0&&yard.baySpills[2]==7&&sampleCar.fluidDeficit==129,"Separate bays and refill");
        Debug.Log("PASS fluid loss and spills");
        yard.garage.Remove(sampleCar);
        Debug.Log("PASS OBD history");
        Set("onLift",jeep);
        var bay=Get("currentBay");
        var center=(Vector3)bay.GetType().GetProperty("Center").GetValue(bay);
        var green=new Ray(center+new Vector3(2.23f,1.44f,.5f),Vector3.back);
        Require((bool)Call("LiftControl",green,true)&&(float)Get("liftGoal")>1.2f,"Green button raises lift");
        Call("MoveInShop",false,.5f);
        Call("OpenRack");
        Require(!(bool)Get("frameMode"),"Rack blocked while raising");
        Call("MoveInShop",false,1f);
        Call("OpenRack");
        Require((bool)Get("frameMode"),"Raised lift opens rack");
        jeep.frameChecks=0;
        for(int i=3;i>0;i--){Set("datum",i);Call("ProbeRail");}
        Require(Call("ExportAlignment")==null,"Incomplete survey blocks report");
        Call("GuideRack");
        Require((int)Get("datum")==0&&jeep.frameChecks==14,"Guide selects missing reading without measuring");
        Call("ProbeRail");
        Set("datum",2);
        Call("GuideRack");
        Require((int)Get("datum")==0&&jeep.railMm[0]==-7,"Guide selects correction without pulling");
        var before=(string)Call("ExportAlignment");
        string report=System.IO.File.ReadAllText(before);
        Require(report.Contains("CORRECTION REQUIRED")&&report.Contains("-7 mm<td>Pull right"),"Failed survey");
        Call("PullRail",1);
        Require(Call("ExportAlignment")==null,"Remeasure after pull");
        Set("datum",1);
        Call("GuideRack");
        Require((int)Get("datum")==0&&jeep.frameChecks==14,"Guide returns to pulled point");
        Debug.Log("PASS guided rack navigation");
        restored=SaveSystem.Load().yard.garage[0];
        Require(restored.frameChecks==14&&restored.railMm[0]==-2,"Pull invalidates only the moved point on disk");
        Call("ProbeRail");
        restored=SaveSystem.Load().yard.garage[0];
        Require(restored.frameChecks==15&&string.Join(",",restored.railMm)=="-2,2,0,-2","Verified survey on disk");
        jeep=restored;
        yard.garage[0]=jeep;
        Set("onLift",jeep);
        var after=(string)Call("ExportAlignment");
        Require(System.IO.File.ReadAllText(after).Contains("<h2>PASS</h2>")&&
            System.IO.File.ReadAllText(before)==report,"Tolerance boundary and preserved original");
        Debug.Log("PASS printable alignment reports");
        Set("frameMode",false);
        Call("OpenGaps");
        Require((bool)Get("gapMode"),"Open panel fit");
        for(int i=0;i<3;i++){
            Set("gapPanel",i);
            int step=jeep.fitMm[i]>0?-1:1;
            int initial=jeep.fitMm[i];
            Call("ShiftPanel",step);
            Require(jeep.fitMm[i]==initial+step,"Move panel "+i);
            for(int j=0;j<3&&jeep.fitMm[i]!=0;j++)Call("ShiftPanel",-System.Math.Sign(jeep.fitMm[i]));
        }
        Require(string.Join(",",SaveSystem.Load().yard.garage[0].fitMm)=="0,0,0","Three balanced gaps saved");
        Set("gapMode",false);
        int initialSpent=jeep.spent;
        game.Data.money=1200;
        jeep.railMm[0]=3;
        Call("StartFrameWeld",jeep);
        Require(Get("work")==null,"Reject distorted chassis");
        jeep.railMm[0]=-2;
        yard.shopPlugs|=1;
        Call("StartFrameWeld",jeep);
        Require(Get("work")==jeep,"Frame jig open");
        Call("EndWeld",false);
        Require(jeep.tubeStage==0&&game.Data.money==1200,"Cancel without charge");
        for(int stage=0;stage<3;stage++){
            Call("StartFrameWeld",jeep);
            for(int side=0;side<2;side++){
                Require(Get("work")==jeep&&(int)Get("sideIndex")==side,"Frame seam ready");
                Set("restartAt",0f);
                var path=(Vector2[])Get("guide");
                Call("WeldTick",path[0],false,false,.06f);
                for(int i=0;i<=40&&Get("work")!=null&&(int)Get("sideIndex")==side;i++)
                    Call("WeldTick",path[i],true,false,.06f);
            }
            Require(jeep.tubeStage==stage+1&&Get("work")==null,"Welded frame stage "+stage);
        }
        var built=SaveSystem.Load().yard.garage[0];
        Require(built.TubeMass==48&&built.tubeStage==3&&built.spent==initialSpent+440,"Frame stages, cost and reload "+built.TubeMass+" / "+built.tubeStage+" / "+(built.spent-initialSpent));
        Debug.Log("PASS six chassis seams and save");
    }

    static void TestClutch(){
        var v=new GameObject("Clutch test").AddComponent<VehicleController>();
        var spec=VehicleCatalog.Get(0);
        var state=new CarState{condition=new[]{1f,1f,1f,1f}};
        v.Build(spec,state);
        var c=new ProjectCar{model=0};
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var type=typeof(VehicleController);
        type.GetField("tuning",flags).SetValue(v,c);
        var wheels=(WheelCollider[])type.GetField("wheels",flags).GetValue(v);
        var step=type.GetMethod("DriveStep",flags);
        float Drive(float throttle){
            step.Invoke(v,new object[]{true,throttle,0f,false,false,.02f});
            return wheels[2].motorTorque/spec.torque;
        }
        Require(Mathf.Abs(Drive(1)-1)<.001f&&v.ClutchSlip==0,"Stock torque");
        c.ToggleLine(1);
        Require(Drive(1)==0,"Disconnected pump blocks wheel torque");
        c.ToggleLine(1);
        Require(Drive(1)>.99f&&v.MountMotion>0,"Reconnected drive and reacting mounts");
        float fullTank=v.Body.mass;
        v.Weigh(0,Vector3.zero);
        float unladen=v.FrontFraction;
        v.Weigh(500,Vector3.back);
        Require(v.Body.mass>fullTank+490&&v.FrontFraction<unladen,"Physical loaded chassis");
        v.Weigh(0,Vector3.zero);
        c.FreshEngine();
        Require(Mathf.Abs(Drive(1)-.65f)<.001f&&!c.RunIn(5,5,1200,true,false),"Fresh engine torque and idle lock");
        Require(c.RunIn(5,0,850,false,false),"Warm idle");
        for(int cycle=0;cycle<2;cycle++){
            Require(!c.RunIn(4,12,4500,true,false),"High RPM ignored");
            c.RunIn(2,12,2000,true,false);
            var savedMotor=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(c));
            Require(savedMotor.runInTime==2&&savedMotor.runInStage==c.runInStage,"Saved break-in");
            Require(c.RunIn(2,12,2000,true,false)&&!c.RunIn(3,12,1800,false,true),"Load and brake lock");
            Require(c.RunIn(3,10,1600,false,false),"Coasting");
        }
        Require(c.runInStage==0&&Mathf.Abs(Drive(1)-1)<.001f,"Full torque restored");
        Debug.Log("PASS engine break-in");
        {
            var legacyCar=JsonUtility.FromJson<ProjectCar>("{}");
            Require(!legacyCar.EngineDead&&legacyCar.Build.Output(4500)==1,"Legacy engine defaults to healthy stock");
            var stockMotor=new EngineBuild();
            var wornRod=new EngineBuild();wornRod.damage[2]=.999f;
            Require(wornRod.Status.Contains("99%")&&wornRod.Ready,"Live rods must not read 100% damage");
            stockMotor.Stress(600,3000,.6f,90,0,0,0,false,false);
            Require(stockMotor.Ready&&stockMotor.Output(3000)==1,"Cruising preserves healthy engine");
            var abuse=new EngineBuild();
            abuse.Stress(20,5700,1,92,.42f,6,0,true,false);
            Require(abuse.damage[2]==1&&abuse.damage[0]==1,"Boost and nitrous can throw stock rods");
            var leanMotor=new EngineBuild();
            leanMotor.Stress(20,5700,1,92,.42f,-12,0,false,false);
            Require(leanMotor.damage[3]==1,"Lean turbo tune destroys pistons");
            var breakInMotor=new EngineBuild();
            breakInMotor.Stress(20,5600,1,88,0,0,0,false,true);
            Require(breakInMotor.damage[1]==1,"Full load during break-in damages crankshaft");
            stockMotor.Stress(16,5500,1,140,0,0,0,false,false);
            Require(stockMotor.Failed==8,"Hot gasket failure");
            var raceMotor=new EngineBuild();
            raceMotor.grade[8]=2;
            raceMotor.Stress(16,5500,1,140,0,0,0,false,false);
            Require(raceMotor.Ready,"Fire ring increases heat tolerance");
            raceMotor.Hurt(11,1);
            Require(raceMotor.damage[7]==1&&raceMotor.damage[3]==1,"Timing failure bends valves and damages pistons");
        }
        {
            var gas=new ProjectCar{nitrousKit=true,bottle=8};
            Require(gas.Inject(true,1,1,0,900)==1&&gas.bottle==8,"Stationary lock");
            Require(gas.Inject(true,1,1,15,3000)>1.34f&&gas.bottle==7,"Nitrous flow");
            gas.coolantC=112;
            Require(gas.Inject(true,1,1,18,3000)==1&&gas.bottle==7,"Thermal interlock");
            gas.coolantC=80;gas.bottle=.5f;
            Require(gas.Inject(true,1,1,15,3000)<1.2f&&gas.bottle==0&&gas.Inject(true,1,1,15,3000)==1,"Finite bottle");
            Debug.Log("PASS nitrous delivery");
        }
        {
            var hotMotor=new ProjectCar{induction=1};
            var cooled=new ProjectCar{induction=1,cooling=2};
            for(int tick=0;tick<100;tick++){
                hotMotor.HeatStep(1,6200,1,26);cooled.HeatStep(1,6200,1,26);
            }
            Require(hotMotor.ThermalPower<.9f&&cooled.ThermalPower==1,"Cooling upgrade");
            for(int tick=0;tick<120;tick++)hotMotor.HeatStep(1,850,0,0);
            Require(hotMotor.ThermalPower==1,"Idle recovery");
            cooled.issues.Add(12);
            for(int tick=0;tick<80;tick++)cooled.HeatStep(1,6200,1,26);
            Require(cooled.coolantC>108,"Leak compromises cooling");
            Debug.Log("PASS thermal model");
        }
        {
            var axleTest=new ProjectCar();
            Require(axleTest.AxleTransfer(300,80,500)==0,"Open differential");
            axleTest.differential=1;
            float bias=axleTest.AxleTransfer(300,80,500);
            Require(bias>0&&bias<250&&axleTest.AxleTransfer(80,300,500)==-bias,"Limited slip bias");
            axleTest.differential=2;
            Require(!axleTest.ToggleLocker(40)&&axleTest.ToggleLocker(5)&&axleTest.AxleTransfer(300,80,500)>bias,"Locker speed gate");
            Require(axleTest.ToggleLocker(0)&&axleTest.AxleTransfer(300,80,500)==0,"Locker release");
            Debug.Log("PASS differentials");
        }
        {
            c.toeSteps=3;c.camberSteps=-4;c.casterSteps=4;
            Drive(0);
            Require(Mathf.Abs(wheels[0].steerAngle-wheels[1].steerAngle-.6f)<.001f,"Mirrored toe");
            Require(wheels[0].sidewaysFriction.stiffness<1&&c.FrontGrip(20)>1,"Camber tradeoff");
            step.Invoke(v,new object[]{true,0f,1f,false,false,.02f});
            Require(v.CurrentSteer<3&&v.CurrentSteer>2,"Caster response");
            c.toeSteps=c.camberSteps=c.casterSteps=0;Drive(0);
            Debug.Log("PASS front alignment");
        }
        {
            var pipe=new ProjectCar{model=34,pipeSize=3,induction=1};
            Require(pipe.ExhaustFactor(1300)<1&&pipe.ExhaustFactor(6000)>1.08f,"Pipe flow");
            pipe.pipeRoute=1;Require(pipe.ExhaustFactor(6000)>1.09f,"Dual exhaust");
            pipe.pipeSize=0;Require(pipe.ExhaustFactor(6000)==1,"Refit stock exhaust");
            Debug.Log("PASS exhaust flow");
        }
        {
            var ecu=new ProjectCar{induction=1};
            float original=ecu.PowerFactor(3500);
            ecu.TrimFuel(1,10);
            Require(ecu.PowerFactor(3500)>original&&ecu.FuelTrim(2350)==5&&ecu.FuelTrim(6000)==0,"ECU interpolation");
            ecu.TrimFuel(2,50);ecu.TrimFuel(0,-50);
            Require(ecu.fuelLow==-10&&ecu.fuelHigh==20,"ECU range");
            Debug.Log("PASS ECU map");
        }
        {
            var boosted=new ProjectCar{model=34,induction=1};
            Require(boosted.PowerFactor(3800)>1.5f&&boosted.PowerFactor(1000)==1,"Turbo spool");
            boosted.induction=2;
            Require(boosted.PowerFactor(1000)>1.25f&&boosted.PowerFactor(6500)<1,"Blower curve");
            c.induction=1;Drive(1);c.induction=0;
            Debug.Log("PASS induction curves");
        }
        {
            var benchCar=new ProjectCar{model=34};
            benchCar.DynoPull();
            float baseline=benchCar.dynoLast[6];
            benchCar.engine=2;benchCar.DynoPull();
            Require(baseline>0&&benchCar.dynoLast[6]>baseline&&benchCar.dynoBase[6]==baseline,"Dyno repeat");
            Require(JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(benchCar)).dynoBase.Length==12,"Dyno save");
            Debug.Log("PASS dyno pulls");
        }
        state.engineLevel=3;
        Require(Mathf.Abs(Drive(1)-1.05f)<.001f&&v.EngineRpm>850,"Factory limit and flare");
        Require(Mathf.Abs(Drive(-1)+.75f*1.05f)<.001f,"Reverse cap");
        Require(Drive(0)==0&&v.ClutchSlip==0,"Coast");
        Require(Mathf.Abs(Drive(.5f)-.77f)<.001f,"Light throttle");
        c.clutch=1;
        Require(Mathf.Abs(Drive(1)-1.35f)<.001f,"Sport");
        c.clutch=2;c.ownedClutches=6;
        Require(Mathf.Abs(Drive(1)-1.54f)<.001f&&v.ClutchSlip==0,"Race");
        c.issues.Add(13);
        Require(Drive(1)<1&&v.ClutchSlip>0,"Fault");
        c.done.Add(13);
        Require(Drive(1)>1.5f&&v.ClutchSlip==0,"Repair");
        var saved=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(c));
        Require(saved.clutch==2&&saved.ownedClutches==6,"Clutch save");
        Debug.Log("PASS clutch wheel torque, RPM, release, repair and save");
    }
    static System.Collections.IEnumerator RoadTest(GameManager game){
        if(!Application.isBatchMode)throw new System.Exception("Batch slot required");
        game.StartNewGame();
        yield return null;
        var wallet=game.Data;
        var y=wallet.yard;
        wallet.money=60000;y.slots=4;
        var c=new ProjectCar{uid=++y.serial,model=0,paint=0x3377aa};
        y.garage.Add(c);
        Require(y.SampleFinish(c,0)&&c.BendHoop(140)&&!c.BendHoop(79),"Bodywork setup");
        game.SaveProgress(false);
        Require(SaveSystem.Load().yard.garage[0].hoopRadius==140,"Hoop persisted");
        Debug.Log("ORDERED 01 paint sample and saved hoop");
        yield return null;
        c.issues.Add(4);c.issues.Add(1);
        y.Fix(wallet,c,4,true);
        Require(c.done.Contains(4)&&c.runInStage!=0,"Engine repair starts break-in");
        Debug.Log("ORDERED 02 engine repair and break-in");
        c.DynoPull();float hp=c.dynoLast[6];c.engine=2;c.DynoPull();
        Require(hp>0&&c.dynoLast[6]>hp,"Tune changes power");
        Debug.Log("ORDERED 03 dyno comparison");
        yield return null;
        var wreck=y.RecoverFind(1);
        Require(wreck!=null&&wreck.UnsafeSalvage&&y.Remediate(wallet,wreck)&&y.Remediate(wallet,wreck),"Remediate salvage");
        Debug.Log("ORDERED 04 recovered and flushed flood wreck");
        y.rain=true;y.seasonShift=3;y.Accumulate(80);
        Require(y.snow>.95f,"Snow accumulation");
        y.seasonShift=0;y.rain=false;y.Accumulate(40);
        Require(y.groundWet>0&&y.snow<1,"Thaw runoff");
        Debug.Log("ORDERED 05 snow and spring runoff");
        y.heavyYard=true;
        var fork=y.OrderPlant(wallet,6);
        Require(fork!=null&&y.RigLoad(wallet,fork,YardEconomy.WorkPoint(-116,36))&&y.RigLoad(wallet,fork,YardEconomy.WorkPoint(-134,36)),"Forklift route");
        game.Dispatch(fork,true);
        for(int i=0;i<8;i++)yield return null;
        Require(game.IsDriving&&game.Car.GetComponentInChildren<HydraulicRig>(),"Playable forklift");
        game.Dispatch(null,false);
        Debug.Log("ORDERED 06 forklift pickup, delivery and dispatch");
        Require(y.BuyLand(wallet,0),"Buy parcel");
        var lot=y.Lots[0];Require(lot.ToggleBay(0,0),"Plan");
        for(int i=0;i<7;i++){
            Require(y.PurchaseKit(wallet,lot,i,i<4?0:1),"Order kit");
            lot.Receive(true);
            Require(i<4?lot.Install(0,i):lot.Connect(0,false)&&lot.Connect(0,true),"Build bay");
        }
        Require(y.StaffSite(wallet,lot,1)&&y.OpenLocation(wallet,0),"Open business");
        Debug.Log("ORDERED 07 commissioned staffed branch");
        yield return null;
        for(int i=0;i<y.tools.Length;i++)y.tools[i]=1;
        var box=y.OrderPart(wallet,c,1);
        float afterPayment=wallet.money;
        y.Fix(wallet,c,1);
        Require(box!=null&&wallet.money==afterPayment&&!c.done.Contains(1)&&y.Pending(c,1)==box,"No second repair charge");
        Require(box!=null&&box.Unpack()&&y.TakePart(box)&&y.StowPart(box,1),"Receive and shelve");
        game.SaveProgress(false);game.ContinueGame();yield return null;
        wallet=game.Data;y=wallet.yard;c=y.garage[0];box=y.Freight[0];
        Require(y.Lots[0].Trading&&y.TakePart(box),"Retrieve after reload");
        box.SetDown(YardEconomy.Shipment.Bench);
        Require(y.InstallOrder(wallet,c,box)&&c.Full,"Install after reload");
        var resale=new ProjectCar{uid=900,model=0,personal=true};
        resale.issues.Add(1);
        y.garage.Add(resale);
        var ticket=y.OrderPart(wallet,resale,1);
        y.Sell(wallet,resale);
        Require(ticket!=null&&y.garage.Contains(resale)&&y.HasOrders(resale),"Sale protects pending shipment");
        resale.personal=false;
        Require(!y.CanCrush(resale)&&y.RefundOrder(wallet,ticket,ticket.Origin)&&y.CanCrush(resale),"Refund unlocks crusher");
        resale.personal=true;
        y.Sell(wallet,resale);
        Require(!y.garage.Contains(resale)&&!y.Freight.Contains(ticket),"Sale after refund");
        {
            var overnight=new YardEconomy{day=1};
            var funds=new SaveData{money=5000,day=1,yard=overnight};
            var late=new ProjectCar{model=0,uid=910,fee=200,due=1};
            var rental=new ProjectCar{model=0,uid=911,rented=true};
            var current=new ProjectCar{model=0,uid=912,fee=200,due=2};
            foreach(var vehicle in new[]{late,rental,current}){
                vehicle.issues.Add(1);
                overnight.garage.Add(vehicle);
                Require(overnight.OrderPart(funds,vehicle,1)!=null,"Order before closing time");
            }
            var keep=overnight.Pending(current,1);
            overnight.Next(funds);
            Require(!overnight.garage.Contains(late)&&!overnight.garage.Contains(rental)&&overnight.garage.Contains(current),"Only departing vehicles leave");
            Require(overnight.Freight.Count==1&&overnight.Pending(current,1)==keep&&funds.money==5000-keep.price+(overnight.eventId==10?112:0),"Refund only departing vehicles");
        }
        Debug.Log("ORDERED 08 shelf, disk reload, fitment, resale and overnight refunds");
        Require(y.TransferCash(wallet,6000,true)&&y.Lease(wallet)&&y.BuyHome(wallet)&&!y.tenant&&y.FurnishHome(wallet,0),"Rental to home");
        Require(y.Enroll(wallet,1)&&y.Dress(wallet,2),"Training and clothing");
        Debug.Log("ORDERED 09 banking, housing, training and clothing");
        game.Dispatch(c,true);
        yield return null;
        game.Car.Teleport(new Vector3(-96,.25f,-80),0);
        game.Car.Body.velocity=Vector3.forward*9;
        var start=game.Car.transform.position;
        for(int i=0;i<90;i++)yield return null;
        Require(Vector3.Distance(start,game.Car.transform.position)>.1f&&c.odometerKm>0,"Moving car records wear");
        c.StrikeCorner(new Vector3(1,0,1),19);c.ToggleLine(1);
        game.SaveProgress(false);game.ContinueGame();
        yield return null;
        var saved=game.Data.yard.Active;
        Require(saved!=null&&!saved.IgnitionLive&&saved.CornerBill(1)>0&&saved.odometerKm>0,"Damage on reload");
        saved.RestoreCorner(1);saved.ToggleLine(1);
        Require(saved.IgnitionLive&&saved.CornerBill(1)==0,"Repair after reload");
        Debug.Log("ORDERED 10 live driving, wear, damage, reload and repair");
        game.Dispatch(saved,true);
        saved.coolantC=140;saved.Build.damage[8]=.99999f;
        for(int frame=0;frame<50&&!saved.EngineDead;frame++)yield return null;
        Require(saved.EngineDead&&game.Car.EngineRpm==0&&!saved.IgnitionLive,"Overheated vehicle stalls in physics");
        Require(GameObject.Find("Head gasket steam")!=null,"Visible gasket failure");
        float oldScale=Time.timeScale;
        Time.timeScale=0;
        yield return new WaitForSecondsRealtime(1.7f);
        yield return null;
        Time.timeScale=oldScale;
        Require(!GameObject.Find("Head gasket steam"),"Steam clears during paused service");
        game.SaveProgress(false);
        Require(SaveSystem.Load().yard.Active.EngineDead,"Failed engine remains disabled on disk");
        Debug.Log("PASS engine stall, steam and persistent destruction");

    }
    static System.Collections.IEnumerator GuardedRun(){
        var pass=RoadTest(GameManager.Instance);
        while(true){
            bool next;
            try{next=pass.MoveNext();}
            catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);yield break;}
            if(!next)break;
            yield return pass.Current;
        }
        Regression();
    }
    static void Check(PlayModeStateChange state){
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
        SessionState.SetBool(Key,false);
        EditorApplication.delayCall+=()=>GameManager.Instance.StartCoroutine(GuardedRun());
    }
    static void Regression(){
        try{
            {
                var yard=new YardEconomy();
                var panel=new ProjectCar{paint=0,roof=-1,rims=0xabcdef};
                Require(yard.SampleFinish(panel,0)&&yard.paintSample==1&&!yard.SampleFinish(panel,1)&&yard.paintSample==1,"Black and bare finishes");
                Require(yard.SampleFinish(panel,3)&&JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(yard)).paintSample==0xabcdf0,"Swatch reload");
                var palette=JsonUtility.FromJson<YardEconomy>("{\"paintSample\":1}");
                Require(palette.StoredSample(0)==1&&palette.StoredSample(1)==0&&palette.StoredSample(2)==0,"Legacy paint sample");
                panel.graphicColor=0xffffff;
                Require(palette.SampleFinish(panel,3,1)&&palette.SampleFinish(panel,2,2)&&!palette.SampleFinish(panel,1,1),"Independent sample slots");
                palette=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(palette));
                Require(palette.StoredSample(0)==1&&palette.StoredSample(1)==0xabcdf0&&palette.StoredSample(2)==0x1000000,"Palette reload");
                panel.roof=0x123456;
                Require(palette.SampleFinish(panel,1,1)&&palette.StoredSample(1)==0x123457&&
                    palette.StoredSample(0)==1&&palette.StoredSample(2)==0x1000000,"Replace only the selected slot");
                Debug.Log("PASS phase 1");
            }
            {
                var order=new ProjectCar{fee=1000};
                Require(order.BreakEvenStep(900)==-2&&order.BreakEvenStep(1001)==1&&order.BreakEvenStep(1201)==5,"Quote boundaries");
                order.quoteStep=order.BreakEvenStep(1101);
                Require(order.ProposedFee==1150&&order.AgreedFee==1000,"Approval unchanged");
                Debug.Log("PASS phase 2");
            }
            {
                var rig=new GameObject("Spring test").AddComponent<VehicleController>();
                var cfg=new CarState{condition=new[]{1f,1f,1f,1f}};
                var chassis=VehicleCatalog.Get(0);
                rig.Build(chassis,cfg);
                rig.FitProject(new ProjectCar{model=0,springTune=1,damperTune=-1});
                var spring=rig.GetComponentInChildren<WheelCollider>().suspensionSpring;
                Require(Mathf.Abs(spring.spring/GameBalance.Spring(chassis,cfg)-1.15f)<.001f&&Mathf.Abs(spring.damper/GameBalance.Damper(chassis,cfg)-.85f)<.001f,"Spring tuning");
                Debug.Log("PASS phase 3");
            }
            {
                var winch=new YardEconomy();
                winch.WinchDuty(9,1);
                Require(winch.winchCutout&&winch.winchHeat==1,"Thermal trip");
                winch.WinchDuty(5,1);
                Require(winch.winchCutout,"Trip latch");
                winch.WinchDuty(4,0);
                Require(!winch.winchCutout,"Restart after cooling");
                Debug.Log("PASS phase 4");
            }
            {
                var sky=new YardEconomy{fogLevel=2,rain=true};
                sky=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(sky));
                sky.ApplyVisibility();
                Require(RenderSettings.fogEndDistance==75&&sky.rain,"Dense fog reload");
                sky.fogLevel=1;sky.ApplyVisibility();
                Require(RenderSettings.fogEndDistance==175,"Mist");
                sky.fogLevel=0;sky.ApplyVisibility();
                Require(RenderSettings.fogStartDistance==70&&RenderSettings.fogEndDistance==385,"Visibility reset");
                Debug.Log("PASS phase 5");
            }
            {
                var yard=new YardEconomy{heavyYard=true,day=3};
                var funds=new SaveData{money=10};
                Require(!yard.CreditFill(funds,3,49)&&yard.contractSoil==0,"Too close");
                yard.CreditFill(funds,1,55);
                yard=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(yard));
                Require(yard.CreditFill(funds,2,50)&&funds.money==360&&!yard.CreditFill(funds,3,80),"Partial loads and payout");
                yard.day++;
                Require(yard.CreditFill(funds,3,60)&&funds.money==710,"Next contract");
                Debug.Log("PASS phase 6");
            }
            {
                var accounts=new YardEconomy{day=1};
                accounts.RecordClose(new ProjectCar{buy=500,spent=100},900);
                accounts.RecordClose(new ProjectCar{fee=400,spent=200},400);
                accounts.RecordClose(new ProjectCar{warrantyOf=1,spent=90},0);
                var row=accounts.ledger[0];
                Require(row.Net==410&&row.sales==1&&row.jobs==1&&row.returns==1,"Ledger net");
                for(int day=2;day<=8;day++){accounts.day=day;accounts.RecordClose(new ProjectCar{spent=10},0);}
                var savedLedger=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(accounts)).ledger;
                Require(savedLedger.Count==7&&savedLedger[6].day==2&&savedLedger[0].Net==-10,"Ledger retention");
                Debug.Log("PASS phase 7");
            }
            CareerChecks(); TestClutch();
            var car=JsonUtility.FromJson<ProjectCar>("{\"bestET\":14.5}");
            car.RecordStrip(0,0);car.RecordStrip(61,0);
            car.RecordStrip(16,120);car.RecordStrip(17,150);
            Require(car.bestET==14.5f&&car.stripTimes.Count==1&&car.stripTimes[0].speed==120,"Legacy PB and slower pass");
            car.RecordStrip(15,124);
            car.gear=1;car.RecordStrip(14.25f,130);
            car.stripReference=1;
            var saved=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(car));
            Require(saved.stripTimes.Count==2&&saved.stripReference==1&&saved.bestET==14.25f,"Save reload");
            var a=saved.stripTimes[0];var b=saved.stripTimes[1];
            Require(a.speed==124&&a.Difference(b).EndsWith("slower")&&b.Difference(a).EndsWith("faster")&&a.Difference(a)=="Tied","Comparison");
            for(int i=0;i<VehicleController.Boxes.Length;i++)for(int j=0;j<3;j++){
                saved.transmission=i;saved.gear=j;saved.RecordStrip(18,100);
            }
            Require(saved.stripTimes.Count==12&&car.stripTimes.Count==2,"All combinations and isolation");
            foreach(var run in saved.stripTimes)Require(run.Setup.Length>0,"Label");
            Debug.Log("PASS strip comparisons in Play Mode");
            EditorApplication.Exit(0);
        }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
    }
}
