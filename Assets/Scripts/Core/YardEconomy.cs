using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rng = UnityEngine.Random;

namespace JunkyardGarage
{
    [Serializable] public class YardCatalog
    {
        [Serializable] public class Item
        {
            public string n,k,d,model,eq;
            public int v,t,p,cost,need,index;
            public bool m,c;
            public string[] issues;
            public float rate,bonus;
        }
        [Serializable] public class Part { public string l,k; public int tool; public float c; }
        [Serializable] public class Level { public string n; public int c,inc,cost; public float bonus; }
        [Serializable] public class Track { public Level[] items; }
        [Serializable] public class Step { public string n,k,d; public int day,earn,r; }
        [Serializable] public class Goal { public string k,d; public int n,r; }
        [Serializable] public class Person { public string n; public string[] lv; public int[] cost; public float[] bonus; }
        [Serializable] public class Bike { public string n; public string[] lv; public float[] cost,bonus; }
        [Serializable] public class Choice {public string yes,no,yesText,noText;}
        [Serializable] public class Event { public Choice choice; public string t,x; public float rep,buy,mkt,full,rust; public bool storm; }
        public Item[] frames,cars,tools,engines,graphics,custom,decor;
        public Part[] problems;
        public Track[] buildings,kits;
        public Level[] styles,wallColors,roofColors,paints,glows;
        public Step[] stages,awards;
        public Goal[] daily;
        public Event[] events;
        public Person[] crew;
        public Bike[] bikes;
        static YardCatalog instance;
        public static YardCatalog Get => instance ?? (instance=JsonUtility.FromJson<YardCatalog>(Resources.Load<TextAsset>("YardCatalog").text));
    }

    [Serializable] public sealed class EngineBuild
    {
        public static readonly string[] Groups={"Block","Crankshaft","Connecting rods","Pistons","Rings","Cylinder heads","Camshafts","Valve springs","Head gaskets","Oil system","Flywheel","Timing drive"};
        public static readonly string[] Sport={"Honed","Balanced","H-beam","Hypereutectic","Low friction","Ported","Street","Beehive","MLS","High flow","Lightened","Adjustable"};
        public static readonly string[] Race={"Sleeved","Stroker","Billet","Forged","Gap for boost","Big valve","Race","Dual","Fire ring","Dry sump","Ultralight","Gear drive"};
        static readonly int[] Costs={460,235,145,180,55,260,120,65,45,90,110,65};
        public int[] grade=new int[12];
        public float[] damage=new float[12];
        public int missing;
        public int Failed {
            get {
                for(int i=0;i<Groups.Length;i++)if(damage[i]>=1)return i;
                return -1;
            }
        }
        public bool Absent(int i)=>(missing&(1<<i))!=0;
        public bool Ready=>missing==0&&Failed<0;
        public int Weakest {
            get {int worst=0;for(int i=1;i<damage.Length;i++)if(damage[i]>damage[worst])worst=i;return worst;}
        }
        public static int Price(int i,int level)=>Costs[i]*(level==0?1:level==1?2:4);
        public static string Label(int i,int level)=>level==0?"Stock":level==1?Sport[i]:Race[i];
        public int WearPercent(int index)=>Mathf.FloorToInt(100*damage[index]);
        public string Status=>missing!=0?"Parts missing":Failed>=0?"FAILED / "+Groups[Failed]:damage[Weakest]>0?Groups[Weakest]+" / "+WearPercent(Weakest)+"% damage":"Healthy";
        public float Output(float rpm){
            if(!Ready)return 0;
            float high=Mathf.InverseLerp(2000,6000,rpm);
            float low=1-high;
            float gain=grade[0]*.012f+grade[1]*(grade[1]==2?.055f:.018f)*low+
                grade[3]*.024f+grade[4]*.008f+grade[5]*(high*.052f-.008f*low)+
                grade[6]*(high*.072f-low*.032f)+grade[10]*(high*.022f-low*.008f)+grade[11]*.012f;
            float loss=0;
            foreach(float d in damage)loss+=d*.16f;
            return (1+gain)*Mathf.Max(.35f,1-loss);
        }
        public void Hurt(int i,float amount){
            if(amount<=0||!Ready)return;
            damage[i]=Mathf.Clamp01(damage[i]+amount/(1+.85f*grade[i]));
            if(damage[i]<1)return;
            if(i==2){damage[0]=1;damage[1]=1;damage[3]=1;}
            if(i==11){damage[7]=1;damage[3]=1;}
            if(i==9)damage[1]=1;
        }
        public void Stress(float dt,float rpm,float throttle,float temp,float boost,float trim,float wear,bool nitrous,bool fresh){
            if(!Ready||dt<=0)return;
            float load=Mathf.Clamp01(Mathf.Abs(throttle))*Mathf.InverseLerp(1700,5400,rpm);
            float hot=Mathf.InverseLerp(110,136,temp);
            float lean=Mathf.Clamp01((boost*20-trim-5)/14);
            float revs=Mathf.InverseLerp(6000,6500,rpm)*load;
            float strain=load*(1+boost+(nitrous?.42f:0)+grade[1]*.05f);
            Hurt(8,dt*hot*(.018f+.07f*load));
            Hurt(5,dt*hot*load*.034f);
            Hurt(4,dt*load*(lean+hot)*.021f);
            Hurt(3,dt*load*lean*(.04f+boost*.08f));
            Hurt(2,dt*Mathf.Max(0,strain-1.32f)*.13f);
            Hurt(9,dt*load*Mathf.Max(0,wear-.72f)*.16f);
            Hurt(1,dt*load*(wear*.003f+(fresh&&rpm>4000?.055f:0))/(1+grade[9]));
            Hurt(7,dt*revs*(.009f+.009f*grade[6]));
            Hurt(11,dt*revs*(.014f+.012f*grade[6]));
            Hurt(6,dt*revs*.006f);
            Hurt(10,dt*revs*.004f);
        }
    }

    [Serializable] public class ProjectCar
    {
        public List<int> towIssues=new List<int>(),towDone=new List<int>();
        public void Trailer(){
            if(towIssues.Count>0||!System.Text.RegularExpressions.Regex.IsMatch(Name,"Semi|Carrier|Flatbed|Logging|Logger"))return;
            towIssues=new[]{2,1,3,5,6,10}.OrderBy(i=>Rng.value).Take(2+uid%2).ToList();
        }
        public int value;
        public int Value=>value>0?value:Type.v;
        public int model,uid,buy,spent,fee,due,tip,bonus,wishEngine,engine;
        public int paint=-1,roof=-1,glow=-1,wishPaint=-1,graphics,graphicColor=0xffffff,rims=-1;
        public int rimProfile,treadStyle,wingHeight,aeroFinish;
        public bool clean,materials,custom;
        public float rust;
        public float frontSoil,rearSoil,mud;
        public void WashBody(){mud=0;clean=true;}
        [NonSerialized] public bool siteTruck;
        public int glassPart,glassStage,glassBits,glassReplaced;
        public int blastMedia;
        public bool scrapRemoved;
        public int sheetMarks,sheetWidth,sheetHeight,sheetGauge,sheetCuts;
        public float cureSeconds;
        public int panelStep,panelZone,dentPulls,coatStep,paintMix;
        public int[] panelColors,edgePaint;
        public int blendChoice;
        public int[] railMm;
        public int[] fitMm;
        public void EnsureFit(){
            EnsureRails();
            if(fitMm!=null&&fitMm.Length==3)return;
            fitMm=new int[3];
            for(int i=0;i<2;i++)if(System.Math.Abs(railMm[i])>2){
                fitMm[i]=2*System.Math.Sign(railMm[i]);
                fitMm[2]=3*System.Math.Sign(railMm[i]);
            }
        }
        public int frameChecks,tubeStage;
        public int TubeMass=>tubeStage>=3?48:tubeStage==2?34:tubeStage==1?22:0;
        public bool FrameReady{
            get{
                if(Job||Type.m||Type.c||Incomplete||frameChecks!=15||railMm==null||railMm.Length!=4)return false;
                foreach(int mm in railMm)if(System.Math.Abs(mm)>2)return false;
                return true;
            }
        }
        public void EnsureRails(){
            if(railMm!=null&&railMm.Length==4)return;
            railMm=new int[4];frameChecks=0;
            if(Type.c||Type.m||!issues.Contains(5)||done.Contains(5))return;
            int seed=(uid+model)&15;
            int side=(seed&1)==0?1:-1;
            railMm[seed&1]=side*(10+seed);
            railMm[3-(seed&1)]=-side*(5+seed%6);
        }
        public float TrackingBias{
            get{
                EnsureRails();
                return (railMm[0]+railMm[1]-railMm[2]-railMm[3])*.03f;
            }
        }
        public string owner,kind,sign;
        public int[] fieldWork;
        public int removed,motorDepth,toolJob,fluidDeficit,motorOrigin;
        public bool toolFit,placed,onHook;
        public Vector3 craneSpot,cartSpot;
        public float[] turns;
        public bool Incomplete=>glassPart!=0||coatStep>0||panelStep>16||fluidDeficit!=0||removed!=0||toolJob!=0||motorDepth!=0;
        public bool Off(int i)=>(removed&(1<<i))!=0;
        public bool roadVerified;
        public bool quoted;
        public int estimate;
        public int quoteStep,approvedFee,lastOffer,counterFee,quoteAttempts;
        public int AgreedFee=>approvedFee>0?approvedFee:fee;
        public int BreakEvenStep(int costs){
            for(int step=-2;step<=4;step++)
                if(Math.Max(1,(fee*(100+5*step)+50)/100)>=costs)return step;
            return 5;
        }
        public int ProposedFee=>Math.Max(1,(fee*(100+5*quoteStep)+50)/100);
        public int CustomerLimit=>Math.Max(fee,(fee*(kind=="Rush"?115:kind=="Restoration"?110:105)+50)/100);
        public int[] jobCosts;
        public int failedBolt,extractionStep;
        public bool OverTorque(int index,int excess){
            if(failedBolt!=0||excess<10||turns==null||index<0||index>=turns.Length||turns[index]<.8f||turns[index]>=1)return false;
            failedBolt=index+1;extractionStep=excess>=30?1:2;
            return true;
        }
        public void ExtractStep(){
            if(failedBolt==0)return;
            if(++extractionStep==3){
                turns[failedBolt-1]=0;failedBolt=extractionStep=0;
            }
        }
        public int runInStage;
        public float runInTime;
        public void FreshEngine(){runInStage=1;runInTime=0;roadVerified=false;}
        public string RunInHint{
            get{
                if(runInStage==0)return "";
                string action=runInStage==1?"Idle while parked":runInStage%2==0?"Drive forward below 4000 rpm":"Release throttle and coast";
                return "Break-in "+runInStage+"/5   "+action+"   "+Math.Ceiling((runInStage==1?5:runInStage%2==0?4:3)-runInTime)+"s";
            }
        }
        public bool RunIn(float seconds,float speed,float rpm,bool gas,bool brake){
            if(runInStage==0||EngineDead||Incomplete||seconds<=0)return false;
            bool ready=runInStage==1?Math.Abs(speed)<.4f&&!gas:
                speed>1&&!brake&&rpm<4000&&(runInStage%2==0?gas:!gas);
            if(!ready)return false;
            runInTime+=seconds;
            if(runInTime<(runInStage==1?5:runInStage%2==0?4:3))return false;
            runInTime=0;
            if(++runInStage>5)runInStage=0;
            return true;
        }
        public EngineBuild engineBuild;
        public EngineBuild Build=>engineBuild??(engineBuild=new EngineBuild());
        public bool EngineDead=>engineBuild!=null&&!engineBuild.Ready;
        public void EngineLoad(float dt,float rpm,float throttle,bool nitrous){
            if(!IgnitionLive||Litres<=0||rented||Job)return;
            Build.Stress(dt,rpm,throttle,coolantC,BoostFactor(rpm)-1,FuelTrim(rpm),bearingWear,nitrous,runInStage!=0);
            if(EngineDead)roadVerified=false;
        }
        public void NewLongBlock(){
            engineBuild=new EngineBuild();bearingWear=0;coolantC=82;
            gauged=0;shells=null;leakTested=leakFailed=0;meterChecks&=~(1<<4);
            dynoLast=null;FreshEngine();
        }
        public int gauged;
        public int[] shells;
        public int Clearance(int i){
            int id=motorOrigin==0?uid:motorOrigin;
            int stock=18+((id&1023)*17+i*13)%53;
            return stock-10*(shells!=null&&i<shells.Length?shells[i]:0);
        }
        public bool FitBearing(int i,int change){
            if(i<0||i>=9||toolJob!=0||Math.Abs(change)>1)return false;
            if(change==0)gauged|=1<<i;
            if((gauged&(1<<i))==0)return false;
            if(shells==null||shells.Length!=9)Array.Resize(ref shells,9);
            shells[i]=Math.Max(-3,Math.Min(3,shells[i]+change));
            return true;
        }
        public bool BearingOK(int i)=>i<0||((gauged&(1<<i))!=0&&Clearance(i)>=30&&Clearance(i)<=50);
        public int storedCodes,leakTested,leakFailed;
        public int diagnosed,meterChecks,meterFailed;
        public int intermittent,baseline,verified;
        public bool Intermittent(int i)=>Job&&(intermittent&(1<<i))!=0;
        public bool NeedsDiagnosis(int i)=>Intermittent(i)&&(diagnosed&(1<<i))==0;
        public bool NeedsRetest=>Job&&(intermittent&~verified)!=0;
        public int inspections,deadline,startCost,paidRaceDay;
        public bool challengeWon;
        public float bestET;
        [Serializable] public class StripTime {
            public int box,drive,speed;
            public float seconds;
            public string Setup => VehicleController.Boxes[box].name+" / "+(drive==1?"Short":drive==2?"Tall":"Standard");
            public string Difference(StripTime reference){
                int ms= Mathf.RoundToInt(seconds*1000)-Mathf.RoundToInt(reference.seconds*1000);
                return ms==0?"Tied":(Mathf.Abs(ms)/1000f).ToString("0.000")+" s "+(ms<0?"faster":"slower");
            }
        }
        public System.Collections.Generic.List<StripTime> stripTimes=new System.Collections.Generic.List<StripTime>();
        public int stripReference;
        public void RecordStrip(float seconds,float speed){
            if(!(seconds>0 && seconds<=60))return;
            if(bestET<=0||seconds<bestET)bestET=seconds;
            if(stripTimes==null)stripTimes=new System.Collections.Generic.List<StripTime>();
            var row=stripTimes.Find(r=>r.box==transmission && r.drive==gear);
            if(row==null){
                row=new StripTime{box=transmission,drive=gear};
                stripTimes.Add(row);
            }else if(seconds>=row.seconds)return;
            row.seconds=seconds;
            row.speed=Mathf.RoundToInt(speed);
        }
        public int windowFilm,hoopRadius;
        public bool BendHoop(int mm){
            if(cage!=0||Job||Incomplete||mm<0||mm>180||(mm>0&&mm<80))return false;
            hoopRadius=mm;return true;
        }
        public int cage,cageFinish,brakes,gear,widthKit;
        public float[] dynoBase,dynoLast;
        public float PowerFactor(float rpm){
            float curve=1f+.08f*Mathf.InverseLerp(1800,3800,rpm)-.29f*Mathf.InverseLerp(4200,6500,rpm);
            return (engineBuild?.Output(rpm)??1f)*curve*ThermalPower*ExhaustFactor(rpm)*FuelFactor(rpm)*BoostFactor(rpm)*(runInStage==0?1f:.65f);
        }
        public void DynoPull(){
            var spec=VehicleCatalog.Get(YardFleet.Class(this));
            float health=Full?1:.35f+.65f*done.Count/Mathf.Max(1,issues.Count);
            var state=new CarState{engineLevel=Math.Min(3,engine),condition=new[]{health,health,health,health}};
            // Estimate crank torque from the game's per-wheel torque using a reference reduction.
            float torque=GameBalance.EngineTorque(spec,state)*2f/4.1f;
            dynoLast=new float[12];
            for(int i=0;i<12;i++)dynoLast[i]=torque*PowerFactor(1000+500*i);
            if(dynoBase==null||dynoBase.Length!=12)dynoBase=(float[])dynoLast.Clone();
        }
        public int induction,ownedBoost;
        public float BoostFactor(float rpm)=>induction==1?1+.42f*Mathf.InverseLerp(1700,3800,rpm):
            induction==2?1.28f-.06f*Mathf.InverseLerp(3500,6500,rpm):1;
        public int fuelLow,fuelMid,fuelHigh;
        public int FuelBand(int band)=>band==0?fuelLow:band==1?fuelMid:fuelHigh;
        public void TrimFuel(int band,int delta){
            int val=Mathf.Clamp(FuelBand(band)+delta,-10,20);
            if(band==0)fuelLow=val;else if(band==1)fuelMid=val;else fuelHigh=val;
        }
        public float FuelTrim(float rpm)=>rpm<3500?Mathf.Lerp(fuelLow,fuelMid,Mathf.InverseLerp(1200,3500,rpm)):
            Mathf.Lerp(fuelMid,fuelHigh,Mathf.InverseLerp(3500,6000,rpm));
        public float FuelFactor(float rpm){
            float target=3+20*(BoostFactor(rpm)-1)+Mathf.InverseLerp(3000,6000,rpm)*3;
            float error=FuelTrim(rpm)-target;
            return Mathf.Clamp(1+.001f*(target*target-error*error),.72f,1.15f);
        }
        public int pipeSize,pipeRoute;
        public float ExhaustFactor(float rpm){
            if(pipeSize==0)return 1;
            float flow=Mathf.InverseLerp(1600,5600,rpm);
            float gain=pipeSize==1?.035f:pipeSize==2?.065f:.085f;
            if(pipeRoute==1)gain+=.015f;
            return Mathf.Lerp(1-.014f*(pipeSize-1),1+gain*(induction==0?.68f:1),flow);
        }
        public int camberSteps,casterSteps,toeSteps;
        public float FrontGrip(float steer)=>Mathf.Clamp(1-.003f*Mathf.Abs(toeSteps)-.007f*Mathf.Abs(camberSteps)
            -.015f*camberSteps*Mathf.Clamp01(Mathf.Abs(steer)/18),.82f,1.09f);
        public int differential,ownedDiff;
        public bool locker;
        public bool ToggleLocker(float kmh){
            if(differential!=2||Mathf.Abs(kmh)>10)return false;
            locker=!locker;return true;
        }
        public float AxleTransfer(float left,float right,float torque){
            bool locked=differential==2&&locker;
            if(!locked&&differential!=1)return 0;
            float limit=locked?Mathf.Abs(torque)*.94f+160:Mathf.Abs(torque)*.46f;
            // Opposed torques damp wheel speed differences without adding net drive torque.
            return Mathf.Clamp((left-right)*(locked?5f:1.8f),-limit,limit);
        }
        public float coolantC=82;
        public int cooling;
        public float ThermalPower=>1-.58f*Mathf.InverseLerp(108,133,coolantC);
        public void HeatStep(float dt,float rpm,float load,float speed){
            if(coolantC<20)coolantC=82;
            bool leak=issues.Contains(12)&&!done.Contains(12);
            float air=Mathf.Clamp01(Mathf.Abs(speed)/30);
            float demand=Mathf.Abs(load)*Mathf.InverseLerp(850,6000,rpm);
            float heat=.38f+demand*(2.2f+2*(BoostFactor(rpm)-1)+Mathf.Max(0,-FuelTrim(rpm))*.05f);
            float removal=(.042f+air*.016f+cooling*.025f)*(leak?.32f:1);
            coolantC=Mathf.Clamp(coolantC+dt*(heat-Mathf.Max(0,coolantC-75)*removal),20,140);
        }
        public bool nitrousKit;
        public float bottle;
        public float Inject(bool held,float dt,float throttle,float speed,float rpm){
            if(EngineDead||!held||!nitrousKit||runInStage!=0||coolantC>=108||bottle<=0||
                dt<=0||throttle<.8f||speed<4||rpm<1800||rpm>6100)return 1;
            float used=Mathf.Min(dt,bottle);
            bottle-=used;
            coolantC+=used*2.5f;
            return 1+.35f*used/dt;
        }
        public int suspensionKit,ownedSuspension,frontRide,rearRide;
        public float RideOffset(int axle){
            float kit=suspensionKit==1?-.035f:suspensionKit==2?.06f:suspensionKit==3?.12f:0;
            return kit+.01f*Mathf.Clamp(axle==0?frontRide:rearRide,-2,2);
        }
        public float TravelScale=>suspensionKit==1?.85f:suspensionKit==2?1.2f:suspensionKit==3?1.4f:1;
        public bool barnFind,uninspected;
        public void SurveyBarn(){
            if(!uninspected)return;
            foreach(int id in issues)inspections|=1<<id;
            uninspected=false;
        }
        public int incident,remediation;
        public string IncidentName=>incident==1?"Flood damage":incident==2?"Fire damage":"";
        public bool UnsafeSalvage=>uninspected||incident!=0&&remediation<2;
        public void MarkIncident(int kind){
            if(incident!=0||kind<1||kind>2)return;
            incident=kind;
            foreach(int fault in kind==1?new[]{0,3,4}:new[]{3,6,12})
                if(!issues.Contains(fault))issues.Add(fault);
            if(kind==1){mud=.95f;rust=Mathf.Max(.42f,rust);}
            else{paint=0x443932;roof=0x231f1d;}
        }
        public bool Rollback=>model==19||model==43||model==48||model==66;
        public bool salvageTitle;
        public int inspectedDay;
        public bool Salvage=>salvageTitle||barnFind||incident>0;
        public string InspectionFault(){
            if(UnsafeSalvage)return "Survey and treat the vehicle first";
            if(Incomplete)return "Refit parts and refill fluids";
            foreach(int i in issues)
                if(i!=6&&!done.Contains(i))return "Repair "+YardCatalog.Get.problems[i].l;
            if(!FrameReady)return "F8   Complete alignment on the raised lift";
            foreach(int i in new[]{4,3,12}){
                int mask=1<<i;
                if((meterChecks&mask)==0||(meterFailed&mask)!=0)
                    return "F7   Pass "+(i==4?"Compression":i==3?"Charging":"Cooling");
            }
            return null;
        }
        public bool RoadLegal=>!Salvage||inspectedDay>0&&InspectionFault()==null;
        public float fuelUsed;
        public float Tank=>Type.m?18:Type.c?90:50;
        public float Litres=>Mathf.Max(0,Tank-fuelUsed);
        public void Burn(float metres,float throttle){
            if(metres<=0||throttle<=0)return;
            fuelUsed=Mathf.Min(Tank,fuelUsed+metres*(.001f+.002f*throttle));
        }
        public float Refuel(SaveData wallet,float seconds){
            if(seconds<=0||wallet.money<=0)return 0;
            float delivered=Mathf.Min(fuelUsed,seconds*4,wallet.money/2f);
            fuelUsed-=delivered;wallet.money=Mathf.Max(0,wallet.money-2*delivered);
            return delivered;
        }
        public int meetDay,sprintDay,derbyDay;
        public float bestSprint;
        public int ShowScore=>Mathf.Clamp((clean?20:0)+(paint>=0?20:0)+(graphics!=0?15:0)+(kit[2]>0?15:0)+
            (windowFilm>0?10:0)+(pipeSize>0?10:0)+(suspensionKit>0?10:0)-Mathf.RoundToInt(rust*30),0,100);
        public int SprintResult(int today,float seconds,bool won){
            if(bestSprint<=0||seconds<bestSprint)bestSprint=seconds;
            if(!won||sprintDay==today)return 0;
            sprintDay=today;return 210;
        }
        public int DerbyAward(int today){
            if(derbyDay==today)return 0;
            derbyDay=today;return 450;
        }
        public int plant;
        public static readonly string[] Machines={"Stock","Bulldozer","Wheel loader","Motor grader","Forest harvester","Mobile crane","Forklift","Snowplow"};
        public float ScoopCapacity=>plant==2?1.65f:model==11?.2f:model==16?.5f:1f;
        public bool rented;
        public float hoseWear;
        public bool HoseFailed=>hoseWear>=1;
        public void PumpHours(float seconds){
            if(seconds>0)hoseWear=Mathf.Min(1,hoseWear+seconds/300f);
        }
        public bool timber;
        public bool lifted;
        public bool personal;
        [Serializable] public class Dent {
            public Vector3 center,push;
            public float radius;
        }
        public List<Dent> dents=new List<Dent>();
        public void RecordDent(Vector3 center,Vector3 push,float radius){
            if(dents==null)dents=new List<Dent>();
            var dent=dents.Find(d=>(d.center-center).sqrMagnitude<.25f);
            if(dent==null){
                if(dents.Count>=16)return;
                dent=new Dent{center=center};dents.Add(dent);
            }
            dent.push=Vector3.ClampMagnitude(dent.push+push,.48f);
            dent.radius=Mathf.Max(dent.radius,radius);
        }
        public float crushFront,crushRear,crushSide;
        public int ImpactBill=>Mathf.CeilToInt(300*crushFront+160*crushRear+210*Mathf.Abs(crushSide));
        public void ImpactDamage(Vector3 local,Vector3 normal,float speed,float deltaV){
            float severity=Mathf.Clamp01((Mathf.Min(speed,deltaV)-3)/16f);
            if(severity<=0)return;
            float energy=severity*severity*(1+.4f*metalStress);
            float end=energy*Mathf.Abs(normal.z);
            if(local.z>=0)crushFront=Mathf.Clamp01(crushFront+end);
            else crushRear=Mathf.Clamp01(crushRear+end);
            if(Mathf.Abs(normal.x)>.05f)crushSide=Mathf.Sign(local.x)*Mathf.Clamp01(Mathf.Abs(crushSide)+energy*Mathf.Abs(normal.x));
        }
        public float CrashPower=>1-.62f*crushFront-.16f*crushRear;
        public float leftMount,rightMount,boxMount;
        public bool LooseMount=>leftMount>=1||rightMount>=1||boxMount>=1;
        public float MountDrive=>1-.22f*Mathf.Max(leftMount,rightMount)-.32f*boxMount;
        public void MountShock(Vector3 at,float delta){
            float step=Mathf.Clamp01((delta-7)/17);
            if(at.z<0)boxMount=Mathf.Clamp01(boxMount+step);
            else if(at.x<0)leftMount=Mathf.Clamp01(leftMount+step);
            else rightMount=Mathf.Clamp01(rightMount+step);
        }
        public static float Bushing(float travel,float speed,float damage){
            return (travel*63000+speed*1800)*(1-.92f*damage)+Mathf.Sign(travel)*Mathf.Max(0,Mathf.Abs(travel)-.04f)*120000;
        }
        public int disconnected;
        public static readonly string[] Leads={"Ignition feed","Pump relay","Left headlight","Right headlight","Brake hydraulic line","Lift supply","Bucket return"};
        public bool Connected(int i)=>(disconnected&(1<<i))==0;
        public bool HydraulicsLive=>Connected(5)&&Connected(6)&&!HoseFailed;
        public bool IgnitionLive=>!EngineDead&&Connected(0)&&Connected(1);
        public void ToggleLine(int i){
            if(i>=0&&i<(Type.c?7:5))disconnected^=1<<i;
        }
        public float odometerKm,bearingWear,padWear,discWear,treadWear;
        public void AccrueWear(float metres,float load,float braking,float slip,float steer){
            if(metres<=0)return;
            float km=metres*.001f;
            odometerKm+=km;
            bearingWear=Mathf.Clamp01(bearingWear+km*(1+2*load)/240);
            padWear=Mathf.Clamp01(padWear+km*braking/14);
            discWear=Mathf.Clamp01(discWear+km*(.14f+slip*11)/90);
            treadWear=Mathf.Clamp01(treadWear+km*(1+steer*1.4f+braking)/100);
        }
        public float WearLevel(int index)=>index==0?bearingWear:index==1?padWear:index==2?discWear:treadWear;
        public bool Renew(int index){
            if(index<0||index>3||WearLevel(index)<=0)return false;
            if(index==0)bearingWear=0;else if(index==1)padWear=0;else if(index==2)discWear=0;else treadWear=0;
            return true;
        }
        public float metalStress,jointStress;
        public int brokenJoints;
        public void StressCycle(float cycles){
            if(cycles<=0)return;
            metalStress=Mathf.Clamp01(metalStress+cycles*.2f);
            if(cage==0&&tubeStage==0)return;
            jointStress=Mathf.Clamp01(jointStress+cycles*(1+.5f*metalStress));
            if(jointStress<1)return;
            if(cage>0)cage--;else tubeStage--;
            brokenJoints++;jointStress=0;
        }
        public int failedSprings,failedDampers,bentArms;
        public void StrikeCorner(Vector3 at,float delta){
            int mask=1<<((at.z<0?2:0)+(at.x>=0?1:0));
            if(delta>=9)failedDampers|=mask;
            if(delta>=14)bentArms|=mask;
            if(delta>=18)failedSprings|=mask;
        }
        public float CornerSpring(int index)=>(failedSprings&(1<<index))!=0?.28f:1;
        public float CornerDamping(int index)=>(failedDampers&(1<<index))!=0?.12f:1;
        public float ArmBias(int index)=>(bentArms&(1<<index))!=0?(index%2==0?5:-5):0;
        public int CornerBill(int i)=>(CornerSpring(i)<1?95:0)+(CornerDamping(i)<1?70:0)+(ArmBias(i)!=0?120:0);
        public void RestoreCorner(int index){
            int keep=~(1<<index);failedSprings&=keep;failedDampers&=keep;bentArms&=keep;
        }
        // Rail pressure in bar. Rail reserve is included in Litres, not extra fuel.
        public float railBar=3.4f,pumpWear,filterClog,injectorWear,lineLeak;
        public float feedRate,returnRate,injectedRate;
        public float FuelStep(float dt,float rpm,float pedal,float speed,float lateral){
            if(dt<=0)return 0;
            float available=Litres;
            float rail=Mathf.Min(available,Mathf.Clamp(railBar,0,4)*.012f);
            float pickup=available<2?Mathf.Clamp01(1-Mathf.Abs(lateral)*.13f*(1-available/2)):1;
            float pump=Connected(1)?.145f*(1-.92f*pumpWear)*(1-.94f*filterClog)*pickup:0;
            float feed=Mathf.Min(Mathf.Max(0,available-rail),pump*dt);
            rail+=feed;
            float leak=Mathf.Min(rail,dt*lineLeak*.105f);
            rail-=leak;
            float pressure=Mathf.Clamp01(rail/.0408f);
            float demand=.00045f+.00000078f*Mathf.Max(0,rpm)+Mathf.Abs(pedal)*(.009f+.0028f*Mathf.Abs(speed));
            float inject=IgnitionLive?Mathf.Min(rail,demand*dt*Mathf.Sqrt(pressure)*(1-.75f*injectorWear)):0;
            rail-=inject;
            float returned=Mathf.Max(0,rail-.0408f);
            railBar=(rail-returned)/.012f;
            feedRate=feed/dt;returnRate=returned/dt;injectedRate=inject/dt;
            fuelUsed=Mathf.Min(Tank,fuelUsed+leak+inject);
            if(feed>0)pumpWear=Mathf.Clamp01(pumpWear+dt*(available<2?.0008f:.0001f));
            filterClog=Mathf.Clamp01(filterClog+feed*.002f);
            injectorWear=Mathf.Clamp01(injectorWear+inject*.0035f);
            if(!IgnitionLive||Litres<=0)return 0;
            return Mathf.Clamp01(inject/(dt*demand))*Mathf.InverseLerp(.15f,1,pressure);
        }
        public float FuelFault(int part)=>part==0?pumpWear:part==1?filterClog:part==2?injectorWear:lineLeak;
        public void FuelRepair(int part){
            if(part==0)pumpWear=0;else if(part==1)filterClog=0;else if(part==2)injectorWear=0;else lineLeak=0;
        }
        public int springTune,damperTune;
        public int transmission,ownedBoxes,clutch,ownedClutches;
        public bool ClutchFault => issues.Contains(13)&&!done.Contains(13);
        public float ClutchRating => clutch==2?1.65f:clutch==1?1.35f:1.05f;
        public float ClutchLimit => ClutchRating*(ClutchFault?.55f:1f)*(1-.48f*discWear);
        public int[] kit=new int[20],bike=new int[3];
        public List<int> issues=new List<int>(),done=new List<int>();
        public int warrantyOf;
        public bool Job => fee>0||warrantyOf>0;
        public bool Full => !EngineDead&&done.Count==issues.Count;
        public YardCatalog.Item Type => YardCatalog.Get.cars[model];
        public bool Wish => (wishEngine>0 && engine>=wishEngine)||(wishPaint>=0 && paint==wishPaint);
        public string Name => plant>0?Machines[plant]:custom ? "Custom " + Type.n.Replace("Custom ","") : Type.n;
    }

    [Serializable] public class YardEconomy
    {
        public int[] baySpills=new int[4];
        public int shopPlugs,ceilingOff,bayColor,worksColor;
        public int bayBrightness,worksBrightness;
        public bool rgbOwned;
        public int goal,slots,points,earned,rank,day,serial,daily,eventId=-1,active=-1;
        public int sold,repairs,painted,bikesSold,contracts,wishes,goals,decor;
        public int[] cores=new int[14],spares=new int[14];
        public int[] tools=new int[8],crew=new int[3],levels=new int[11],today=new int[9];
        public bool resolved;
        public float repairDelta,saleDelta;
        public int lastFreightDay,lastPitDay;
        public float bestPitTime;
        public int choreDay;
        public int[] choreSteps;
        public bool bayOpen,worksOpen;
        public bool heavyYard;
        public float winchHeat;
        public bool winchCutout;
        public void WinchDuty(float seconds,float load){
            winchHeat=Mathf.Clamp01(winchHeat+seconds*(winchCutout||load<=0?-.08f:.025f+.095f*Mathf.Clamp01(load)));
            if(winchHeat>=1)winchCutout=true;
            if(winchHeat<=.35f)winchCutout=false;
        }
        public float contractSoil;
        public int soilPaidDay=-1;
        public bool CreditFill(SaveData save,float volume,float distance){
            if(!heavyYard||distance<50||volume<=0||soilPaidDay==day)return false;
            contractSoil+=volume;
            if(contractSoil<2.999f)return false;
            contractSoil=0;soilPaidDay=day;save.money+=350;
            return true;
        }
        public float[] soil,bedSoil;
        public UnityEngine.Vector3[] truckPosition;
        public float[] truckYaw;
        public List<SoilDrop> drops;
        public List<EarthCut> cuts;
        public int RoadCount=>garage.Count(c=>!c.Type.c);
        public int MachineCount=>garage.Count-RoadCount;
        public bool RoomFor(ProjectCar c)=>c.Type.c?heavyYard&&MachineCount<MachineSlots:RoadCount<slots;
        public int MachineSlots=2;
        public int trailerStyle,towPaint,towRims;
        public float groundWet;
        public int paintSample;
        public int paintSample2,paintSample3;
        public int StoredSample(int slot){
            return slot==0?paintSample:slot==1?paintSample2:slot==2?paintSample3:0;
        }
        public bool SampleFinish(ProjectCar c,int target,int slot=0){
            if(slot<0||slot>2||target<0||target>3)return false;
            int color=target==0?c.paint:target==1?c.roof:target==2?c.graphicColor:c.rims;
            if(color<0||color>0xffffff)return false;
            if(slot==0)paintSample=color+1;else if(slot==1)paintSample2=color+1;else paintSample3=color+1;
            return true;
        }
        public int fogLevel;
        public void ApplyVisibility(){
            RenderSettings.fogStartDistance=fogLevel==2?6:fogLevel==1?30:70;
            RenderSettings.fogEndDistance=fogLevel==2?75:fogLevel==1?175:385;
        }
        public bool covered,trailer,won,dailyDone,rain,hydrant;
        public float market=1;
        public string message;
        public List<ProjectCar> lot=new List<ProjectCar>(),garage=new List<ProjectCar>(),offers=new List<ProjectCar>();
        public int houseStyle,wall,roof,extras;
        public YardCatalog C => YardCatalog.Get;
        public YardCatalog.Event News => eventId<0 ? null : C.events[eventId];
        public bool Decision => News!=null && eventId>=11 && eventId<=19 && !resolved;
        public void Choose(SaveData s,bool accept){
            if(!Decision)return;
            switch(eventId){
                case 11:if(accept){s.money+=500;repairDelta=.15f;}break;
                case 12:if(accept&&lot.Count>0){lot.Remove(lot.OrderBy(x=>x.buy).First());s.money+=350;}break;
                case 13:if(accept&&Pay(s,200))saleDelta=.1f;break;
                case 14:if(accept&&RoadCount<slots&&Pay(s,250)){var c=Generate(Rng.Range(0,6),Rng.Range(2,4));c.buy=250;garage.Add(c);}break;
                case 15:if(accept&&Pay(s,100))repairDelta=-.2f;break;
                case 16:s.money=Math.Max(0,s.money-(accept?150:300));break;
                case 17:if(accept)s.money+=250;else repairDelta=-.15f;break;
                case 18:if(accept)s.money+=300;else saleDelta=.12f;break;
                case 19:if(accept){saleDelta=.1f;repairDelta=.08f;}break;
            }
            resolved=true;message=accept?News.choice.yesText:News.choice.noText;
        }
        void Roll(SaveData s){
            repairDelta=saleDelta=0;resolved=false;
            var list=new List<int>{0,3,4,5,7,9,10,12,17,18,19,20};
            if(day>=4){list.AddRange(new[]{1,6,8});if(!covered)list.Add(2);}
            if(garage.Count>0)list.Add(11);
            if(s.money>=300)list.Add(13);
            if(s.money>=250&&RoadCount<slots)list.Add(14);
            if(s.money>=100&&garage.Any(c=>!c.Full))list.Add(15);
            if(s.money>=350)list.Add(16);
            eventId=list[Rng.Range(0,list.Count)];
            if(eventId==10)s.money+=100+day*6;
            rain=News.storm;
        }
        public float Growth => 1+.02f*(day-1);
        public ProjectCar Active => garage.Find(c=>c.uid==active);
        public static readonly string[] Starts={"Easy","Medium","Hard","Extra hard"};
        public static readonly int[] Cash={5000,1000,500,100},Pts={1000,400,100,0},Unlocked={8,4,2,0};
        public static YardEconomy Start(SaveData s,int difficulty,int target)
        {
            s.money=Cash[difficulty];
            var y=new YardEconomy{goal=target,slots=Math.Max(1,3-difficulty),covered=difficulty<3,
                points=Pts[difficulty],earned=Pts[difficulty],day=s.day,message="Buy a wreck or take a customer job. B opens your business from town."};
            for(int i=0;i<Unlocked[difficulty];i++)y.tools[i]=1;
            y.Refresh();
            return y;
        }
        static int Round(float x)=>Mathf.FloorToInt(x+.5f);
        public void Refresh()
        {
            market=Rng.Range(.9f,1.1f);
            lot.Clear();offers.Clear();
            var pool=Enumerable.Range(0,C.cars.Length).Where(i=>C.cars[i].t<=earned+crew[1]*400 && C.cars[i].t<99999999).ToList();
            for(int i=0;i<4+levels[8];i++){
                int model=i==0 && !covered?0:pool[Rng.Range(0,pool.Count)];
                var c=Generate(model,Rng.Range(2,5));
                c.buy=Round(c.Value*Rng.Range(.2f,.32f)*Mathf.Max(.5f,1-.08f*crew[1]+(News?.buy??0))*Growth);
                lot.Add(c);
            }
            string[] names={"Maya","Sam","Rosa","Dev","Lena","Omar","Tess","Kai"};
            for(int i=0;i<4+levels[6];i++){
                var options=pool.Where(j=>!C.cars[j].c&&C.cars[j].m==(i==3+levels[6])).ToList();
                if(options.Count==0)options.Add(0);
                float roll=Rng.value;
                int count=roll<.5f?Rng.Range(1,4):roll<.72f?Rng.Range(1,3):Rng.Range(4,7);
                var c=Generate(options[Rng.Range(0,options.Count)],count);
                c.kind=roll<.5f?"Repair":roll<.72f?"Rush":"Restoration";c.owner=names[i];
                c.due=day+(roll<.5f?(count==3?3:2):roll<.72f?0:Rng.Range(4,6));
                c.fee=Round(c.Value*(1.25f*c.issues.Sum(j=>C.problems[j].c)+.08f+.02f*count)*Rng.Range(.95f,1.05f)*(1+.1f*levels[5])*(roll<.5f?1:roll<.72f?1.35f:1.1f)*Growth);
                if(c.issues.Contains(6)&&tools[6]>0&&Rng.value<.45f){
                    c.wishPaint=C.paints[Rng.Range(0,C.paints.Length)].c;c.bonus=Round(.2f*c.fee);
                }else if(!c.Type.m&&tools[4]>0&&Rng.value<.35f){
                    c.wishEngine=tools[7]>0&&Rng.value<.5f?3:2;c.bonus=C.engines[c.wishEngine].cost+Round(c.fee*(c.wishEngine==3?.35f:.25f));
                }
                // New road-car contracts only. Existing saves keep their original work orders.
                if(!c.Type.m&&!c.Type.c&&c.uid%3!=0){
                    if(c.issues.Contains(12))c.intermittent=1<<12;
                    else if(c.issues.Contains(3))c.intermittent=1<<3;
                }
                offers.Add(c);
            }
            Array.Clear(today,0,today.Length);dailyDone=false;
            var possible=new List<int>();
            int work=garage.Sum(c=>c.issues.Count(i=>!c.done.Contains(i)&&tools[C.problems[i].tool]>0));
            for(int i=0;i<Math.Min(3,work);i++)possible.Add(i);
            if(garage.Exists(c=>!c.Job))possible.AddRange(new[]{3,5});
            if(RoadCount<slots)possible.Add(4);
            if(tools[6]>0&&garage.Exists(c=>c.issues.Contains(6)&&!c.done.Contains(6)))possible.Add(6);
            if(garage.Exists(c=>c.Job)||RoadCount<slots)possible.Add(7);
            if(tools[4]>0&&garage.Exists(c=>!c.Type.m&&c.engine<4))possible.Add(8);
            daily=possible.Count==0?7:possible[Rng.Range(0,possible.Count)];
            hydrant=true;
        }
        public int collectedSites;
        public static readonly int[] FindModels={5,1,34,0,5,1,0,5};
        public ProjectCar RecoverFind(int site){
            if(rollbackCargo==site+1||site<0||site>=FindModels.Length||(collectedSites&(1<<site))!=0)return null;
            int model=FindModels[site];
            if(!RoomFor(new ProjectCar{model=model}))return null;
            bool barn=site>=6;
            var wreck=Generate(model,barn?Rng.Range(2,8):4+site%3);
            if(site==1||site==3)wreck.MarkIncident(1);
            if(site==2||site==4)wreck.MarkIncident(2);
            wreck.salvageTitle=true;wreck.barnFind=wreck.uninspected=barn;
            wreck.rust=Mathf.Max(wreck.rust,.26f+site*.025f);wreck.mud=Mathf.Max(wreck.mud,.72f);wreck.clean=false;
            garage.Add(wreck);collectedSites|=1<<site;
            return wreck;
        }
        public int auctionDay,auctionBid,auctionClosed;
        public int ImpoundModel=>FindModels[(day+1)%6];
        public int ImpoundPrice=>auctionDay==day&&auctionBid>0?auctionBid+50:150;
        public bool ImpoundSold=>auctionClosed==day+1;
        public bool BidImpound(SaveData wallet){
            if(ImpoundSold||!RoomFor(new ProjectCar{model=ImpoundModel})||wallet.money<ImpoundPrice)return false;
            int bid=ImpoundPrice;
            auctionDay=day;
            int rival=150+100*((day*7+3)%4);
            if(bid<=rival){
                auctionBid=bid+50;
                message="Outbid by the salvage dealer at $"+auctionBid+". No charge.";
                return true;
            }
            if(!Pay(wallet,bid))return false;
            var lotCar=Generate(ImpoundModel,3+day%4);
            lotCar.MarkIncident(day%3);
            lotCar.salvageTitle=true;lotCar.buy=bid;lotCar.rust=.12f;
            garage.Add(lotCar);auctionClosed=day+1;
            message="Impound auction won. "+lotCar.Name+" moved to My bays for $"+bid+".";
            return true;
        }
        public bool Remediate(SaveData wallet,ProjectCar c){
            if(!garage.Contains(c)||c.incident==0||c.uninspected||!c.UnsafeSalvage||c==Active)return false;
            if(c.remediation==0){
                c.remediation=1;c.inspections|=1<<3;
                if(c.incident==1)c.mud=.25f;
                return true;
            }
            int charge=c.incident==1?85:140;
            if(!Pay(wallet,charge,c))return false;
            c.remediation=2;
            int fluid=c.incident==1?0:1;
            c.fluidDeficit=(c.fluidDeficit&~(127<<(fluid*7)))|(100<<(fluid*7));
            return true;
        }
        public int recoveryRig;
        public int rollbackCargo,rollbackOwner;
        public bool LoadFind(int site){
            if(Active==null||!Active.Rollback||rollbackCargo!=0||site<0||site>=FindModels.Length||
                (collectedSites&(1<<site))!=0||!RoomFor(new ProjectCar{model=FindModels[site]}))return false;
            rollbackCargo=site+1;rollbackOwner=active;return true;
        }
        public ProjectCar UnloadFind(SaveData wallet){
            if(rollbackCargo==0||rollbackOwner!=active||Active==null||!Active.Rollback)return null;
            int cargo=rollbackCargo;rollbackCargo=0;
            var wreck=RecoverFind(cargo-1);
            if(wreck==null){rollbackCargo=cargo;return null;}
            rollbackOwner=0;wallet.money+=250;return wreck;
        }
        public int scrapKg,crushed;
        public int ScrapWeight(ProjectCar c){
            int weight=YardFleet.Class(c)==1?1180:760;
            if(c.Off(17))weight-=170;
            for(int i=0;i<4;i++)if(c.Off(i))weight-=20;
            return Math.Max(100,Round(weight*(1-.45f*c.rust)));
        }
        public bool HasOrders(ProjectCar car)=>Freight.Exists(box=>box.owner==car.uid);
        public bool CanCrush(ProjectCar c)=>c!=null&&!HasOrders(c)&&!c.personal&&garage.Contains(c)&&c!=Active&&!c.Job&&!c.Type.c&&!c.Type.m&&
            !c.onHook&&c.toolJob==0&&c.motorDepth==0&&c.uid!=rollbackOwner;
        public bool Crush(SaveData data,ProjectCar c){
            if(!CanCrush(c))return false;
            int weight=ScrapWeight(c);
            if(!c.Off(17))cores[4]++;
            garage.Remove(c);crushed++;scrapKg+=weight;
            data.money+=weight/5;
            message="Recycled "+weight+" kg for $"+weight/5+".";
            return true;
        }
        public bool InspectTitle(ProjectCar c){
            if(!garage.Contains(c)||c==Active||!c.Salvage||c.Job)return false;
            string fault=c.InspectionFault();
            if(fault!=null){c.inspectedDay=0;message="Inspection failed   /   "+fault;return false;}
            c.inspectedDay=Math.Max(1,day);message="Inspection passed. Rebuilt title issued.";return true;
        }
        public int seasonShift;
        public float snow;
        public int Season=>(Math.Max(0,day-1)/7+seasonShift)%4;
        public string SeasonName=>new[]{"Spring","Summer","Autumn","Winter"}[Season];
        public bool Snowing=>Season==3&&rain;
        public void Accumulate(float dt){
            float before=snow;
            if(Snowing)snow=Mathf.Min(1,snow+dt/70f);
            else if(Season!=3)snow=Mathf.Max(0,snow-dt/(Season==1?36f:75f));
            Runoff(dt,Mathf.Max(0,before-snow));
            groundWet=Mathf.Clamp01(Mathf.MoveTowards(groundWet,rain&&!Snowing?1:0,dt/(rain&&!Snowing?24f:90f))+Mathf.Max(0,before-snow)*1.8f);
        }
        public int iceDay;
        public float[] iceStress;
        public bool CrackIce(int tile,float force){
            if(Season!=3||tile<0||tile>=98)return false;
            if(iceStress==null||iceStress.Length!=98||iceDay!=day){
                iceStress=new float[98];iceDay=day;
            }
            if(iceStress[tile]>=1)return false;
            iceStress[tile]=Mathf.Clamp01(iceStress[tile]+force);
            return iceStress[tile]>=1;
        }
        public float riverRise;
        public float FloodDepth=>Mathf.Max(0,riverRise-2);
        public void Runoff(float dt,float thaw){
            float rate=rain&&!Snowing?.043f:-.018f;
            riverRise=Mathf.Clamp(riverRise+dt*rate+thaw*2.5f,0,2.38f);
        }
        public bool InFlood(Vector3 p)=>FloodDepth>0&&Mathf.Abs(p.x-126)<18+FloodDepth*65&&Mathf.Abs(p.z)<253;
        public int wearDay;
        public float RoadWear=>.018f+.019f*groundWet+.019f*snow+(Season==3?.012f:0);
        public int assistedDay;
        public bool RoadCall=>assistedDay!=day+1;
        public bool Assist(SaveData s){
            if(!RoadCall)return false;
            assistedDay=day+1;s.money+=125;return true;
        }
        public int trailPaid;
        public float trailBest;
        public bool FinishTrail(SaveData wallet,float seconds){
            if(seconds<=0)return false;
            if(trailBest<=0||seconds<trailBest)trailBest=seconds;
            if(trailPaid==day+1)return false;
            trailPaid=day+1;wallet.money+=180;return true;
        }
        public ProjectCar OrderPlant(SaveData s,int kind,bool rent=false){
            if(!heavyYard||MachineCount>=2||kind<1||kind>=ProjectCar.Machines.Length||!Pay(s,rent?250:4500))return null;
            var unit=Generate(kind==2?21:16,0);
            unit.plant=kind;unit.rented=rent;unit.buy=rent?250:4500;garage.Add(unit);
            message=unit.Name+" ready in My bays.";return unit;
        }
        public void RecallRentals(){
            if(Active?.rented==true)active=-1;
            garage.RemoveAll(c=>c.rented);
        }
        public int[] aggregate=new int[2];
        public static readonly string[] Mix={"Soil","Gravel","Sand","Asphalt","Concrete"};
        public bool BuyMix(SaveData s,int truck,int mix){
            if(!heavyYard||bedSoil==null||truck<0||truck>1||bedSoil[truck]>.0001f||mix<1||mix>4||!Pay(s,100+mix*50))return false;
            aggregate[truck]=mix;bedSoil[truck]=3;return true;
        }
        public float paving;
        public int roadLayer,roadPayDay=-1;
        public static readonly Vector3 RoadSite=new Vector3(-178,0,-18);
        public int RequiredMix=>roadLayer==0?1:3;
        public bool Pave(SaveData wallet,Vector3 point,int mix,float amount){
            if(roadPayDay==day||amount<=0||mix!=RequiredMix||GameBalance.FlatDistance(point,RoadSite)>6)return false;
            paving+=amount;
            if(paving>=2.999f){
                paving=0;
                if(++roadLayer==2){roadPayDay=day;wallet.money+=1100;}
            }
            return true;
        }
        public bool footingsPaid;
        public bool InspectFootings(SaveData wallet,int ready){
            if(footingsPaid||ready<9)return false;
            footingsPaid=true;wallet.money+=950;return true;
        }
        public bool ReplaceHose(SaveData s,ProjectCar unit){
            if(!garage.Contains(unit)||!unit.Type.c||unit.hoseWear<=0||!Pay(s,85,unit))return false;
            unit.hoseWear=0;return true;
        }
        public int permitStamp;
        public bool LicensedHaul=>permitStamp==day+1;
        public bool BuyPermit(SaveData s){
            if(!heavyYard||LicensedHaul||!Pay(s,75))return false;
            permitStamp=day+1;return true;
        }
        public static Vector3 WorkPoint(float x,float z)=>new Vector3(x,WorldBuilder.Grade(x,z),z);
        public int logStamp;
        public bool TimberJob(SaveData wallet,ProjectCar machine,Vector3 tip){
            if(!machine.timber&&garage.Exists(u=>u.timber))return false;
            if(machine.plant!=4||logStamp==day+1||tip.y>WorldBuilder.Grade(tip.x,tip.z)+1.8f)return false;
            if(GameBalance.FlatDistance(tip,new Vector3(machine.timber?-134:-116,0,74))>3)return false;
            machine.timber=!machine.timber;
            if(!machine.timber){wallet.money+=650;logStamp=day+1;}
            return true;
        }
        public int craneStamp,forkStamp;
        public bool LiftPaid(int kind)=>(kind==5?craneStamp:forkStamp)==day+1;
        public bool RigLoad(SaveData wallet,ProjectCar unit,Vector3 hook){
            int k=unit.plant;
            if(k<5||k>6||LiftPaid(k)||(!unit.lifted&&garage.Exists(u=>u.plant==k&&u.lifted)))return false;
            var pad=WorkPoint(unit.lifted?-134:-116,k==5?52:36);
            if(GameBalance.FlatDistance(pad,hook)>2.5f||Mathf.Abs(hook.y-pad.y)>1.4f)return false;
            unit.lifted=!unit.lifted;
            if(!unit.lifted){
                if(k==5)craneStamp=day+1;else forkStamp=day+1;
                wallet.money+=k==5?800:500;
            }
            return true;
        }
        public int plowMask,plowStamp;
        public int ClearedLanes{
            get{
                int count=0;
                for(int i=0;i<12;i++)if((plowMask&(1<<i))!=0)count++;
                return count;
            }
        }
        public int Lane(Vector3 point){
            int i=Mathf.FloorToInt((point.x+210)/3);
            return i>=0&&i<12&&Mathf.Abs(point.z-2)<=1.65f?i:-1;
        }
        public float LocalSnow(Vector3 point){
            int i=Lane(point);
            return plowStamp==day+1&&i>=0&&(plowMask&(1<<i))!=0?0:snow;
        }
        public bool Plow(SaveData wallet,Vector3 edge,float forwardSpeed){
            int i=Lane(edge);
            if(i<0||Season!=3||snow<.1f||forwardSpeed<.3f||edge.y>.48f)return false;
            if(plowStamp!=day+1){plowStamp=day+1;plowMask=0;}
            if((plowMask&(1<<i))!=0)return false;
            plowMask|=1<<i;
            if(plowMask==4095)wallet.money+=750;
            return true;
        }
        [Serializable] public class Parcel {
            public int plan,finish;
            public bool Planned(int n)=>n>=0&&n<9&&(plan&(1<<n))!=0;
            public int Bays{
                get{int total=0;for(int n=0;n<9;n++)if(Planned(n))total++;return total;}
            }
            public static Vector3 Offset(int n)=>new Vector3((n%3-1)*5,0,(1-n/3)*6);
            public bool ToggleBay(int n,int zone){
                if(!owned||n<0||n>=9||finish!=0||(!Planned(n)&&Bays>=3+zone*3))return false;
                plan^=1<<n;return true;
            }
            public static readonly string[] Parts={"Slab","Frame","Roof","Siding","Wiring","Water pipe","Air line"};
            public static readonly int[] Costs={180,220,130,110,95,75,65};
            public int[] stock=new int[7];
            public int At(int n)=>Planned(n)?(finish>>(n*3))&7:0;
            public bool Install(int n,int step){
                if(!owned||!Planned(n)||step!=At(n)||step>=Parts.Length||stock[step]<1)return false;
                stock[step]--;finish+=1<<(3*n);return true;
            }
            public int Need(int step){
                int left=0;
                for(int n=0;n<9;n++)if(Planned(n)&&At(n)<=step)left++;
                return left-stock[step]-orders[step]-transit[step];
            }
            public int lines;
            public bool Started(int n)=>(lines&(1<<n))!=0;
            public bool Connect(int n,bool socket){
                int step=At(n);
                if(!owned||step<4||step>6||Started(n)!=socket||stock[step]<1)return false;
                if(socket&&!Install(n,step))return false;
                lines^=1<<n;return true;
            }
            public int ReadyBays{
                get{int count=0;for(int n=0;n<9;n++)if(At(n)==7)count++;return count;}
            }
            public int[] transit=new int[7],orders=new int[7];
            public int ArrivalCount=>orders.Sum();
            public int CarryCount=>transit.Sum();
            public void Receive(bool pickup){
                var loads=pickup?transit:orders;
                for(int j=0;j<7;j++){stock[j]+=loads[j];loads[j]=0;}
            }
            public int arrears,lastTax,lastMeter;
            public int Utilities{
                get{
                    int cost=0;
                    for(int n=0;n<9;n++){
                        int level=At(n);
                        if(level>=5)cost+=6;
                        if(level>=6)cost+=4;
                        if(level>=7)cost+=5;
                    }
                    return cost;
                }
            }
            public void Settle(SaveData wallet){
                int payment=Mathf.Clamp(Mathf.FloorToInt(wallet.money),0,arrears);
                arrears-=payment;wallet.money-=payment;
            }
            public int worker,completedShift;
            public bool Staffed=>worker>0&&ReadyBays>0;
            public bool branch;
            public int revenue,netToday,openedDay;
            public bool Trading=>branch&&Staffed&&arrears==0;
            public bool owned;
        }
        public Parcel[] parcels;
        public Parcel[] Lots=>parcels??(parcels=new[]{new Parcel(),new Parcel(),new Parcel()});
        public static readonly string[] Zones={"Residential","Commercial","Industrial"};
        public static readonly Vector3[] Sites={new Vector3(-64,0,158),new Vector3(62,0,158),new Vector3(208,0,158)};
        public static int LandPrice(int id)=>1500+1500*id;
        public bool BuyLand(SaveData s,int id){
            if(id<0||id>=3||Lots[id].owned||!Pay(s,LandPrice(id)))return false;
            Lots[id].owned=true;message=Zones[id]+" deed registered. M for map.";return true;
        }
        public bool PurchaseKit(SaveData wallet,Parcel site,int part,int vendor=-1){
            if(KitQuote(part,vendor)<0||!site.owned||site.Need(part)<=0||!Pay(wallet,KitQuote(part,vendor)))return false;
            if(vendor<0)site.orders[part]++;
            else site.transit[part]++;
            return true;
        }
        public static readonly Vector3[] Vendors={new Vector3(-64,0,11),new Vector3(72,0,11)};
        public static readonly string[] Shops={"Builders Supply","County Hardware"};
        public static int KitQuote(int part,int vendor){
            if(part<0||part>=Parcel.Costs.Length)return -1;
            if(vendor<0)return Parcel.Costs[part];
            if(vendor!=(part<4?0:1))return -1;
            return Parcel.Costs[part]-15;
        }
        public int principalDue,missedPayment;
        public bool Finance(SaveData wallet,int amount){
            if(principalDue>0||(amount!=2000&&amount!=5000))return false;
            principalDue=amount*11/10;installment=principalDue/10;
            wallet.money+=amount;message="Loan funded. Total repayable $"+principalDue;
            return true;
        }
        public int installment;
        public void ServiceNote(SaveData wallet,bool prepay){
            if(principalDue<=0)return;
            int due=Math.Min(principalDue,installment+missedPayment);
            int paid=Math.Max(0,Math.Min(Mathf.FloorToInt(wallet.money),prepay?principalDue:due));
            wallet.money-=paid;principalDue-=paid;
            missedPayment=Math.Max(0,(prepay?missedPayment:due)-paid);
            if(principalDue==0)installment=0;
        }
        public void BillProperties(SaveData wallet){
            for(int i=0;i<Lots.Length;i++){
                var lot=Lots[i];
                if(!lot.owned)continue;
                lot.lastTax=LandPrice(i)/100;
                lot.lastMeter=lot.Utilities;
                lot.arrears+=lot.lastTax+lot.lastMeter;
                lot.Settle(wallet);
            }
        }
        public static readonly string[] StaffNames={"Vacant","Maya","Lee","Sam"};
        public static readonly string[] Trades={"","engine cooling exhaust","body paint","brakes tires suspension"};
        public int[] tradeXP=new int[4];
        public int RankOf(int worker)=>1+Math.Min(2,tradeXP[worker]/3);
        public bool StaffSite(SaveData wallet,Parcel lot,int worker){
            if(!lot.owned||lot.ReadyBays==0||worker<0||worker>3||lot.worker==worker)return false;
            if(worker!=0&&(lot.worker!=0||Lots.Any(p=>p.worker==worker)||!Pay(wallet,150)))return false;
            lot.worker=worker;return true;
        }
        public void WorkShift(SaveData wallet,Parcel site){
            site.completedShift=0;
            if(!site.Staffed||site.arrears!=0)return;
            int worker=site.worker;
            foreach(var project in garage){
                if(project==Active||project.Incomplete||project.rented||project.UnsafeSalvage||project.Type.c&&!heavyYard)continue;
                foreach(int issue in project.issues){
                    if(Pending(project,issue)!=null||project.done.Contains(issue)||project.NeedsDiagnosis(issue)||tools[C.problems[issue].tool]==0)continue;
                    if(!Trades[worker].Split(' ').Contains(C.problems[issue].k))continue;
                    if(!Pay(wallet,40))return;
                    Fix(wallet,project,issue,true,true);
                    tradeXP[worker]++;
                    if(++site.completedShift>=Math.Min(site.ReadyBays,RankOf(worker)))return;
                }
            }
        }
        public bool OpenLocation(SaveData wallet,int id){
            var site=Lots[id];
            if(!site.owned||site.branch||!site.Staffed||site.arrears>0||!Pay(wallet,400))return false;
            site.branch=true;site.openedDay=day;return true;
        }
        public void TradeLocations(SaveData wallet){
            for(int id=0;id<3;id++){
                var site=Lots[id];
                if(site.openedDay==day)continue;
                site.openedDay=day;site.netToday=0;
                if(!site.Trading)continue;
                int capacity=Math.Min(site.ReadyBays,RankOf(site.worker))-site.completedShift;
                int visits=Math.Min(capacity,1+(day+id)%3);
                if(visits<=0)continue;
                site.netToday=visits*(125+id*30-40);
                tradeXP[site.worker]+=visits;
                site.revenue+=site.netToday;wallet.money+=site.netToday;
            }
        }
        [Serializable] public class Shipment {
            [NonSerialized] public Transform visual;
            public bool OnBench=>place==2;
            public bool Ready=>unpacked&&OnBench;
            public Vector3 Station=>Bench+new Vector3(slot%4*1.4f,.86f,-slot/4*1.45f);
            public void SetDown(Vector3 at){
                straps=0;slide=0;lost=false;carrier=0;place=9;ground=at;
                if(GameBalance.FlatDistance(at,Bench)<3){place=2;ground=Station;}
            }
            public string Location{
                get{
                    switch(place){
                        case 0:return "Dock "+(slot+1);
                        case 1:return "In hand";
                        case 2:return "Receiving "+(slot+1);
                        case 3:return "Hoist";
                        case 4:return "Forklift";
                        case 5:return "Truck / "+straps+" straps";
                        case 6:case 7:case 8:return Stores[place-6]+" "+(bin+1);
                        default:return lost?"Lost":"Ground";
                    }
                }
            }
            public bool Matches(string query)=>string.IsNullOrWhiteSpace(query)||
                (Label+" "+Location+" "+YardCatalog.Get.cars[model].n+" "+owner).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
            public int bin;
            public static readonly string[] Stores={"Shelf","Cabinet","Container"};
            public static Vector3 StoreAt(int i)=>new Vector3(-17-4*i,0,-22);
            public static Vector3 BinAt(int i,int slot)=>StoreAt(i)+new Vector3((slot%2-.5f)*1.48f,.16f+(slot/2)*1.18f,0);
            public float slide;
            public bool lost;
            public bool ShiftCargo(float speed,float force,float seconds){
                if(place!=5||straps>=2||speed<2||seconds<=0)return false;
                float threshold=straps==0?4f:8f;
                float risk=Mathf.Max(0,force-threshold)*.26f+Mathf.Max(0,speed-(straps==0?50:85))*.012f;
                slide=Mathf.Clamp01(slide+seconds*(risk>0?risk:-.18f));
                return slide>=1;
            }
            public int straps;
            public bool Ratchet(){
                if(place!=5||straps>=2)return false;
                straps++;slide=0;return true;
            }
            public int carrier;
            public bool unpacked;
            public bool Unpack(){
                if(unpacked)return false;
                unpacked=true;return true;
            }
            public int id,owner,model,part,price,slot,place;
            public Vector3 ground;
            public string product;
            public int upgrade,category,choice;
            public string Label=>"#"+id+" "+(upgrade==3?product:upgrade==1?YardCatalog.Get.engines[choice].n:upgrade==2?YardCatalog.Get.kits[category].items[choice].n:YardCatalog.Get.problems[part].l);
            public static Vector3 Dock=>new Vector3(-47,0,-13);
            public static Vector3 Bench=>new Vector3(-19,0,-13);
            public Vector3 Origin=>Dock+new Vector3(slot%4*1.55f,0,-slot/4*1.65f);
            public Vector3 Position=>place==0?Origin:ground;
            public bool Fits(ProjectCar car)=>model==car.model&&car.issues.Contains(part)&&!car.done.Contains(part);
        }
        public List<Shipment> consignments;
        public List<Shipment> Freight=>consignments??(consignments=new List<Shipment>());
        public int nextShipment;
        public Shipment Pending(ProjectCar car,int part)=>Freight.Find(v=>v.upgrade==0&&v.owner==car.uid&&v.part==part);
        public Shipment OrderPart(SaveData wallet,ProjectCar car,int part,int model=-1){
            if(model< -1||model>=C.cars.Length)return null;
            if(!garage.Contains(car)||!car.issues.Contains(part)||car.done.Contains(part)||car.materials||Pending(car,part)!=null)return null;
            int slot=0;
            while(Freight.Exists(box=>box.slot==slot))slot++;
            int price=Math.Max(1,FixCost(car,part));
            if(slot>=16||!Pay(wallet,price))return null;
            var box=new Shipment{id=++nextShipment,owner=car.uid,model=model<0?car.model:model,part=part,price=price,slot=slot};
            Freight.Add(box);message=box.Label+" delivered to Parts Dock. M for map.";return box;
        }
        public bool InstallOrder(SaveData wallet,ProjectCar car,Shipment box){
            if(!Freight.Contains(box)||box.upgrade!=0||!box.Ready||!garage.Contains(car)||!box.Fits(car)||tools[C.problems[box.part].tool]==0||car.NeedsDiagnosis(box.part)||car.Type.c&&!heavyYard)return false;
            Fix(wallet,car,box.part,true);
            if(!car.done.Contains(box.part))return false;
            car.spent+=box.price;
            if(car.Job)car.jobCosts[box.part]+=box.price;
            Freight.Remove(box);return true;
        }
        public Shipment HeldPart=>Freight.Find(p=>p.place==1||p.place==3);
        public bool TakePart(Shipment box){
            if(box==null||!Freight.Contains(box)||HeldPart!=null||box.part==4||!box.unpacked)return false;
            box.lost=false;box.place=1;return true;
        }
        public bool SlingEngine(Shipment box){
            if(box==null||!Freight.Contains(box)||HeldPart!=null||box.part!=4||!box.unpacked)return false;
            box.lost=false;box.place=3;return true;
        }
        public Shipment ForkCargo=>Freight.Find(p=>p.place==4);
        public bool LoadPallet(ProjectCar truck,Shipment box,Vector3 hook){
            if(truck==null||truck.plant!=6||truck.lifted||ForkCargo!=null||!Freight.Contains(box)||(box.place!=0&&box.place!=9))return false;
            if(Vector3.Distance(hook,box.Position)>1.45f||hook.y-box.Position.y>.8f)return false;
            box.ground=box.Position;box.lost=false;box.carrier=truck.uid;box.place=4;return true;
        }
        public bool StowPart(Shipment box,int store){
            if(box==null||HeldPart!=box||store<0||store>=3)return false;
            int bin=0;
            while(bin<4&&Freight.Exists(p=>p.place==6+store&&p.bin==bin))bin++;
            if(bin==4)return false;
            box.place=6+store;box.bin=bin;box.ground=Shipment.BinAt(store,bin);return true;
        }
        public Shipment TruckCargo=>Freight.Find(box=>box.place==5);
        public bool LoadBed(Shipment box,ProjectCar truck,Vector3 bed){
            if(box==null||HeldPart!=box||TruckCargo!=null||truck==null||truck.Type.c)return false;
            box.ground=bed;box.carrier=truck.uid;box.place=5;box.straps=0;return true;
        }
        public bool RefundOrder(SaveData wallet,Shipment box,Vector3 pos){
            if(!Freight.Contains(box)||GameBalance.FlatDistance(pos,box.place==0?box.Origin:Shipment.Dock)>4)return false;
            if(box.place!=0&&box.place!=1&&box.place!=3&&!(box.place==9&&GameBalance.FlatDistance(box.ground,Shipment.Dock)<4))return false;
            wallet.money+=box.price;Freight.Remove(box);return true;
        }
        public Shipment Accessory(ProjectCar car,int kind,int category)=>Freight.Find(b=>b.owner==car.uid&&b.upgrade==kind&&b.category==category);
        public bool UpgradeOrder(SaveData wallet,ProjectCar car,int kind,int category,int choice){
            if(!garage.Contains(car)||car.Incomplete||car.rented||kind<1||kind>2)return false;
            int price;
            if(kind==1){
                if(choice<=car.engine||choice>=C.engines.Length||category!=0||tools[4]==0||choice>=3&&tools[7]==0||car.issues.Contains(4)&&!car.done.Contains(4))return false;
                price=C.engines[choice].cost;
            }else{
                if(category<0||category>=C.kits.Length||category>=car.kit.Length||choice<0||choice>=C.kits[category].items.Length||car.Job||car.Type.m||
                    !car.custom&&category!=2||!YardFleet.Supports(car,category,choice))return false;
                price=C.kits[category].items[choice].cost;
            }
            var ticket=Accessory(car,kind,category);
            if(ticket==null){
                int slot=0;
                while(Freight.Exists(b=>b.slot==slot))slot++;
                if(slot>=16||!Pay(wallet,price))return false;
                Freight.Add(new Shipment{id=++nextShipment,slot=slot,price=price,owner=car.uid,model=car.model,part=kind==1?4:1,upgrade=kind,category=category,choice=choice});
                message="Upgrade sent to Parts Dock. M for map.";return true;
            }
            if(ticket.choice!=choice||ticket.model!=car.model||!ticket.Ready)return false;
            if(kind==1){car.engine=choice;car.motorOrigin=0;car.NewLongBlock();today[8]++;Award(7);}
            else car.kit[category]=choice;
            car.spent+=ticket.price;Freight.Remove(ticket);message="Installed "+ticket.Label;return true;
        }
        public bool SupplyMod(SaveData wallet,ProjectCar car,int group,int option,int cost,string title){
            if(car.Job||!garage.Contains(car)||cost<0)return false;
            var ticket=Accessory(car,3,group);
            if(ticket!=null){
                if(ticket.choice!=option||!ticket.Ready||ticket.model!=car.model)return false;
                car.spent+=ticket.price;Freight.Remove(ticket);message="Installed "+title;return true;
            }
            if(cost==0)return true;
            int slot=0;
            while(Freight.Exists(b=>b.slot==slot))slot++;
            if(slot>=16||!Pay(wallet,cost))return false;
            Freight.Add(new Shipment{id=++nextShipment,slot=slot,price=cost,owner=car.uid,model=car.model,part=1,upgrade=3,category=group,choice=option,product=title});
            message=title+" sent to Parts Dock. Return here after receiving.";
            return false;
        }
        // Freight logic
        public bool homeowner;
        public int furniture;
        public static readonly int[] DecorPrice={220,160,95,65};
        public static readonly string[] Furnish={"Bed","Sofa","Dining table","Reading lamp"};
        public int personalCash;
        public bool PersonalPay(SaveData s,int price){
            if(price<0||personalCash<price){
                message="Not enough personal funds. Transfer in Personal life / Banking.";return false;
            }
            personalCash-=price;return true;
        }
        public bool TransferCash(SaveData s,int amount,bool toPersonal){
            if(amount<=0)return false;
            if(toPersonal){
                if(amount>int.MaxValue-personalCash||!Pay(s,amount))return false;
                personalCash+=amount;
            }else{
                if(!PersonalPay(s,amount))return false;
                s.money+=amount;
            }
            TextPhone("Transfer $"+amount+" to "+(toPersonal?"personal":"business")+". Personal balance $"+personalCash);
            message="Transfer complete. Business $"+Mathf.FloorToInt(s.money)+" / personal $"+personalCash;
            return true;
        }
        public bool BuyHome(SaveData s){
            if(homeowner||!PersonalPay(s,4800))return false;
            tenant=false;homeowner=true;message="Home purchased. Find it on M.";return true;
        }
        public bool FurnishHome(SaveData s,int id){
            if(!homeowner||id<0||id>=4||(furniture&(1<<id))!=0||!PersonalPay(s,DecorPrice[id]))return false;
            furniture|=1<<id;return true;
        }
        public bool tenant;
        public int rentDay;
        public bool Lease(SaveData wallet,bool introductory=false){
            if(tenant||homeowner||!introductory&&!PersonalPay(wallet,35))return false;
            tenant=true;rentDay=day+1;return true;
        }
        public void CollectRent(SaveData wallet){
            if(!tenant||day<rentDay)return;
            if(PersonalPay(wallet,35))rentDay=day+1;
            else{tenant=false;TextPhone("Lease ended. Rent requires $35 in personal funds.");}
        }
        public void PersonalCredit(SaveData wallet,int amount){personalCash+=amount;}
        public int Retail(int model)=>Math.Max(600,C.cars[model].v);
        public ProjectCar BuyPersonal(SaveData wallet,int model){
            if(model<0||model>=C.cars.Length||C.cars[model].c||RoadCount>=slots||!PersonalPay(wallet,Retail(model)))return null;
            var car=Generate(model,0);car.clean=true;car.personal=true;car.buy=Retail(model);
            garage.Add(car);message="Personal vehicle ready in My bays.";return car;
        }
        public List<string> inbox=new List<string>();
        public int gps,callStamp;
        public void TextPhone(string body){
            if(inbox==null)inbox=new List<string>();
            inbox.Insert(0,"Day "+day+" / "+body);
            if(inbox.Count>12)inbox.RemoveRange(12,inbox.Count-12);
        }
        public bool CallFuel(SaveData wallet){
            if(Active==null||Active.fuelUsed<5||callStamp==day+1||!PersonalPay(wallet,25))return false;
            Active.fuelUsed-=5;callStamp=day+1;TextPhone("Fuel service delivered 5 L to "+Active.Name+" for $25.");return true;
        }
        public int marketStamp,marketSold;
        public int ListingModel(int slot){
            int id=(day*5+slot*7)%C.cars.Length;
            while(C.cars[id].c)id=(id+1)%C.cars.Length;
            return id;
        }
        public bool ListingSold(int slot)=>marketStamp==day+1&&(marketSold&(1<<slot))!=0;
        public int ListingCost(int slot)=>Retail(ListingModel(slot))*(55+slot*10)/100;
        public ProjectCar BuyListing(SaveData wallet,int slot){
            if(slot<0||slot>2||ListingSold(slot)||RoadCount>=slots||!PersonalPay(wallet,ListingCost(slot)))return null;
            if(marketStamp!=day+1){marketStamp=day+1;marketSold=0;}
            marketSold|=1<<slot;
            var ride=Generate(ListingModel(slot),2-slot);
            ride.buy=ListingCost(slot);ride.personal=true;garage.Add(ride);
            TextPhone("Keys for "+ride.Name+" delivered. Check My bays.");return ride;
        }
        public int PrivateBid(ProjectCar car)=>Math.Max(0,Round(car.buy*(.78f+((car.uid+day)%5)*.025f)*(1-car.rust)));
        public bool AcceptBid(SaveData wallet,ProjectCar car){
            if(!garage.Contains(car)||!car.personal||car==Active||car.Incomplete||!car.Full||car.NeedsRetest||Freight.Exists(p=>p.owner==car.uid))return false;
            int payment=PrivateBid(car);garage.Remove(car);PersonalCredit(wallet,payment);
            TextPhone("Buyer collected "+car.Name+". Paid $"+payment);return true;
        }
        public int enrolled,licenses;
        public int[] hoursLogged=new int[3];
        public static readonly string[] Courses={"Powertrain","Body repair","Chassis"};
        public int CourseFor(int issue){
            for(int i=1;i<=3;i++)if(Trades[i].Split(' ').Contains(C.problems[issue].k))return i-1;
            return -1;
        }
        public bool Enroll(SaveData wallet,int id){
            if(id<0||id>2||(enrolled&(1<<id))!=0||!PersonalPay(wallet,120))return false;
            enrolled|=1<<id;return true;
        }
        public void LogPractice(int issue){
            int id=CourseFor(issue);
            if(id<0||(enrolled&(1<<id))==0||(licenses&(1<<id))!=0)return;
            if(++hoursLogged[id]>=3){
                licenses|=1<<id;TextPhone(Courses[id]+" certified. Matching repairs now cost 15% less.");
            }
        }
        public float TrainingRate(int issue){
            int id=CourseFor(issue);
            return id>=0&&(licenses&(1<<id))!=0?.85f:1;
        }
        public int outfit,wardrobe;
        public bool visor;
        public static readonly string[] Clothes={"Rust canvas","Blue denim","Safety yellow","Welding visor"};
        public bool Dress(SaveData wallet,int id){
            if(id<0||id>3)return false;
            if(id>0&&(wardrobe&(1<<id))==0&&!PersonalPay(wallet,id==3?95:45))return false;
            wardrobe|=1<<id;
            if(id==3)visor=!visor;else outfit=id;
            return true;
        }
        public bool needsEnabled;
        public float hunger,fatigue;
        public float PaceFactor=>!needsEnabled?1:1-.22f*Mathf.InverseLerp(65,100,hunger)-.28f*Mathf.InverseLerp(65,100,fatigue);
        public void AwakeHours(float hours){
            if(!needsEnabled||hours<=0)return;
            hunger=Mathf.Min(100,hunger+hours*5);
            fatigue=Mathf.Min(100,fatigue+hours*5.5f);
        }
        public void Slept(float hours){
            if(needsEnabled)fatigue=Mathf.Max(0,fatigue-Mathf.Clamp(hours,0,24)*19);
        }
        public bool Meal(SaveData wallet){
            if(!needsEnabled||hunger<=0||!PersonalPay(wallet,8))return false;
            hunger=Mathf.Max(0,hunger-60);return true;
        }
        ProjectCar Generate(int model,int count)
        {
            var c=new ProjectCar{model=model,uid=++serial};c.Trailer();
            string[] pool=c.Type.c?"hydraulics tracks engine body paint fluids suspension exhaust cooling".Split(' '):
                (c.Type.m?"fluids brakes tires electrical engine paint suspension exhaust cooling clutch frame":"fluids brakes tires electrical engine body paint suspension exhaust cooling clutch").Split(' ');
            c.issues=pool.OrderBy(k=>Rng.value).Take(count).Select(k=>Array.FindIndex(C.problems,p=>p.k==k)).ToList();
            return c;
        }
        public int FixCost(ProjectCar c,int i)
        {
            var p=C.problems[i];
            return c.materials?0:Round(TrainingRate(i)*c.Value*p.c*(1-.06f*levels[0])*(1-.08f*levels[3])*(1-.04f*levels[10])*(1-.1f*Math.Max(0,tools[p.tool]-1))*(1+repairDelta+(News?.rep??0))*Growth);
        }
        public int Price(ProjectCar c)
        {
            if(c.rented||c.warrantyOf>0)return 0;
            if(c.EngineDead&&!c.Job)return Round(c.buy*.22f);
            if(c.personal)return Round(c.buy*.75f*(1-c.rust));
            if(c.plant!=0)return Round(3600*(1-c.rust)*(1-.25f*c.hoseWear));
            if(c.Job)return c.AgreedFee+c.tip+(c.Wish?c.bonus:0);
            float mods=c.glow>=0?.04f:0,kit=0,bike=0;
            for(int i=0;i<C.graphics.Length;i++)if((c.graphics&(1<<i))!=0)mods+=C.graphics[i].bonus;
            for(int i=0;i<c.kit.Length;i++)kit+=C.kits[i].items[c.kit[i]].bonus;
            for(int i=0;i<3;i++)bike+=C.bikes[i].bonus[c.bike[i]];
            return Round((c.RoadLegal?1f:.6f)*c.Value*(c.issues.Count==0?1f:.4f+.6f*c.done.Count/c.issues.Count)*(1+(tools[7]==0?0:.06f+.04f*tools[7]))*
                (1+.08f*levels[1])*(1+.04f*crew[2])*(1+(c.Full?.08f*levels[2]:0))*(1+C.engines[c.engine].bonus)*
                (1+bike)*(1+mods)*(1+kit)*(c.clean?1.05f:1)*(1+(c.custom?.1f*levels[9]:0))*market*
                (1+saleDelta+(News?.mkt??0)+(c.Full?(News?.full??0):0))*(1-c.rust)*Growth+(c.towIssues.Count>0?c.Value*.22f*c.towDone.Count/c.towIssues.Count*market:0));
        }
        public bool Pay(SaveData s,int price,ProjectCar c=null)
        {
            if(price<0||s.money<price){message="Not enough cash.";return false;}
            s.money-=price;if(c!=null)c.spent+=price;return true;
        }
        public void Acquire(SaveData s,ProjectCar c,bool friendly=false)
        {
            if(!RoomFor(c)||(!lot.Contains(c)&&!offers.Contains(c))||(!c.Job&&c.Type.c&&!trailer))return;
            if(!Pay(s,c.buy))return;
            if(c.Job){offers.Remove(c);if(friendly)c.tip=Round(.05f*c.fee);}
            else {lot.Remove(c);today[4]++;}
            garage.Add(c);message=c.Name+" moved to bay "+garage.Count+".";
            
        }
        public void Build(SaveData s,YardCatalog.Item b)
        {
            if((b.need==0?levels[9]==0:earned<b.need)||RoadCount>=slots||!Pay(s,b.cost))return;
            var c=new ProjectCar{uid=++serial,custom=true,value=b.v,model=b.index,buy=b.cost};
            c.issues=b.issues.Select(k=>Array.FindIndex(C.problems,p=>p.k==k)).ToList();
            c.Trailer();garage.Add(c);Award(8);if(b.need==0)Award(40);message=c.Name+" is ready to customize.";
        }
        public static int RebuildCost(int i)=>20+8*i;
        public bool RebuildCore(SaveData s,ProjectCar c,int i){
            if(cores[i]<=0||tools[C.problems[i].tool]==0||!Pay(s,RebuildCost(i),c))return false;
            cores[i]--;spares[i]++;message="Part shelved for any matching repair.";return true;
        }
        public bool FitRebuilt(SaveData s,ProjectCar c,int i){
            if(c.Type.c&&!heavyYard)return false;
            if(Pending(c,i)!=null||c.NeedsDiagnosis(i)||spares[i]<=0||(c.inspections&(1<<i))==0||!c.issues.Contains(i)||c.done.Contains(i)||tools[C.problems[i].tool]==0)return false;
            spares[i]--;Fix(s,c,i,true);return true;
        }
        public void Fix(SaveData s,ProjectCar c,int i,bool free=false,bool automated=false)
        {
            if(c.Type.c&&!heavyYard)return;
            if(!c.issues.Contains(i)||c.done.Contains(i)||(!free&&tools[C.problems[i].tool]==0))return;
            if(c.NeedsDiagnosis(i)){message="Use F7 to reproduce the intermittent fault before repair.";return;}
            if(!free&&Pending(c,i)!=null){message="Fit the prepaid part or return it at the Parts Dock first.";return;}
            int charge=free?0:FixCost(c,i);
            if(!free&&!Pay(s,charge,c))return;
            if(c.Job){
                Array.Resize(ref c.jobCosts,C.problems.Length);
                c.jobCosts[i]+=charge;
            }
            if(!free&&i!=0&&i!=5&&i!=6&&i!=7&&!c.materials)cores[i]++;
            if(c.Intermittent(i)){
                c.verified&=~(1<<i);c.meterChecks&=~(1<<i);c.meterFailed&=~(1<<i);
            }
            if(i==4)c.FreshEngine();
            if(!automated)LogPractice(i);
            c.done.Add(i);today[0]++;today[1]++;today[2]++;repairs++;
            if(i==6){painted++;today[6]++;}
            if(c.Full)Award(22);
            message=C.problems[i].l+" repaired on "+c.Name+".";
        }
        [Serializable] public class Receipt {
            public string heading;
            public int warrantyThrough,returnId;
            public string deliveredJson;
            [NonSerialized] ProjectCar snapshot;
            public ProjectCar delivered {
                get {
                    if(snapshot==null&&!string.IsNullOrEmpty(deliveredJson))
                        snapshot=JsonUtility.FromJson<ProjectCar>(deliveredJson);
                    return snapshot;
                }
            }
            public List<string> lines=new List<string>();
        }
        [Serializable] public class LedgerDay {
            public int day,sales,jobs,returns,revenue,cost;
            public int Net=>revenue-cost;
        }
        public List<LedgerDay> ledger=new List<LedgerDay>();
        public void RecordClose(ProjectCar c,int amount){
            if(ledger==null)ledger=new List<LedgerDay>();
            if(ledger.Count==0||ledger[0].day!=day)ledger.Insert(0,new LedgerDay{day=day});
            if(ledger.Count>7)ledger.RemoveAt(7);
            var entry=ledger[0];
            if(c.warrantyOf>0)entry.returns++;
            else if(c.Job)entry.jobs++;
            else entry.sales++;
            entry.revenue+=amount;
            entry.cost+=c.buy+c.spent;
        }
        public List<Receipt> receipts=new List<Receipt>();
        public int JobEstimate(ProjectCar c)=>c.buy+c.spent+c.issues.Except(c.done).Sum(i=>FixCost(c,i));
        public void QuoteJob(ProjectCar c){
            if(!c.Job||!garage.Contains(c)||c.issues.Any(i=>!c.done.Contains(i)&&(c.diagnosed&(1<<i))==0))return;
            c.quoted=true;c.estimate=JobEstimate(c);
            message="Estimated shop cost $"+c.estimate+"   /   Expected net $"+(Price(c)-c.estimate);
        }
        public void SubmitRevision(ProjectCar c,bool acceptCounter=false){
            if(c.warrantyOf>0||!c.Job||!garage.Contains(c)||!c.quoted||c.Full||
               c.issues.Any(i=>!c.done.Contains(i)&&(c.diagnosed&(1<<i))==0))return;
            int offer=acceptCounter?c.counterFee:c.ProposedFee;
            if(offer<=0||offer==c.AgreedFee)return;
            c.lastOffer=offer;c.quoteAttempts++;
            if(offer>c.CustomerLimit){
                c.counterFee=c.CustomerLimit>c.AgreedFee?c.CustomerLimit:0;
                message=c.owner+" declined $"+offer+". Current fee stays at $"+c.AgreedFee+".";
                return;
            }
            c.approvedFee=offer;c.counterFee=0;
            c.quoteStep=c.kind=="Rush"?3:c.kind=="Restoration"?2:1;
            if(!acceptCounter)c.quoteStep=Math.Max(-2,Math.Min(4,Round((offer-c.fee)*20f/c.fee)));
            c.estimate=JobEstimate(c);
            message=c.owner+" approved $"+offer+". Payment due at handover.";
        }
        public int RepairSpend(ProjectCar c,int id)=>c.jobCosts!=null&&id<c.jobCosts.Length?c.jobCosts[id]:0;
        public bool ReturnJob(Receipt original,int fault){
            if(original==null||!receipts.Contains(original)||original.returnId!=0||day>original.warrantyThrough)return false;
            var car=original.delivered;
            if(car==null||car.uid<=0||!car.done.Contains(fault)||!RoomFor(car))return false;
            var c=JsonUtility.FromJson<ProjectCar>(original.deliveredJson);
            c.warrantyOf=car.uid;c.uid=++serial;c.kind="Warranty";c.due=day+3;
            c.issues=new List<int>{fault};c.done.Clear();
            c.buy=c.spent=c.fee=c.tip=c.bonus=c.approvedFee=c.counterFee=c.lastOffer=c.quoteAttempts=c.estimate=0;
            c.jobCosts=null;c.quoted=c.roadVerified=false;
            c.leakTested=c.leakFailed=c.storedCodes=c.inspections=c.diagnosed=c.baseline=c.verified=c.meterChecks=c.meterFailed=0;
            c.intermittent&=1<<fault;c.fieldWork=null;c.wishPaint=-1;c.wishEngine=0;
            if(fault==5){c.railMm=null;c.glassReplaced=0;}
            garage.Add(c);original.returnId=c.uid;
            original.lines.Add("Warranty #"+c.uid+"    /    "+C.problems[fault].l+"    /    Customer $0");
            message="Warranty #"+c.uid+" in My bays. Shop covers repairs. Due day "+c.due;
            return true;
        }
        void FileReceipt(ProjectCar c,int total,int profit){
            if(receipts==null)receipts=new List<Receipt>();
            var receipt=new Receipt{heading="Day "+day+"    /    "+c.owner+"    /    "+c.Name+"    /    #"+c.uid};
            var lines=receipt.lines;
            if(c.warrantyOf>0){
                lines.Add("Warranty for #"+c.warrantyOf+"    /    Customer $0    /    Shop paid $"+c.spent);
            }else{
                receipt.warrantyThrough=day+3;
                // Prepaid materials were consumed on the original order.
                var delivered=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(c));
                delivered.materials=false;
                receipt.deliveredJson=JsonUtility.ToJson(delivered);
            }
            if(c.quoteAttempts>0){
                lines.Add("Original $"+c.fee+"    /    Agreed $"+c.AgreedFee+"    /    Proposals "+c.quoteAttempts);
                if(c.lastOffer>c.CustomerLimit)lines.Add("Declined $"+c.lastOffer+"    /    Prior fee retained");
            }
            lines.Add("Contract $"+c.AgreedFee+"     Tip $"+c.tip+"     Bonus $"+(c.Wish?c.bonus:0)+"     Paid $"+total);
            lines.Add(c.roadVerified?"Road test    /    Passed":"Road test    /    Not recorded");
            int recorded=0;
            foreach(int i in c.issues){
                int cost=RepairSpend(c,i);recorded+=cost;
                if(c.Intermittent(i))lines.Add((i==3?"Charging":"Cooling")+"    /    Baseline passed, stress failed, retest passed");
                lines.Add(C.problems[i].l+"    /    Completed    /    Direct cost $"+cost);
            }
            lines.Add("Other costs including materials $"+(c.spent+c.buy-recorded));
            if(c.quoted)lines.Add("Estimated cost $"+c.estimate+"    /    Actual minus estimate $"+(c.spent+c.buy-c.estimate));
            lines.Add("Total shop cost $"+(c.spent+c.buy)+"    /    Net $"+profit);
            receipts.Insert(0,receipt);if(receipts.Count>10)receipts.RemoveAt(10);
        }
        public void Sell(SaveData s,ProjectCar c)
        {
            if(c.rented||c.Incomplete||!garage.Contains(c)||c.uid==active||(c.Job&&!c.Full))return;
            if(HasOrders(c)){message="Fit outstanding parts or return them at the Parts Dock first.";return;}
            if(c.NeedsRetest){message="Pass the F7 stress retest before handover.";return;}
            int price=Price(c),profit=price-c.buy-c.spent,gain=profit>0?profit/5+1:0;
            if(c.personal){
                garage.Remove(c);PersonalCredit(s,price);message="Personal sale +$"+price;return;
            }
            if(c.Job)FileReceipt(c,price,profit);
            RecordClose(c,price);
            garage.Remove(c);s.money+=price;points+=gain;earned+=gain;today[5]+=Math.Max(0,profit);
            if(c.warrantyOf>0){message="Warranty #"+c.uid+" closed. Shop paid $"+c.spent;return;}
            if(c.Job){if(c.tip>0)Award(43);contracts++;today[7]++;if(c.Wish)wishes++;}
            else{sold++;today[3]++;if(c.Type.m)bikesSold++;if(price>=10000)Award(12);if(profit>0)Award(3);}
            message=c.Name+"   /   $"+price+" received   /   $"+profit+" net   /   +"+gain+" pts";
        }
        public void Next(SaveData s)
        {
            day=++s.day;
            TextPhone("Dispatch / New roadside job. Call for GPS directions.");
            CollectRent(s);
            BillProperties(s);
            ServiceNote(s,false);
            foreach(var lot in Lots)lot.Receive(false);
            // Settle prepaid orders before their vehicles leave at day change.
            int refund=0;
            for(int index=Freight.Count-1;index>=0;index--){
                var box=Freight[index];
                if(!garage.Exists(car=>car.uid==box.owner&&(car.rented||(car.Job&&car.due<day))))continue;
                refund+=box.price;
                Freight.RemoveAt(index);
            }
            s.money+=refund;
            RecallRentals();
            plowMask=0;
            if(roadLayer==2)roadLayer=0;
            int lost=garage.RemoveAll(c=>c.Job&&c.due<day);
            Roll(s);
            if(!covered)foreach(var c in garage)if(!c.Job)c.rust=Math.Min(.5f,c.rust+.03f+News.rust);
            if(levels[7]>0)s.money+=C.buildings[7].items.Take(levels[7]).Sum(level=>level.inc);
            Refresh();market=Mathf.Clamp(market+News.mkt,.7f,1.4f);
            var queue=garage.Where(c=>!c.Type.c||heavyYard).SelectMany(c=>c.issues.Where(i=>Pending(c,i)==null&&!c.done.Contains(i)&&tools[C.problems[i].tool]>0).Select(i=>new {c,i})).OrderByDescending(a=>FixCost(a.c,a.i)).Take(crew[0]+levels[4]).ToArray();
            foreach(var a in queue)Fix(s,a.c,a.i,true,true);
            foreach(var site in Lots)WorkShift(s,site);
            TradeLocations(s);
            message=News.t+"   /   "+lost+" expired   /   "+queue.Length+" crew repairs"+(refund>0?"   /   Parts refunded $"+refund:"");
            Check(s);
        }
        public static bool Has(int i)=>PlayerPrefs.HasKey("JG.award."+i);
        public static void Award(int i){if(!Has(i))PlayerPrefs.SetInt("JG.award."+i,1);}
        public void Check(SaveData s)
        {
            while(rank+1<C.stages.Length&&day>=C.stages[rank+1].day&&earned>=C.stages[rank+1].earn){
                rank++;s.money+=C.stages[rank].r;message+="   /   "+C.stages[rank].n+" +$"+C.stages[rank].r;
            }
            if(!dailyDone&&today[daily]>=C.daily[daily].n){
                dailyDone=true;goals++;s.money+=C.daily[daily].r;message+="   /   Daily goal +$"+C.daily[daily].r;
            }
            if(goal>0&&rank>=2&&s.money>=goal)won=true;
            bool[] unlocked={sold>0,sold>=10,sold>=25,false,repairs>0,RoadCount>=slots,won,false,false,false,
                crew.All(x=>x>0),tools.All(x=>x>0),false,day>=10,day>=30,day>=50,s.money>=50000,s.money>=100000,earned>=5000,
                goals>0,goals>=5,today[0]>=3,false,repairs>=10,repairs>=25,repairs>=50,contracts>0,contracts>=5,contracts>=10,contracts>=25,
                rank>=1,rank>=2,rank>=3,rank>=4,bikesSold>0,painted>0,painted>=10,wishes>0,wishes>=5,levels[9]>0,false,levels[10]>0,
                false,false,garage.Any(c=>c.graphics!=0||c.glow>=0),garage.Any(c=>c.graphics==(1<<C.graphics.Length)-1&&c.glow>=0)};
            for(int i=0;i<unlocked.Length;i++)if(unlocked[i])Award(i);
        }
    }
}





