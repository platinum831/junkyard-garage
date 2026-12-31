using System;
using System.Linq;
using UnityEngine;

namespace JunkyardGarage
{
    public sealed partial class GameManager
    {
        YardEconomy Y => Data.yard;
        YardCatalog Catalog => YardCatalog.Get;
        int page,selection,paintTarget;
        string goalText="20000",customHex="E65E34";
        bool sandbox;
        float scroll;
        ProjectCar previewCar;
        YardFleet preview;
        Camera studio;
        RenderTexture image;
        Material floorFinish;
        static readonly string[] Pages={"Junkyard","My bays","Customers","Tools","Crew","Business","Custom shop","Town","Achievements","Settings"};
        static readonly string[] Benefits={"Repair cost -6%","Resale +8%","Restored resale +8%","Parts cost -8%","Daily free repair","Customer fees +10%","One more offer","Daily income","More wrecks","Custom sales +10%","Repairs -4%"};
        static readonly string[] KitNames={"Spoiler","Hood scoop","Wheels","Skirts","Roof rack","Bull bar","Diffuser","Fenders","Vents","Light bar","Mud flaps","Tow hooks","Rear wing","Roof sign","Bed box","Tool rack","Bed lights","Seats","Steering wheel","Dashboard"};
        static readonly Color Ink=new Color32(19,25,31,255), Slate=new Color32(36,46,55,255), Orange=new Color32(255,166,68,255), Ivory=new Color32(245,239,222,255), Sea=new Color32(98,220,182,255), Fog=new Color32(175,191,201,255);
        GUIStyle label;
        bool showroom;
        int showIndex;
        float azimuth=-51, elevation=14,zoom=1.56f;
        ProjectCar demo;
        public void ShowFleet(){
            OpenSetup();showroom=true;PickModel(13);
        }
        void PickModel(int id){
            showIndex=(id+Catalog.cars.Length)%Catalog.cars.Length;
            demo=new ProjectCar{model=showIndex,clean=true};
            if(showIndex==61){demo.cage=4;demo.paint=0x193754;}
            if(showIndex==13){demo.paint=0x175899;demo.kit[2]=3;}
            ClearPreview();
        }
        public void OpenSetup(){tutorialOffer=false;showroom=false;Mode=GameMode.Setup;UI.ShowMode(Mode);sandbox=false;goalText="20000";scroll=0;}
        public void OpenBusiness(int tab=0)
        {
            if(Y==null)return;
            if(tab==1)workshop=0;
            if(payload!=null)StoreTrailer();Mode=GameMode.Business;PauseForPanel();UI.ShowMode(Mode);Page(tab);
        }
        void Page(int i){page=i;selection=0;scroll=0;paintTarget=0;}
        void PanelInput(){
            if(tutorialOffer){if(GameKeys.Down(KeyCode.Escape))tutorialOffer=false;return;}
            if(practicing){PracticeInput();return;}
            if(onLift!=null){ShopInput();return;}
            if(work!=null){WeldingInput();return;}
            if(Mode==GameMode.Business&&Y.Decision)return;
            if(GameKeys.Down(KeyCode.Escape)||(Mode==GameMode.Business&&GameKeys.Down(KeyCode.B)&&!(page==3&&stockScreen&&GUIUtility.keyboardControl!=0)))LeaveDesk();
        }
        void LeaveDesk(){
            ClearPreview();
            if(Mode==GameMode.Setup){showroom=false;Mode=GameMode.MainMenu;UI.ShowMode(Mode);return;}
            SaveProgress(false);ResumeGameplay();RefreshTown();
        }
        bool BusinessInput(){
            if(Y==null)return false;
            if(haul>=0||GameKeys.Down(KeyCode.F)&&NearbyTruck()>=0)return false;
            if(entrant!=null){RunStrip();return false;}
            if(HelpDriver(Time.deltaTime))return true;
            if(PumpControl()||RollbackInput())return true;
            if(ClaimNearby()||WinchInput())return true;CustomerRoadTest();
            if(BayControls())return true;
            if(Y.Decision){OpenBusiness();return true;}
            if(GameKeys.Down(KeyCode.P)&&payload==null){
                lifeScreen=phoneOpen=true;OpenBusiness(7);return true;
            }
            if(GameKeys.Down(KeyCode.B)){OpenBusiness();return true;}
            if(driving&&Y.Active!=null&&Y.Active.differential==2&&GameKeys.Down(KeyCode.K)){
                if(Y.Active.ToggleLocker(Car.SpeedKmh)){
                    UI.ShowToast(Y.Active.locker?"Rear differential locked":"Rear differential open",2);
                    SaveProgress(false);
                }else UI.ShowToast("Slow to 10 km/h to switch the locker.",2);
                return true;
            }
            if(driving&&GameKeys.Down(KeyCode.J)){Hitch();return true;}
            if(driving&&GameKeys.Down(KeyCode.L)){LoadMachine();return true;}
            return TownInput();
        }
        public void PrepareProject(ProjectCar c){
            Spec=JsonUtility.FromJson<VehicleSpec>(JsonUtility.ToJson(VehicleCatalog.Get(YardFleet.Class(c))));
            Spec.displayName=c.Name;
            // Keep the chassis and axles behind the cutting edge when working up to a truck.
            if(c.model==16){Spec.length=2.22f;Spec.wheelBase=1.392f;Spec.track=1.69f;}
            if(c.model==11){Spec.length=2.36f;Spec.wheelBase=1.425f;Spec.track=1.56f;}
            if(c.model==21){Spec.length=4.14f;Spec.wheelBase=2.57f;Spec.track=1.8f;}
            float health=c.Full?1:.35f+.65f*c.done.Count/Mathf.Max(1,c.issues.Count);
            var state=new CarState{engineLevel=Math.Min(3,c.engine),condition=new[]{health,health,health,health}};
            Car.Build(Spec,state);Car.FitProject(c);
        }
        ProjectCar roadJob;
        Vector3 lastRoadPoint;
        float roadMetres;
        bool reachedSpeed,stopPrompt;
        void CustomerRoadTest(){
            var c=Y.Active;
            if(!driving||c==null||!c.Job||c.roadVerified||!c.Full||c.Incomplete||trailerBody){
                roadJob=null;return;
            }
            Vector3 p=Car.transform.position;
            float step=GameBalance.FlatDistance(lastRoadPoint,p);
            lastRoadPoint=p;
            if(roadJob!=c||step>Mathf.Max(2,Car.Body.velocity.magnitude*Time.deltaTime*2+1)){
                roadJob=c;roadMetres=0;reachedSpeed=stopPrompt=false;
                UI.ShowToast("Road test   /   Drive 100 m, reach 30 km/h, then stop.",4);return;
            }
            if(Car.SpeedKmh>=30)reachedSpeed=true;
            if(Car.SpeedKmh>3)roadMetres+=step;
            if(roadMetres<100||!reachedSpeed)return;
            if(!stopPrompt){stopPrompt=true;UI.ShowToast("Road test   /   Come to a full stop.",4);}
            if(Car.Body.velocity.magnitude>.35f)return;
            c.roadVerified=true;roadJob=null;SaveProgress(false);
            UI.ShowToast("Road test passed. Return to My bays for handover.",4);
        }
        public void Dispatch(ProjectCar c,bool drive){
            roadJob=null;
            if(drive&&c!=null&&c.EngineDead){UI.ShowToast("Engine failure. Rebuild on the stand first.",3);return;}
            if(c!=null&&c.UnsafeSalvage){UI.ShowToast("Inspect and treat this find in My bays first.",3);return;}
            if(c!=null&&!c.RoadLegal){UI.ShowToast("Salvage title. Pass inspection in My bays → Service.",3);return;}
            if(c!=null&&c.Incomplete){UI.ShowToast("Reassemble this vehicle in Bay 01 first.",3);return;}
            if(driving)ExitCar();
            Y.active=c==null?-1:c.uid;
            Spec=VehicleCatalog.Get(Data.vehicleIndex);SpawnCar();
            Car.Teleport(c!=null&&c.Type.c?new Vector3(-144,.1f,19):BaySpawn(),GameBalance.BayYaw);
            Player.Teleport(GroundPoint(GameBalance.PlayerStart.x,GameBalance.PlayerStart.z),0);
            if(drive)EnterCar();else Cam.SetMode(CameraMode.Foot);
            LeaveDesk();
        }
        void ClearPreview(){
            crusherCar=null;pressStroke=0;
            if(preview){preview.gameObject.SetActive(false);Destroy(preview.gameObject);}
            previewCar=null;
            if(studio)studio.enabled=false;
        }
        void OnDestroy(){
            ClearGround();
            if(pileShape)Destroy(pileShape);
            if(dirtMesh)Destroy(dirtMesh);
            if(earthMaterial)Destroy(earthMaterial);
            if(studio)studio.targetTexture=null;
            if(image){image.Release();Destroy(image);}
            if(outline)Destroy(outline);
            if(room)Destroy(room);
            ReleaseTools();
            if(arcClip)Destroy(arcClip);
            ClearBooth();
            if(tone)Destroy(tone);
            if(floorFinish)Destroy(floorFinish);
        }
        void Preview(ProjectCar c){
            if(c==null){ClearPreview();return;}
            EnsureStudio();
            DrawPreview(c);
        }
        void EnsureStudio(){
            if(studio==null){
                studio=new GameObject("Workshop preview").AddComponent<Camera>();
                studio.transform.SetParent(transform,false);
                image=new RenderTexture(1536,864,24){antiAliasing=4};
                studio.targetTexture=image;studio.fieldOfView=34;studio.clearFlags=CameraClearFlags.SolidColor;
                studio.backgroundColor=Slate;studio.farClipPlane=45;
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name="Showroom cyclorama";floor.transform.SetParent(transform,false);
                floor.GetComponent<Collider>().enabled=false;
                floor.transform.position=new Vector3(0,599.99f,0);floor.transform.localScale=Vector3.one*10;
                floorFinish=new Material(Resources.Load<Shader>("Shaders/StudioFloor"));
                floor.GetComponent<Renderer>().sharedMaterial=floorFinish;
                var lamp=new GameObject("Studio lamp").AddComponent<Light>();
                lamp.transform.SetParent(studio.transform,false);lamp.range=16;lamp.intensity=1.28f;lamp.transform.localPosition=new Vector3(-3,4,0);
            }
        }
        void DrawPreview(ProjectCar c){
            if(c!=previewCar||!preview){
                ClearPreview();previewCar=c;
                preview=YardFleet.Create(c,transform);
                preview.transform.position+=new Vector3(0,600,0);
                var s=VehicleCatalog.Get(YardFleet.Class(c));
                floorFinish.SetVector("_Size",new Vector4(s.width/2,s.length/2,s.track/s.width,s.wheelBase/s.length));
                studio.enabled=true;
            }
            if(crusherCar!=null&&(workshop!=0||page!=1)){crusherCar=null;pressStroke=0;}
            preview.transform.localScale=new Vector3(1,crusherCar==c?1-.26f*pressStroke:1,1);
            var bounds=preview.GetComponent<Renderer>().bounds;
            float radius=Mathf.Max(bounds.size.z,2,bounds.size.y*1.63f);
            var offset=Quaternion.Euler(0,-59f+Mathf.Sin(Time.unscaledTime*.35f)*26f,0)*new Vector3(.18f,.36f,1.33f);
            if(showroom){
                studio.fieldOfView=26;
                offset=Quaternion.Euler(0,azimuth,0)*Quaternion.Euler(-elevation,0,0)*Vector3.forward*zoom;
            }else studio.fieldOfView=34;
            studio.transform.position=bounds.center+offset*radius;
            studio.transform.LookAt(bounds.center);
            if(showroom)GUI.DrawTexture(new Rect(38,107,1040,585),image);
            else GUI.DrawTexture(new Rect(935,178,450,253),image);
        }
        void Block(float x,float y,float w,float h,Color color){
            GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void TextAt(float x,float y,float w,string text,int size=18,Color? color=null,float h=36){
            if(!GameKeys.editing&&(onLift!=null||Mode==GameMode.Playing))text=GameKeys.Hint(text,KeyContext);
            label.fontSize=size;label.normal.textColor=color??Ivory;label.alignment=TextAnchor.MiddleLeft;
            if((onLift!=null||work!=null)&&!GameKeys.editing){
                label.normal.textColor=new Color(0,0,0,.85f);
                GUI.Label(new Rect(x+1,y+2,w,h),text,label);
                label.normal.textColor=color??Ivory;
            }
            GUI.Label(new Rect(x,y,w,h),text,label);
        }
        bool Btn(float x,float y,float w,string text,bool primary=false,bool enabled=true,float h=42){
            var r=new Rect(x,y,w,h);
            bool hover=enabled&&r.Contains(Event.current.mousePosition);
            Block(x,y,w,h,!enabled?new Color(.12f,.15f,.18f):hover?Sea:primary?Orange:Slate);
            label.fontSize=17;label.alignment=TextAnchor.MiddleCenter;
            label.normal.textColor=!enabled?Color.gray:hover||primary?Ink:Ivory;
            GUI.Label(r,text,label);
            return enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Row(ref float top,string name,string note,string action,Action apply,bool enabled=true){
            Block(0,top,641,1,Slate);TextAt(3,top+5,435,name,19);
            TextAt(3,top+33,437,note,15,Fog,34);
            if(Btn(444,top+13,190,action,false,enabled)){
                apply();Changed();GUIUtility.ExitGUI();
            }
            top+=76;
        }
        void Changed(){
            if(Y.Active!=null && Car!=null){
                Car.FitProject(Y.Active);
                if(Cam.Mode==CameraMode.CarFirst)Car.SetFirstPersonCamera(true);
            }
            ClearPreview();Y.Check(Data);PlayerPrefs.Save();SaveProgress(false);PlayShopSound();
        }
        void OnGUI(){
            if(GameKeys.editing){DrawKeyboard();return;}
            if(Mode==GameMode.Playing&&Y!=null&&Y.needsEnabled)
                GUI.Box(new Rect(Screen.width*.5f-145,105,290,28),"Hunger "+Mathf.RoundToInt(Y.hunger)+"%   /   Fatigue "+Mathf.RoundToInt(Y.fatigue)+"%");
            if(Mode==GameMode.Playing&&Y!=null&&Y.gps>0&&Player){
                var gpsOrigin=driving&&Car?Car.transform.position:Player.transform.position;
                var diff=PhonePoint(Y.gps)-gpsOrigin;
                float bearing=Vector3.SignedAngle(Vector3.forward,new Vector3(diff.x,0,diff.z),Vector3.up);
                string compass=new[]{"N","NE","E","SE","S","SW","W","NW"}[(Mathf.RoundToInt(bearing/45)+8)%8];
                GUI.Box(new Rect(Screen.width*.5f-145,74,290,30),"GPS / "+PhoneLabels[Y.gps]+" / "+compass+" "+Mathf.RoundToInt(GameBalance.FlatDistance(gpsOrigin,PhonePoint(Y.gps)))+" m");
            }
            if(Mode==GameMode.Playing && GameKeys.Held(KeyCode.M)){CountyMap();return;}
            if(Mode==GameMode.Playing){if(!driving&&NearbyBay()!=null)GUI.Label(new Rect(Screen.width*.5f-5,Screen.height*.5f-10,20,20),"+");TimingBoard();SoilHud();WinchHud();
                if(assistTime>0)GUI.Box(new Rect(Screen.width/2-110,100,220,32),"Jump start   "+Mathf.FloorToInt(100*assistTime/3)+"%");
                return;}
            if(Mode!=GameMode.Business&&Mode!=GameMode.Setup)return;
            if(label==null)label=new GUIStyle(GUI.skin.label){wordWrap=true,padding=new RectOffset()};
            if(onLift==null&&work==null)Block(0,0,Screen.width,Screen.height,Ink);
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*scale)/2,(Screen.height-900*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            if(practicing){DrawPractice();return;}
            if(onLift!=null){DrawShop();return;}
            if(work!=null){DrawWeld();return;}
            Block(0,0,1440,900,Ink);Block(0,0,1440,6,Orange);
            TextAt(47,27,400,"JUNKYARD  /  GARAGE",27,Orange);
            if(Mode==GameMode.Setup){if(showroom)Showroom();else SetupView();return;}
            TextAt(420,26,330,"DAY "+Data.day+"   /   "+Catalog.stages[Y.rank].n.ToUpperInvariant(),19);
            TextAt(765,26,270,Y.points+" PTS    /    $"+(int)Data.money,22,Sea);
            if(Y.Decision){
                TextAt(270,200,900,Y.News.t,40,Orange,70);
                TextAt(270,300,900,Y.News.x,24,Ivory,130);
                if(Btn(270,485,390,Y.News.choice.yes,true)){Y.Choose(Data,true);Changed();GUIUtility.ExitGUI();}
                if(Btn(689,485,390,Y.News.choice.no)){Y.Choose(Data,false);Changed();GUIUtility.ExitGUI();}
                return;
            }
            if(Btn(1045,23,154,"End day")){
                Y.Slept(8);
                Data.hour=7.5f;bool hadProject=Y.Active!=null;Y.Next(Data);
                if(hadProject&&Y.Active==null){Dispatch(null,false);OpenBusiness();}
                Page(0);Changed();GUIUtility.ExitGUI();
            }
            if(Btn(1210,23,178,"Return to town",true)){LeaveDesk();GUIUtility.ExitGUI();}
            Block(40,87,1350,1,Slate);
            for(int i=0;i<Pages.Length;i++)if(Btn(42,117+55*i,180,Pages[i],page==i)){Page(i);ClearPreview();GUIUtility.ExitGUI();}
            if(Btn(42,713,180,"Fleet tuning")){
                if(Y.active!=-1)Dispatch(null,false);
                ClearPreview();OpenGarage();GUIUtility.ExitGUI();
            }
            if(Btn(42,765,180,"Delivery board")){ClearPreview();OpenJobs();GUIUtility.ExitGUI();}
            TextAt(260,108,650,Pages[page],31,Ivory,48);
            TextAt(935,108,460,Y.won?"CAREER COMPLETE":Y.goal==0?"SANDBOX":"CAREER   /   $"+Y.goal+" + TOWN SHOP",20,Y.won?Sea:Orange,46);
            ProjectCar car=null;
            var list=page==0?Y.lot:page==2?Y.offers:Y.garage;
            if(page<=2&&list.Count>0){
                selection=Mathf.Clamp(selection,0,list.Count-1);car=list[selection];
                for(int i=0;i<list.Count;i++)if(Btn(260+i*78,170,70,(i+1).ToString("00"),selection==i)){
                    selection=i;scroll=0;GUIUtility.ExitGUI();
                }
            }
            Preview(car);
            if(enterFromYard){
                enterFromYard=false;
                if(page==1&&car!=null&&car!=Y.Active){EnterShop(car);GUIUtility.ExitGUI();}
            }
            if(car!=null){
                TextAt(935,440,460,car.Name,25,Ivory,43);
                TextAt(935,485,460,car.Job?car.owner+"   /   "+car.kind+"   /   Due day "+car.due:
                    "Resale $"+Y.Price(car)+"   /   Invested $"+(car.buy+car.spent),18,Sea);
                TextAt(935,523,455,string.Join(", ",car.issues.Except(car.done).Select(i=>KnownFault(car,i)?Catalog.problems[i].l:Complaints[i])),16,Fog,60);
            }else{
                TextAt(935,177,440,"SHOP REPORT",20,Sea);
                TextAt(935,222,450,Y.RoadCount+" / "+Y.slots+" road bays    /    "+Y.MachineCount+" machines");
                TextAt(935,265,445,Y.sold+" vehicles sold    /    "+Y.contracts+" jobs delivered");
                TextAt(935,312,450,Y.repairs+" repairs    /    "+Y.goals+" goals met");
                if(Y.rank<4){
                    var n=Catalog.stages[Y.rank+1];
                    TextAt(935,363,450,"Next rank   /   "+n.n+"\nDay "+n.day+" and "+n.earn+" points earned",18,Orange,70);
                }
                TextAt(935,456,450,"F   Get in or out     /     C   Camera\nE   Interact     /     B   Business\nWASD   Move or drive     /     Space   Handbrake",17,Fog,110);
            }
            var goal=Catalog.daily[Y.daily];
            TextAt(935,601,450,Y.dailyDone?"DAILY GOAL COMPLETE":"DAILY GOAL    /    +$"+goal.r,18,Sea);
            TextAt(935,641,452,goal.d+"    "+Y.today[Y.daily]+" / "+goal.n,19);
            TextAt(935,690,450,Y.News?.x??"New stock and customer jobs arrive each morning.",17,Fog,75);
            Block(260,807,1125,57,Slate);TextAt(276,812,1095,Y.message,17,Ivory,46);
            float start=page<=2?228:173;
            var view=new Rect(260,start,661,610-(start-173));
            var pos=GUI.BeginScrollView(view,new Vector2(0,scroll),new Rect(0,0,641,Mathf.Max(view.height,contentHeight)));
            scroll=pos.y;float y=0;
            DrawSection(ref y,car);
            contentHeight=y+12;GUI.EndScrollView();
        }
        float contentHeight;
        void Showroom(){
            TextAt(451,24,610,"SHOWROOM    /    "+(showIndex+1).ToString("00")+"   OF   "+Catalog.cars.Length,20,Sea);
            if(Btn(1220,24,175,"Main menu")){LeaveDesk();GUIUtility.ExitGUI();}
            var e=Event.current;
            if(e.type==EventType.KeyDown&&(e.keyCode==GameKeys.Bound(KeyContext,KeyCode.LeftArrow)||e.keyCode==GameKeys.Bound(KeyContext,KeyCode.RightArrow))){
                PickModel(showIndex+(e.keyCode==GameKeys.Bound(KeyContext,KeyCode.LeftArrow)?-1:1));e.Use();
            }
            if(new Rect(38,107,1040,585).Contains(e.mousePosition)){
                if(e.type==EventType.MouseDrag){
                    azimuth+=e.delta.x*.45f;elevation=Mathf.Clamp(elevation+e.delta.y*.3f,3,75);e.Use();
                }
                if(e.type==EventType.ScrollWheel){zoom=Mathf.Clamp(zoom+e.delta.y*.04f,.77f,2.7f);e.Use();}
            }
            Preview(demo);
            TextAt(47,709,705,demo.Name,34,Ivory,56);
            TextAt(48,773,960,"Drag to orbit   /   Scroll to zoom   /   Arrow keys to browse    /    Preview only",18,Fog);
            if(Btn(733,715,151,"Previous"))PickModel(showIndex-1);
            if(Btn(898,715,177,"Next model",true))PickModel(showIndex+1);
            TextAt(1107,107,280,"BODY COLOR",18,Sea);
            for(int i=0;i<Catalog.paints.Length;i++){
                int col=Catalog.paints[i].c;
                var r=new Rect(1108+57*(i%5),158+46*(i/5),48,36);
                Block(r.x,r.y,r.width,r.height,YardFleet.Tint(col));
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){demo.paint=col;ClearPreview();}
            }
            int[] picks={0,13,17,5,43,57,11,61};
            for(int i=0;i<picks.Length;i++)if(Btn(1108,354+51*i,273,Catalog.cars[picks[i]].n,showIndex==picks[i]))PickModel(picks[i]);
            if(Btn(1108,777,273,"Reset view")){azimuth=-51;elevation=14;zoom=1.56f;PickModel(showIndex);}
        }
        bool startRental=true;
        void SetupView(){
            if(tutorialOffer){DrawOffer();return;}
            TextAt(75,122,1100,"Build your garage",44,Ivory,64);
            TextAt(77,203,1170,"Buy wrecks, repair and upgrade them, then sell for profit. Career also requires Town Shop rank.",22,Fog);
            if(Btn(78,285,205,"Career",!sandbox))sandbox=false;
            if(Btn(299,285,205,"Sandbox",sandbox))sandbox=true;
            if(!sandbox){
                TextAt(550,285,142,"Cash goal",18);
                goalText=GUI.TextField(new Rect(675,287,140,38),goalText,8);
                int[] targets={10,20,50,100};
                for(int i=0;i<4;i++)if(Btn(840+i*122,285,110,"$"+targets[i]+"k"))goalText=(targets[i]*1000).ToString();
            }
            if(Btn(78,338,775,startRental?"Start in apartment / first day free, then $35 from personal":"Start at garage / no lease",startRental))startRental=!startRental;
            int amount;bool valid=int.TryParse(goalText,out amount)&&amount>0;
            for(int i=0;i<4;i++){
                float x=77+325*i;
                Block(x,392,303,285,Slate);TextAt(x+20,418,260,YardEconomy.Starts[i],26,Orange);
                TextAt(x+20,474,263,i==3?"Gravel driveway":(3-i)+" bay garage",19);
                TextAt(x+20,514,265,YardEconomy.Pts[i]+" pts    /    "+YardEconomy.Unlocked[i]+" tools",18,Fog);
                if(Btn(x+17,596,269,"Start with $"+YardEconomy.Cash[i],true,sandbox||valid,55)){
                    OfferPractice(i,sandbox?0:amount);GUIUtility.ExitGUI();
                }
            }
            TextAt(78,726,1130,SaveSystem.HasSave?"Starting replaces your current save. Achievements carry over.":"Choose a starting setup. Your goal is fixed for this game.",19,Sea);
            if(Btn(76,802,175,"Back"))LeaveDesk();
        }
    }
}









