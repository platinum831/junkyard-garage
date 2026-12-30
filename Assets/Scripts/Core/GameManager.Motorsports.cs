using UnityEngine;

namespace JunkyardGarage {
 public sealed partial class GameManager {
    const float StripStart=-214f,Quarter=402.336f;
    const int Allowance=3000;
    ProjectCar entrant;
    YardFleet rival;
    float greenAt,rivalTime,toastUntil;
    string raceReport;
    int rack;
    static bool Reusable(int i)=>i!=0&&i!=5&&i!=6&&i!=7;
    static readonly string[] InductionNames={"Natural aspiration","Turbocharger","Supercharger"};
    int BoostPrice(ProjectCar c,int id)=>id==0||(c.ownedBoost&(1<<id))!=0?0:id==1?850:1050;
    bool FitBoost(ProjectCar c,int id){
        if(id<0||id>2||id==c.induction||!CanSwap(c))return false;
        int price=BoostPrice(c,id);
        if(price>0&&!Y.Pay(Data,price,c))return false;
        c.ownedBoost|=1<<id;c.induction=id;return true;
    }
    int pipeDraft=1,routeDraft;
    void DrawDyno(ref float y,ProjectCar c){
        Row(ref y,"ENGINE DYNO   /   Simulated crank output","Park and assemble the vehicle before testing.","Run pull",()=>c.DynoPull(),CanSwap(c));
        if(c.dynoLast!=null&&c.dynoLast.Length==12&&c.dynoBase!=null&&c.dynoBase.Length==12){
            for(int graph=0;graph<2;graph++){
                float Value(float[] data,int i)=>data[i]*(graph==0?1:(1000+500*i)/7121f);
                float peak=0,prior=0;
                for(int i=0;i<12;i++){
                    peak=Mathf.Max(peak,Value(c.dynoLast,i));prior=Mathf.Max(prior,Value(c.dynoBase,i));
                }
                TextAt(0,y,632,(graph==0?"Torque   Nm":"Power   hp")+"     Peak "+peak.ToString("F0")+"     Baseline "+prior.ToString("F0")+"     Change "+(peak-prior).ToString("+0;-0;0"),17,Sea);
                y+=42;
                for(int i=0;i<12;i++){
                    float x=i*52,scale=94/Mathf.Max(1,peak,prior);
                    float a=Value(c.dynoBase,i)*scale,b=Value(c.dynoLast,i)*scale;
                    Block(x,y+95-a,18,a,Fog);Block(x+19,y+95-b,19,b,graph==0?Sea:Orange);
                    if(i%2==0)TextAt(x,y+95,87,(1000+500*i).ToString(),14,Fog);
                }
                y+=140;
            }
            Row(ref y,"1000–6500 rpm   /   500 rpm steps","Grey bars show your stored baseline.","Set baseline",()=>c.dynoBase=(float[])c.dynoLast.Clone());
        }
        Note(ref y,"INDUCTION   /   Removed kits stay in storage");
        for(int i=0;i<3;i++){
            int id=i,price=BoostPrice(c,id);
            Row(ref y,InductionNames[id],id==1?"Boost rises from 1700 to 3800 rpm":id==2?"Immediate low-speed torque":"Factory intake",
                c.induction==id?"Installed":price==0?"Fit":"Fit $"+price,()=>FitBoost(c,id),CanSwap(c)&&c.induction!=id&&Data.money>=price);
        }
        Note(ref y,"ECU   /   Fuel trim blends between RPM points. Compare pulls after each change.");
        for(int i=0;i<3;i++){
            int band=i;
            TextAt(0,y,280,new[]{"1200","3500","6000"}[i]+" rpm   "+c.FuelBand(i).ToString("+0;-0;0")+"%");
            for(int j=0;j<3;j++)if(Btn(283+118*j,y,112,new[]{"−1%","+1%","Reset"}[j],false,CanSwap(c))){
                c.TrimFuel(band,j==2?-c.FuelBand(i):j==0?-1:1);Changed();GUIUtility.ExitGUI();
            }
            y+=51;
        }
        string[] routes={"Rear","Dual rear","Side exit"};
        string[] sizes={"Stock","50 mm","63 mm","76 mm"};
        Note(ref y,"EXHAUST    /    "+sizes[c.pipeSize]+(c.pipeSize==0?"":"   "+routes[c.pipeRoute]));
        for(int i=0;i<4;i++)if(Btn(i*159,y,153,sizes[i],pipeDraft==i))pipeDraft=i;
        y+=49;
        if(pipeDraft!=0){
            for(int i=0;i<3;i++)if(Btn(i*212,y,205,routes[i],routeDraft==i))routeDraft=i;
            y+=49;
        }
        int pipeCost=pipeDraft==0?0:80+pipeDraft*55+(routeDraft==1?95:0);
        Row(ref y,"Cut, bend and fit pipe","Larger tubes trade low-end pull for flow.",
            pipeDraft==0?"Refit stock":"Build $"+pipeCost,()=>{
                if(pipeCost==0||Y.Pay(Data,pipeCost,c)){c.pipeSize=pipeDraft;c.pipeRoute=pipeDraft==0?0:routeDraft;}
            },CanSwap(c)&&Data.money>=pipeCost&&(c.pipeSize!=pipeDraft||pipeDraft!=0&&c.pipeRoute!=routeDraft));
        Note(ref y,"FRONT ALIGNMENT    /    Negative camber adds corner grip. Toe-in is positive.");
        for(int i=0;i<3;i++){
            int value=i==0?c.camberSteps:i==1?c.casterSteps:c.toeSteps;
            float degrees=i==0?.5f*value:i==1?5+.5f*value:.1f*value;
            TextAt(0,y,266,new[]{"Camber","Caster","Toe per wheel"}[i]+"   "+degrees.ToString("F1")+"°");
            for(int j=0;j<3;j++)if(Btn(278+j*121,y,114,new[]{"−","+","Stock"}[j],false,CanSwap(c))){
                int step=j==2?0:Mathf.Clamp(value+(j==0?-1:1),i==2?-5:-8,i==0?4:i==2?5:8);
                if(i==0)c.camberSteps=step;else if(i==1)c.casterSteps=step;else c.toeSteps=step;
                Changed();GUIUtility.ExitGUI();
            }
            y+=52;
        }
        Note(ref y,"REAR DIFFERENTIAL   /   K toggles the locker below 10 km/h.");
        for(int i=0;i<3;i++){
            int id=i,price=id==0||(c.ownedDiff&(1<<i))!=0?0:id==1?420:690;
            Row(ref y,new[]{"Open","Limited slip","Selectable locker"}[i],
                i==0?"Free wheel speed difference":i==1?"Bias drive away from wheelspin":c.locker?"Locked":"Unlocked",
                i==c.differential?"Installed":price==0?"Fit":"Fit $"+price,()=>{
                    if(price==0||Y.Pay(Data,price,c)){c.differential=id;c.locker=false;c.ownedDiff|=1<<id;}
                },CanSwap(c)&&id!=c.differential&&Data.money>=price);
        }
        int coolPrice=c.cooling==0?220:390;
        Row(ref y,"Cooling   /   "+new[]{"Factory","Twin fans","Alloy radiator + fans"}[c.cooling],
            Mathf.RoundToInt(c.coolantC)+"°C   /   Power drops above 108°C",
            c.cooling==2?"Max cooling":"Upgrade $"+coolPrice,()=>{
                if(Y.Pay(Data,coolPrice,c))c.cooling++;
            },CanSwap(c)&&c.cooling<2&&Data.money>=coolPrice);
        int gasCost=c.nitrousKit?Mathf.CeilToInt((8-c.bottle)*10):640;
        Row(ref y,c.nitrousKit?"Nitrous   /   "+c.bottle.ToString("F1")+" s left":"Nitrous kit   /   8 seconds",
            "Hold N at full throttle, 1800–6100 rpm.",
            gasCost==0?"Full":(c.nitrousKit?"Refill $":"Install $")+gasCost,()=>{
                if(Y.Pay(Data,gasCost,c)){c.nitrousKit=true;c.bottle=8;}
            },gasCost>0&&CanSwap(c)&&Data.money>=gasCost);
        Note(ref y,"SUSPENSION    /    Change axle heights separately. Spring and damper rates are in Service.");
        for(int i=0;i<4;i++){
            int id=i,price=(c.ownedSuspension&(1<<i))!=0?0:new[]{0,260,420,680}[i];
            Row(ref y,new[]{"Factory","Street   −35 mm","Trail   +60 mm","Long travel   +120 mm"}[i],
                new[]{"Standard travel","15% less travel","20% more travel","40% more travel"}[i],
                i==c.suspensionKit?"Installed":price==0?"Refit":"Fit $"+price,()=>{
                    if(price==0||Y.Pay(Data,price,c)){c.suspensionKit=id;c.ownedSuspension|=1<<id;c.frontRide=c.rearRide=0;}
                },CanSwap(c)&&i!=c.suspensionKit&&Data.money>=price);
        }
        for(int i=0;i<2;i++){
            TextAt(0,y,264,(i==0?"Front":"Rear")+"   "+Mathf.RoundToInt(c.RideOffset(i)*1000)+" mm");
            for(int j=0;j<3;j++)if(Btn(278+121*j,y,114,new[]{"−10 mm","+10 mm","Center"}[j],false,CanSwap(c))){
                int value=j==2?0:Mathf.Clamp((i==0?c.frontRide:c.rearRide)+(j==0?-1:1),-2,2);
                if(i==0)c.frontRide=value;else c.rearRide=value;
                Changed();GUIUtility.ExitGUI();
            }
            y+=50;
        }
        // Performance controls
    }
    void WorkshopLab(ref float y,ProjectCar c){
        if(!c.Job&&!c.Type.m&&!c.Type.c)DrawDyno(ref y,c);
        Note(ref y,"INSPECTION    /    "+c.done.Count+" of "+c.issues.Count+" faults repaired");
        foreach(int issue in c.issues){
            int part=issue,bit=1<<part;
            var p=Catalog.problems[part];
            if(c.done.Contains(part))continue;
            if((c.inspections&bit)==0){
                Row(ref y,p.l,"Inspect to match parts from the rebuild bench.","Inspect",()=>{c.inspections|=bit;rack=part;Y.message="Checked "+p.l+" on "+c.Name;});
            }else if(!Reusable(part)){
                Row(ref y,p.l,"Service procedure required.","Open service",()=>{workshop=0;scroll=0;});
            }else{
                int price=Y.FixCost(c,part);
                Row(ref y,p.l+"   /   Failed","New $"+price+"    /    Rebuilt in stock "+Y.spares[part],
                    Y.spares[part]==0?"Find core":Y.tools[p.tool]==0?"Tool locked":"Fit rebuilt",()=>{
                    rack=part;
                    if(Y.spares[part]==0){Y.message="Repair "+p.l+" in Service to recover a core.";return;}
                    Y.FitRebuilt(Data,c,part);
                },Y.spares[part]==0||Y.tools[p.tool]>0);
            }
        }
        Note(ref y,"REBUILD BENCH    /    Paid service repairs recover reusable parts.");
        if(!Reusable(rack))rack=1;
        if(Btn(0,y,108,"Previous"))do{rack=(rack+13)%14;}while(!Reusable(rack));
        TextAt(135,y,348,Catalog.problems[rack].l+"    /    "+Y.cores[rack]+" cores    /    "+Y.spares[rack]+" ready",17);
        if(Btn(506,y,110,"Next"))do{rack=(rack+1)%14;}while(!Reusable(rack));
        y+=52;
        int rate=YardEconomy.RebuildCost(rack);
        Row(ref y,"Recondition one core","Requires "+Catalog.tools[Catalog.problems[rack].tool].n,"Rebuild $"+rate,()=>{
            Y.RebuildCore(Data,c,rack);
        },Y.cores[rack]>0&&Data.money>=rate&&Y.tools[Catalog.problems[rack].tool]>0);
    }
    static bool CompetitionCar(ProjectCar c)=>!c.Job&&!c.Type.m&&!c.Type.c&&YardFleet.Class(c)==0;
    bool BuildReady(ProjectCar c)=>c.Full&&c.cage==4&&c.brakes>0&&c.kit[2]>0&&c.paint>=0;
    bool InBudget(ProjectCar c)=>c.deadline>=Y.day&&c.spent-c.startCost<=Allowance;
    int SwapPrice(ProjectCar c,int id)=>(c.ownedBoxes&(1<<id))!=0?0:VehicleController.Boxes[id].cost;
    bool CanSwap(ProjectCar c)=>Y.garage.Contains(c)&&!c.Job&&!c.Type.c&&!c.Type.m&&Y.Active!=c&&!c.Incomplete&&(!c.issues.Contains(13)||c.done.Contains(13));
    bool InstallBox(ProjectCar c,int id){
        if(id<0||id>=VehicleController.Boxes.Length||!CanSwap(c)||id==c.transmission)return false;
        int price=SwapPrice(c,id);
        if(price>0&&!Y.Pay(Data,price,c))return false;
        c.ownedBoxes|=1<<id;c.transmission=id;
        Y.message=VehicleController.Boxes[id].name+" installed in "+c.Name+"   /   Removed unit stored";
        return true;
    }
    static readonly string[] ClutchNames={"Factory","Sport","Race"};
    static readonly int[] ClutchPrices={0,320,760};
    int ClutchPrice(ProjectCar c,int id)=>(c.ownedClutches&(1<<id))!=0?0:ClutchPrices[id];
    bool FitClutch(ProjectCar c,int id){
        if(id<0||id>=ClutchNames.Length||id==c.clutch||!CanSwap(c))return false;
        int price=ClutchPrice(c,id);
        if(price>0&&!Y.Pay(Data,price,c))return false;
        c.ownedClutches|=1<<id;c.clutch=id;
        Y.message=ClutchNames[id]+" clutch fitted. Previous clutch stored.";
        return true;
    }
    void TransmissionShop(ref float y,ProjectCar c){
        if(c.Job||c.Type.c||c.Type.m)return;
        Note(ref y,CanSwap(c)?"TRANSMISSION    /    Automatic shifting. Refit owned units free.":"TRANSMISSION    /    Park, reassemble and repair the clutch first.");
        for(int j=0;j<VehicleController.Boxes.Length;j++){
            int id=j,price=SwapPrice(c,id);var b=VehicleController.Boxes[id];
            Row(ref y,b.name,b.description,id==c.transmission?"Installed":price==0?"Refit":"Install   $"+price,
                ()=>InstallBox(c,id),CanSwap(c)&&id!=c.transmission&&Data.money>=price);
        }
        Row(ref y,"Spring stiffness   /   "+(100+15*c.springTune)+"%","Cycle stock, firm and soft","Change",()=>c.springTune=c.springTune==1?-1:c.springTune+1,CanSwap(c));
        Row(ref y,"Damping   /   "+(100+15*c.damperTune)+"%","Independent of spring stiffness","Change",()=>c.damperTune=c.damperTune==1?-1:c.damperTune+1,CanSwap(c));
        int peak=100+18*Mathf.Min(3,c.engine);
        int limit=Mathf.RoundToInt(c.ClutchLimit*100);
        Note(ref y,"CLUTCH   /   Peak engine "+peak+"% of stock   /   Capacity "+limit+"%"+(c.ClutchFault?"   /   Repair clutch first":peak>limit?"   /   Slip risk":"   /   Within rating"));
        for(int i=0;i<ClutchNames.Length;i++){
            int id=i,cost=ClutchPrice(c,id);
            Row(ref y,ClutchNames[id]+" clutch   /   "+(105+30*id)+"% of stock torque",
                peak>105+30*id?"May slip at full power":"Rated for current engine",
                id==c.clutch?"Installed":cost==0?"Refit":"Fit   $"+cost,()=>FitClutch(c,id),
                id!=c.clutch&&CanSwap(c)&&Data.money>=cost);
        }
    }
    void StripComparison(ref float y,ProjectCar c){
        var rows=c.stripTimes;
        Note(ref y,"GEARING   /   "+VehicleController.Boxes[c.transmission].name+" fitted. Swap in Service.");
        if(rows==null||rows.Count==0){
            Note(ref y,"Finish a quarter mile to log a baseline. Change the gearbox or final drive and run again.");
            return;
        }
        var reference=rows[Mathf.Clamp(c.stripReference,0,rows.Count-1)];
        Note(ref y,"Best run per setup against "+reference.Setup+". Other upgrades and weather may also affect times.");
        for(int i=0;i<rows.Count;i++){
            int index=i;
            var run=rows[i];
            bool current=run.box==c.transmission&&run.drive==c.gear;
            string stats=run.seconds.ToString("0.000")+" s    /    "+run.speed+" km/h";
            if(run!=reference)stats+="    /    "+run.Difference(reference);
            Row(ref y,run.Setup+(current?"   [fitted]":""),stats,run==reference?"Reference":"Set reference",
                ()=>c.stripReference=index,run!=reference);
        }
    }
    void Motorsports(ref float y,ProjectCar c){
        if(!CompetitionCar(c)){Note(ref y,"Choose a privately owned passenger car for the quarter mile.");return;}
        bool ready=c.RoadLegal&&!c.Incomplete&&c.Full&&Y.Active==null&&!Data.job.active;
        Row(ref y,"Paddock meet   /   "+c.ShowScore+" points","50+ earns $150. Wash, paint or customize.","Enter meet",()=>{VisitMeet(c);GUIUtility.ExitGUI();},ready);
        Row(ref y,"Eighth mile   /   "+(c.bestSprint>0?c.bestSprint.ToString("F2")+" s":"No time"),"201 m   /   $210 first win of the day","Stage sprint",()=>{sprint=true;StartStrip(c);GUIUtility.ExitGUI();},ready);
        Row(ref y,"Demolition derby   /   $450","Ram nose-first. Stay inside the markers. R exits.","Enter derby",()=>{StartDerby(c);GUIUtility.ExitGUI();},ready);
        Note(ref y,"SOUTH STRIP    /    402 m    /    Stay in the right lane until the finish.");
        string pb=c.bestET>0?c.bestET.ToString("0.000")+" s":"No time";
        Row(ref y,"Quarter mile   /   Best "+pb,c.Full?"First win per car each day pays $350.":"Finish service repairs before entering.","Stage car",()=>{
            StartStrip(c);GUIUtility.ExitGUI();
        },c.RoadLegal&&!c.Incomplete&&c.Full&&Y.Active==null&&!Data.job.active);
        Note(ref y,"Return any active car to the bay and finish deliveries before staging. Press R to forfeit.");
        Row(ref y,"Final drive",new[]{"Standard","Short   /   more torque, lower top speed","Tall   /   less torque, higher top speed"}[c.gear],"Change",()=>c.gear=(c.gear+1)%3);
        StripComparison(ref y,c);
        Note(ref y,"FIVE-DAY BUILD    /    Win $2,200 for a race-ready conversion.");
        if(c.challengeWon){Note(ref y,"Conversion complete. Reward collected.");return;}
        if(c.deadline==0||!InBudget(c)){
            Row(ref y,c.deadline==0?"Start with a stock cage bay":"Time or budget exceeded","Start before fitting cage, brakes, wheels and paint.","Enter",()=>{
                c.deadline=Y.day+4;c.startCost=c.spent;Y.message="Beat the rival by day "+c.deadline+".";
            },c.cage==0&&c.brakes==0&&c.kit[2]==0&&c.paint<0);
        }else{
            Note(ref y,"By day "+c.deadline+"    /    $"+(Allowance-c.spent+c.startCost)+" remaining for work on this car");
        }
        string Mark(bool ok)=>ok?"Done   ":"Need   ";
        Note(ref y,Mark(c.Full)+"Service      "+Mark(c.cage==4)+"Full cage      "+Mark(c.brakes>0)+"Brakes");
        Note(ref y,Mark(c.kit[2]>0)+"Wheels      "+Mark(c.paint>=0)+"Paint      Then beat the rival.");
    }
    static readonly Vector3 MeetSpot=new Vector3(-195,.05f,-144);
    static readonly Vector3 Arena=new Vector3(-167,.08f,-29);
    bool sprint,derby;
    float RaceLength=>sprint?Quarter*.5f:Quarter;
    float lastImpact;
    int myHull,theirHull;
    Rigidbody opponent;
    void ShowCars(Transform root){
        for(int i=0;i<4;i++){
            var guest=YardFleet.Create(new ProjectCar{model=new[]{1,5,34,0}[i],clean=true,paint=Catalog.paints[i+2].c},root);
            guest.transform.SetPositionAndRotation(MeetSpot+new Vector3(i*4-6,0,6),Quaternion.Euler(0,166,0));
        }
        foreach(int side in new[]{-1,1}){
            Piece(root,MeetSpot+Vector3.right*side*1.7f,new Vector3(.1f,.04f,6),0xffc052,true);
            for(int j=-5;j<=5;j++)Piece(root,Arena+new Vector3(j*6,.3f,side*15),new Vector3(1,.6f,.4f),0xe99424);
        }
    }
    void VisitMeet(ProjectCar c){
        Dispatch(c,true);Car.Teleport(MeetSpot+Vector3.up*.2f,0);
        int reward=0;
        if(c.ShowScore>=50&&c.meetDay!=Y.day){reward=150;c.meetDay=Y.day;Data.money+=reward;}
        UI.ShowToast("Meet score "+c.ShowScore+"/100   /   50 to place   +$"+reward,5);SaveProgress(false);
    }
    void DerbyContact(Collision hit){
        if(!derby||hit.rigidbody!=opponent||Time.time<greenAt||Time.time-lastImpact<.7f)return;
        float speed=hit.relativeVelocity.magnitude;
        if(speed<2)return;
        lastImpact=Time.time;
        bool attacking=Vector3.Dot(Car.transform.forward,(opponent.position-Car.transform.position).normalized)>.55f;
        int damage=Mathf.Clamp(Mathf.RoundToInt(speed*2.7f),7,45);
        theirHull-=attacking?damage:damage/3;
        myHull-=attacking?damage/3:damage;
    }
    void StartDerby(ProjectCar c){
        Dispatch(c,true);entrant=c;derby=true;StoreTrailer();
        Car.Teleport(Arena+new Vector3(-18,.16f,0),90);
        rival=YardFleet.Create(new ProjectCar{model=5,paint=0xb73c27},null);
        rival.transform.SetPositionAndRotation(Arena+Vector3.right*18,Quaternion.Euler(0,-90,0));
        var hull=rival.gameObject.AddComponent<BoxCollider>();
        hull.center=new Vector3(0,.69f,0);hull.size=new Vector3(1.93f,1.3f,4.55f);
        opponent=rival.gameObject.AddComponent<Rigidbody>();opponent.mass=1350;
        opponent.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        opponent.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        Car.DerbyHit=DerbyContact;myHull=theirHull=100;lastImpact=-2;
        greenAt=Time.time+3;Car.SetControlEnabled(false);
    }
    void DerbyTick(float elapsed){
        var p=Car.transform.position-Arena;
        var other=opponent.position-Arena;
        if(Mathf.Abs(p.x)>31||Mathf.Abs(p.z)>16)myHull=0;
        if(Mathf.Abs(other.x)>31||Mathf.Abs(other.z)>16)theirHull=0;
        if(elapsed>=70||myHull<=0||theirHull<=0){
            bool won=myHull>theirHull;
            int reward=won?entrant.DerbyAward(Y.day):0;
            Data.money+=reward;
            FinishStrip((won?"Derby won":"Derby over")+"   +$"+reward);
            SaveProgress(false);return;
        }
        var aim=Vector3.ProjectOnPlane(p-other,Vector3.up);
        if(aim.sqrMagnitude<.01f)return;
        opponent.rotation=Quaternion.RotateTowards(opponent.rotation,Quaternion.LookRotation(aim),95*Time.deltaTime);
        var desired=opponent.transform.forward*(Mathf.Repeat(elapsed,6)<1.5f?-6:10);
        opponent.velocity=Vector3.MoveTowards(opponent.velocity,desired,10*Time.deltaTime);
    }
    void StartStrip(ProjectCar c){
        Dispatch(c,true);entrant=c;
        StoreTrailer();Car.Teleport(new Vector3(StripStart,.1f,-182.8f),90);
        rival=YardFleet.Create(new ProjectCar{model=23,paint=0x3396ac,clean=true},null);
        rival.transform.SetPositionAndRotation(new Vector3(StripStart,0,-177.2f),Quaternion.Euler(0,90,0));
        greenAt=Time.time+3.5f;rivalTime=sprint?13f-Mathf.Min(2,Y.rank*.4f):21f-Mathf.Min(3,Y.rank*.7f);
        Car.SetControlEnabled(false);toastUntil=0;
    }
    void FinishStrip(string result){
        if(rival){rival.gameObject.SetActive(false);Destroy(rival.gameObject);}
        if(Car)Car.DerbyHit=null;
        opponent=null;derby=sprint=false;
        entrant=null;raceReport=result;toastUntil=Time.time+5;
        if(driving&&Mode==GameMode.Playing)Car.SetControlEnabled(true);
    }
    void RunStrip(){
        float t=Time.time-greenAt;
        if(!driving||Y.Active!=entrant||GameKeys.Down(KeyCode.R)){FinishStrip("Run cancelled");return;}
        if(t<0){Car.SetControlEnabled(false);return;}
        if(!Car.ControlEnabled)Car.SetControlEnabled(true);
        var p=Car.transform.position;
        if(derby){DerbyTick(t);return;}
        if(p.z> -180||p.z< -186||p.x<StripStart-4||t>60){FinishStrip("Run invalid   /   Left lane or timed out");return;}
        float u=Mathf.Clamp01(t/rivalTime);
        rival.transform.position=new Vector3(StripStart+RaceLength*(1.5f*u*u-.5f*u*u*u),0,-177.2f);
        if(p.x<StripStart+RaceLength)return;
        var c=entrant;
        bool win=t<rivalTime;
        if(sprint){
            int award=c.SprintResult(Y.day,t,win);
            Data.money+=award;FinishStrip((win?"Sprint win":"Sprint finish")+"   "+t.ToString("F2")+" s    +$"+award);
            SaveProgress(false);return;
        }
        c.RecordStrip(t,Car.SpeedKmh);
        int prize=0;
        if(win&&c.paidRaceDay!=Y.day){c.paidRaceDay=Y.day;prize=350;}
        if(win&&!c.challengeWon&&c.deadline>0&&InBudget(c)&&BuildReady(c)){c.challengeWon=true;prize+=2200;}
        Data.money+=prize;
        FinishStrip((win?"WIN":"FINISH")+"   /   "+t.ToString("0.000")+" s   /   "+Mathf.RoundToInt(Car.SpeedKmh)+" km/h    +$"+prize);
        Y.message=raceReport;SaveProgress(false);
    }
    void TimingBoard(){
        bool gauge=driving&&Car&&(Car.BoxIndex!=0||Car.ClutchSlip>0);
        if(!gauge&&entrant==null&&Time.time>=toastUntil)return;
        if(label==null)label=new GUIStyle(GUI.skin.label);
        var before=GUI.matrix;
        float k=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*k)/2,0),Quaternion.identity,Vector3.one*k);
        if(gauge){
            var transmission=VehicleController.Boxes[Car.BoxIndex];
            string indicator=Car.ForwardSpeed<-.5f?"R":Car.ChangingGear?"SHIFT":"D"+Car.DriveGear;
            Block(514,8,412,49,Ink);
            TextAt(528,13,395,(Car.ClutchSlip>0?"SLIP "+Mathf.CeilToInt(Car.ClutchSlip*100)+"%":transmission.name)+"    /    "+indicator+"    /    "+Mathf.RoundToInt(Car.EngineRpm)+" rpm",17,Car.ClutchSlip>0?Orange:Sea);
            Block(514,53,412*Mathf.Clamp01(Car.EngineRpm/6500),4,Orange);
            if(entrant==null&&Time.time>=toastUntil){GUI.matrix=before;return;}
        }
        Block(409,65,622,64,Ink);
        float t=Time.time-greenAt;
        string line=entrant==null?raceReport:t<0?"STAGED    /    "+Mathf.CeilToInt(-t)+"    /    Hold W for green":
            "GO    /    "+t.ToString("0.00")+" s    /    "+Mathf.CeilToInt(StripStart+RaceLength-Car.transform.position.x)+" m    /    Rival "+rivalTime.ToString("0.0")+" s";
        if(derby&&t>=0)line="Hull "+myHull+"   /   Rival "+theirHull+"   /   "+Mathf.CeilToInt(70-t)+" s    R quit";
        TextAt(433,77,590,line,21,t<0?Orange:Sea);
        GUI.matrix=before;
    }
 }
}



