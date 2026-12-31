using System;
using System.Linq;
using UnityEngine;

namespace JunkyardGarage
{
    public sealed partial class GameManager
    {
        void Fabricate(ref float y,ProjectCar c){
            if(c.Job){Note(ref y,"Fabrication is available for privately owned vehicles.");return;}
            if(c.Type.m||c.model==11||c.model==14||c.model==16||c.model==21){
                Note(ref y,c.Type.m?"Bikes use frame accessories instead of a cage.":"This machine has a fixed protective cab.");
            }else{
                Note(ref y,"WELD-IN CAGE     /     "+c.cage+" of 4 sections welded");
                if(c.cage==0&&!c.Incomplete){
                    TextAt(0,y,270,"Main hoop bend   "+(c.hoopRadius==0?"Stock":c.hoopRadius+" mm"));
                    if(Btn(275,y,105,"-10 mm",false,c.hoopRadius>80)&&c.BendHoop(c.hoopRadius-10))Changed();
                    if(Btn(387,y,119,c.hoopRadius==0?"Bend":"+10 mm",false,c.hoopRadius<180)&&c.BendHoop(Math.Max(80,c.hoopRadius+10)))Changed();
                    if(Btn(513,y,110,"Stock",false,c.hoopRadius!=0)&&c.BendHoop(0))Changed();
                    y+=55;
                }
                if(c.cage<4&&c.Incomplete)Note(ref y,"Reassemble the vehicle before welding the cage.");
                if(c.cage<4&&!c.Incomplete){
                    int cost=SteelCost[c.cage];
                    Note(ref y,Sections[c.cage]+"   /   $"+cost+"   /   Trace both joints in first person.");
                    if(Btn(0,y,270,Data.money>=cost?"Start welding":"Need $"+cost,true,Data.money>=cost)){
                        StartWeld(c);GUIUtility.ExitGUI();
                    }
                    y+=60;
                }
                string[] finishes={"Orange","Steel","Black","White","Body","Graphic"};
                for(int i=0;i<6;i++)if(Btn(i*106,y,101,finishes[i],c.cageFinish==i)){
                    c.cageFinish=i;Changed();GUIUtility.ExitGUI();
                }
                y+=54;
                if(c.cage>0)Row(ref y,"Remove last section",Sections[c.cage-1]+"   /   No refund","Cut out",()=>{c.cage--;});
            }
            if(!c.Type.m&&!c.Type.c){
                Note(ref y,"TUBE CHASSIS   /   "+c.tubeStage+" of 3    +"+c.TubeMass+" kg");
                if(!c.FrameReady)Note(ref y,"Reassemble and pass the four-point F8 survey first.");
                else if(c.tubeStage<3){
                    int price=FramePrices[c.tubeStage];
                    Row(ref y,FrameNames[c.tubeStage],"Plug in the MIG and weld both seams.","Weld $"+price,
                        ()=>StartFrameWeld(c),Data.money>=price);
                }
                if(c.tubeStage>0)Row(ref y,"Cut out "+FrameNames[c.tubeStage-1],"No steel refund","Remove",()=>{c.tubeStage--;},!c.Incomplete);
            }
            Row(ref y,"Brake package","Stock / street / competition   •   +15% per level",c.brakes==2?"Reset":"Upgrade $150",()=>{
                if(c.brakes==2)c.brakes=0;else if(Y.Pay(Data,150,c))c.brakes++;
            },c.brakes==2||Data.money>=150);
            Row(ref y,"Final drive",new[]{"Standard","Shorter • more torque","Taller • less torque"}[c.gear],"Change",()=>c.gear=(c.gear+1)%3);
            Row(ref y,"Tire width",new[]{"Factory","Wide","Extra wide"}[c.widthKit],"Change",()=>c.widthKit=(c.widthKit+1)%3);
            if(c.Type.m)Row(ref y,"Wheel style","Style "+c.kit[2],"Change",()=>c.kit[2]=(c.kit[2]+1)%11);
            if(c.graphics!=0)Row(ref y,"Remove graphics","Clears all applied graphics","Strip",()=>c.graphics=0);
            if(c.glow>=0)Row(ref y,"Remove underglow","Reinstallation costs apply","Remove",()=>c.glow=-1);
        }

        int workshop,receiptIndex;
        bool showReceipts,showLedger;
        void DrawSection(ref float y,ProjectCar c)
        {
            if(page==0){
                var impound=new ProjectCar{model=Y.ImpoundModel};
                if(Y.ImpoundSold)Note(ref y,"POLICE IMPOUND   /   Sold. A new lot opens tomorrow.");
                else{
                    bool spaceFree=Y.RoomFor(impound);
                    string leader=Y.ImpoundPrice==150?"Opening bid":"Rival bid $"+(Y.ImpoundPrice-50);
                    Row(ref y,"Impound   /   "+impound.Name+(Y.day%3==1?" (flood)":Y.day%3==2?" (fire)":""),spaceFree?leader+"   /   Pay only if you win":"Free a road bay to bid.",
                        "Bid $"+Y.ImpoundPrice,()=>Y.BidImpound(Data),spaceFree&&Data.money>=Y.ImpoundPrice);
                }
            }
            if(page<=2&&c==null){
                TextAt(0,y,620,page==1?"Your bays are empty. Visit the junkyard or take a customer job.":"No offers left. End the day for new stock.",20,Fog,80);return;
            }
            switch(page){
                case 0:case 2:
                    bool space=Y.RoomFor(c);if(c.Type.c&&!Y.heavyYard){YardOffer(ref y);break;}
                    bool tow=c.Type.c&&!Y.trailer&&!c.Job;
                    TextAt(0,y,635,c.Name,26,Sea,46);y+=52;
                    TextAt(0,y,638,c.Job?c.owner+"    /    "+c.kind+" job    /    Due day "+c.due:
                        "Full base value $"+c.Value+"    /    "+(c.Type.c?"Construction":c.Type.m?"Motorcycle":"Road vehicle"),18);y+=50;
                    if(!c.Job){
                        Row(ref y,"Move into a bay",tow?"Buy a trailer in Business first.":!space?"All bays are full.":"Repair, customize, drive or sell.","Buy   $"+c.buy,()=>{
                            Y.Acquire(Data,c);Page(1);selection=Y.garage.Count-1;workshop=0;
                        },space&&!tow&&Data.money>=c.buy);
                    }else{
                        Row(ref y,"“Can you get this sorted for me?”","Fee $"+c.fee+"   /   Friendly reply earns a 5% tip","Happy to help",()=>Accept(c,true),space);
                        Row(ref y,"Standard contract",space?"Materials are optional after acceptance.":"Free a bay first.","Accept",()=>Accept(c,false),space);
                        Row(ref y,"Turn down this offer","No fee or penalty.","Pass",()=>Y.offers.Remove(c));
                    }
                    if(c.bonus>0)Note(ref y,Wish(c));
                    foreach(int i in c.issues){
                        var p=Catalog.problems[i];
                        if(c.Job){Note(ref y,c.Intermittent(i)?Symptom(i):Complaints[i]);continue;}
                        Note(ref y,p.l+"   /   "+Catalog.tools[p.tool].n+"   /   $"+Y.FixCost(c,i));
                    }
                    break;
                case 1:
                    if(c.Type.c&&!Y.heavyYard){
                        YardOffer(ref y);
                        if(c==Y.Active)Row(ref y,c.Name,"Park until the yard opens.","Return",()=>Dispatch(null,false));
                        else if(!c.Job&&!c.Incomplete)Row(ref y,c.Name,"Sell without servicing.","Sell $"+Y.Price(c),()=>Y.Sell(Data,c));
                        break;
                    }
                    if(c.uninspected){
                        Row(ref y,"Barn find   /   "+c.Name,"Mechanical condition unknown. Check the vehicle.","Inspect",()=>{c.SurveyBarn();workshop=0;});
                        break;
                    }
                    if(c.incident!=0&&c.UnsafeSalvage){
                        bool wet=c.incident==1,first=c.remediation==0;
                        int cost=first?0:wet?85:140;
                        Row(ref y,c.IncidentName+"   /   "+c.Name,first?(wet?"Remove water and isolate electrical system":"Isolate battery and remove burnt wiring"):
                            (wet?"Flush contaminated engine oil":"Replace harness and drain coolant"),
                            first?"Isolate":"Service $"+cost,()=>Y.Remediate(Data,c),Data.money>=cost);
                        Note(ref y,"After treatment, refill "+(wet?"oil":"coolant")+" in first-person service with I and C. Then repair the remaining faults.");
                        break;
                    }
                    string[] tabs={"Service","Paint","Mods","Parts","Weld","Lab","Race"};
                    for(int i=0;i<tabs.Length;i++)if(Btn(i*91,0,87,tabs[i],workshop==i)){workshop=i;scroll=0;GUIUtility.ExitGUI();}
                    y=61;
                    if(c.barnFind&&workshop==0)Note(ref y,"Barn survey   /   "+c.issues.Count+" faults found");
                    if(workshop==0&&c.incident!=0)Note(ref y,c.IncidentName+"   /   Treated. Check fluids with I and refill with C.");
                    if(workshop==0)Service(ref y,c);
                    if(workshop==1)Paint(ref y,c);
                    if(workshop==2)Mods(ref y,c);
                    if(workshop==3)Parts(ref y,c);
                    if(workshop==4)Fabricate(ref y,c);
                    if(workshop==5)WorkshopLab(ref y,c);
                    if(workshop==6)Motorsports(ref y,c);
                    break;
                case 3:
                    if(Btn(0,y,620,stockScreen?"Back to tools":"Inventory computer / "+Y.Freight.Count+" parts",true)){
                        stockScreen=!stockScreen;scroll=0;GUIUtility.ExitGUI();
                    }
                    y+=54;
                    if(stockScreen){InventoryDesk(ref y);break;}
                    for(int i=0;i<8;i++){
                        int j=i,l=Y.tools[i];var t=Catalog.tools[j];int cost=t.p*(l==0?1:l==1?4:9);
                        Row(ref y,t.n+"   /   "+(l==0?"Locked":"Level "+l),i==7?"Resale bonus 10%, 14%, 18%":"Each upgrade cuts matching costs by 10%.",l==3?"Max level":cost+" pts",()=>{Y.points-=cost;Y.tools[j]++;Y.message=t.n+" level "+Y.tools[j];},l<3&&Y.points>=cost);
                    }
                    break;
                case 4:
                    for(int i=0;i<3;i++){
                        int j=i,l=Y.crew[i];var role=Catalog.crew[i];int cost=l==5?0:role.cost[l];
                        string note=i==0?"Free repairs each morning":i==1?"Cheaper wrecks and earlier access":"Higher vehicle sale prices";
                        
                        Row(ref y,role.n+"   /   "+role.lv[l],note,l==5?"Max level":"Hire   $"+cost,()=>{if(Y.Pay(Data,cost))Y.crew[j]++;},l<5&&Data.money>=cost);
                    }
                    break;
                case 5:
                    if(Btn(0,y,622,estateMenu?"Back to Business":"Land office   /   Parcels and facilities",true)){
                        estateMenu=!estateMenu;scroll=0;GUIUtility.ExitGUI();
                    }
                    y+=55;
                    if(estateMenu){EstateDesk(ref y);break;}
                    if(Btn(0,y,622,showLedger?"Back to business":"Project ledger   /   Last 7 trading days",true)){
                        showLedger=!showLedger;showReceipts=false;scroll=0;GUIUtility.ExitGUI();
                    }
                    y+=55;
                    if(showLedger){
                        Note(ref y,"Closed projects only. Costs include purchase and work on each car. Rentals, hauling and overhead are excluded.");
                        if(Y.ledger==null||Y.ledger.Count==0)Note(ref y,"Sell a project or deliver a customer car to start the ledger.");
                        else{
                            int net=0;
                            foreach(var entry in Y.ledger){
                                net+=entry.Net;
                                Note(ref y,"Day "+entry.day+"   /   Sales "+entry.sales+"   Jobs "+entry.jobs+"   Warranty "+entry.returns+
                                    "\nRevenue $"+entry.revenue+"   Costs $"+entry.cost+"   Net $"+entry.Net);
                            }
                            Note(ref y,"Net across these days   $"+net);
                        }
                        break;
                    }
                    if(Y.receipts!=null&&Y.receipts.Count>0){
                        if(Btn(0,y,622,showReceipts?"Return to business":"Customer receipts    /    "+Y.receipts.Count+" on file",true)){
                            showReceipts=!showReceipts;receiptIndex=0;scroll=0;GUIUtility.ExitGUI();
                        }
                        y+=55;
                        if(showReceipts){
                            receiptIndex=Mathf.Clamp(receiptIndex,0,Y.receipts.Count-1);
                            var receipt=Y.receipts[receiptIndex];Note(ref y,receipt.heading);
                            if(Btn(0,y,190,"Newer",false,receiptIndex>0))receiptIndex--;
                            if(Btn(206,y,190,"Older",false,receiptIndex+1<Y.receipts.Count))receiptIndex++;
                            y+=58;
                            foreach(var line in receipt.lines)Note(ref y,line);
                            var prior=receipt.delivered;
                            if(prior!=null&&receipt.returnId==0){
                                if(Y.day>receipt.warrantyThrough)Note(ref y,"Warranty expired on day "+receipt.warrantyThrough);
                                else{
                                    Note(ref y,"One repeat repair covered through day "+receipt.warrantyThrough+". Customer pays $0.");
                                    foreach(int fault in prior.done){
                                        int id=fault;
                                        var cost=Y.FixCost(prior,id);
                                        Row(ref y,Catalog.problems[id].l,Y.RoomFor(prior)?"Shop estimate $"+cost+"    /    Due in 3 days":"Free a suitable bay first.","Book return",()=>Y.ReturnJob(receipt,id),Y.RoomFor(prior));
                                    }
                                }
                            }
                            break;
                        }
                    }
                    YardOffer(ref y);
                    if(Y.heavyYard){
                        for(int index=1;index<ProjectCar.Machines.Length;index++){
                            int kind=index;
                            Row(ref y,"Rent "+ProjectCar.Machines[kind],"Dealer collects at midnight. Modifications lost.","Rent $250",()=>{Y.OrderPlant(Data,kind,true);RefreshTown();},Y.MachineCount<2&&Data.money>=250);
                            Row(ref y,ProjectCar.Machines[kind],kind==7?"Clear west road in winter / $750":kind==5?"Beam at (-116,52) / $800":kind==6?"Pallet at (-116,36) / $500":kind==4?"Cut at (-116,74), deliver west for $650":kind==2?"1.65 m3 high capacity bucket":"Lower blade and drive forward to move earth","Buy $4500",()=>{Y.OrderPlant(Data,kind);RefreshTown();},Y.MachineCount<2&&Data.money>=4500);
                        }
                    }
                    if(Y.heavyYard){
                        for(int t=0;t<2;t++){
                            int truck=t;
                            if(Y.bedSoil==null||earthOwner!=Y)break;
                            if(Y.bedSoil[t]>.0001f){Note(ref y,TruckName(t)+" / "+YardEconomy.Mix[Y.aggregate[t]]+" "+Y.bedSoil[t].ToString("0.0")+" m3");continue;}
                            for(int m=1;m<=4;m++){
                                int mix=m,price=100+m*50;
                                Row(ref y,TruckName(t),"Deliver 3 m3 of "+YardEconomy.Mix[m],"Buy $"+price,()=>{if(Y.BuyMix(Data,truck,mix))FillBeds();},Data.money>=price&&haul!=truck);
                            }
                        }
                    }
                    if(Y.heavyYard){
                        Note(ref y,Y.roadPayDay==Y.day?"Access road complete +$1100":"West access road (-178, -18) / tip "+YardEconomy.Mix[Y.RequiredMix]+" "+Y.paving.ToString("0.0")+" / 3 m3 for $1100");
                    }
                    if(Y.heavyYard){
                        Note(ref y,Y.footingsPaid?"Foundation accepted":"Foundation north of pit / excavate 25-85 cm at all 9 stakes for $950. Backfill deep cuts.");
                    }
                    if(Y.heavyYard){
                        foreach(var unit in Y.garage){
                            if(!unit.Type.c||unit.hoseWear<=0)continue;
                            Row(ref y,unit.Name,unit.HoseFailed?"Burst hose / pressure lost":"Hydraulic hose "+Mathf.RoundToInt(unit.hoseWear*100)+"% worn","Replace $85",()=>Y.ReplaceHose(Data,unit),!driving&&Data.money>=85);
                        }
                    }
                    if(Y.heavyYard){
                        Row(ref y,"Equipment transport permit",Y.LicensedHaul?"Valid through midnight":"Required for loading and delivering heavy machinery","Permit $75",()=>Y.BuyPermit(Data),!Y.LicensedHaul&&Data.money>=75);
                    }
                    if(Y.heavyYard)Note(ref y,Y.soilPaidDay==Y.day?"County fill paid. Next contract tomorrow.":"County fill   /   Dump 3 m3 at least 50 m from the pit for $350.");
                    if(Y.heavyYard)Note(ref y,FreightOpen?"Haul to "+FreightSite+"  /  $"+FreightPay+". Load at West Works with L. M for route.":"Delivery complete. Next haul tomorrow.");
                    Row(ref y,Y.covered?Y.slots+" covered bays":"Gravel driveway","Protect vehicles from rust. Up to four bays.","Expand   $1500",()=>{if(Y.Pay(Data,1500)){Y.covered=true;Y.slots++;YardEconomy.Award(9);RefreshTown();}},Y.slots<4&&Data.money>=1500);
                    Row(ref y,Y.trailer?TrailerNames[DeckStyle]:"Equipment trailers",Towing?"Stow with J before changing trailers.":"J hitch / stow. L load or unload.",Y.trailer?"Next style":"Buy   $800",()=>{
                        if(Y.trailer){if(!Towing)Y.trailerStyle=(DeckStyle+1)%TrailerNames.Length;}
                        else if(Y.Pay(Data,800))Y.trailer=true;
                    },!Towing&&(Y.trailer||Data.money>=800));
                    if(Y.trailer&&DeckStyle>=3){
                        var deck=ReadTow(DeckStyle-3);
                        Row(ref y,"Body  /  "+TowColors[Finish(false)],"Adapted from "+deck.author+"  /  CC BY 4.0","Next paint",()=>Refinish(false),!Towing);
                        Row(ref y,"Wheels  /  "+TowColors[Finish(true)],deck.kind=="cars"?"L near home to load a garage car.":"L at West Works to load "+deck.kind+".","Next wheels",()=>Refinish(true),!Towing);
                    }
                    for(int i=0;i<Y.levels.Length;i++){
                        int j=i,l=Y.levels[i];var track=Catalog.buildings[i].items;bool max=l>=track.Length;
                        var next=track[Math.Min(l,track.Length-1)];
                        Row(ref y,next.n+"   /   "+l+" of "+track.Length,Benefits[i]+(i==7?"   $"+next.inc:""),max?"Max level":"Build   $"+next.c,()=>{if(Y.Pay(Data,next.c)){Y.levels[j]++;Y.message=next.n+" built.";RefreshTown();}},!max&&Data.money>=next.c);
                    }
                    break;
                case 6:
                    Note(ref y,"Frame builds unlock with lifetime points.");
                    foreach(var b in Catalog.frames){
                        Row(ref y,b.n,b.need+" lifetime points   /   Base value $"+b.v,"Build   $"+b.cost,()=>{
                            Y.Build(Data,b);Page(1);selection=Y.garage.Count-1;workshop=3;
                        },Y.earned>=b.need&&Y.RoadCount<Y.slots&&Data.money>=b.cost);
                    }
                    if(Y.levels[9]==0)Note(ref y,"Build a Custom shop in Business to start a new project.");
                    foreach(var b in Catalog.custom){
                        Row(ref y,b.n,b.issues.Length+" repairs   /   Base value $"+b.v,"Build   $"+b.cost,()=>{
                            Y.Build(Data,b);Page(1);selection=Y.garage.Count-1;workshop=3;
                        },Y.levels[9]>0&&Y.RoadCount<Y.slots&&Data.money>=b.cost);
                    }
                    break;
                case 7:
                    if(Btn(0,y,620,lifeScreen?"Back to Town":"Personal life / Home and career",true)){
                        lifeScreen=!lifeScreen;scroll=0;GUIUtility.ExitGUI();
                    }
                    y+=55;
                    if(lifeScreen){LifeDesk(ref y);break;}
                    Row(ref y,Y.SeasonName+"   /   "+Mathf.RoundToInt(Y.snow*30)+" cm snow","Seasons rotate every seven business days.","Next season",()=>Y.seasonShift=(Y.seasonShift+1)%4);
                    Row(ref y,"Weather",(Y.Snowing?"Snow":Y.rain?"Rain":"Clear")+" / soil "+Mathf.RoundToInt(100*Y.groundWet)+"% wet",Y.rain?"Clear skies":Y.Season==3?"Make it snow":"Make it rain",()=>{Y.rain=!Y.rain;});
                    Row(ref y,"Visibility   /   "+(Y.fogLevel==2?"Dense fog":Y.fogLevel==1?"Mist":"Normal"),
                        "Independent of rainfall. Watch your stopping distance.","Cycle fog",()=>{Y.fogLevel=(Y.fogLevel+1)%3;Y.ApplyVisibility();});
                    Row(ref y,"Town lights","Clock "+Data.hour.ToString("0.0"),Data.hour>=18?"Morning":"Make it night",()=>{Data.hour=Data.hour>=18?8:20;Sky.Apply(Data.hour);});
                    for(int i=0;i<Catalog.decor.Length;i++){
                        int bit=1<<i;var item=Catalog.decor[i];bool owned=(Y.decor&bit)!=0;
                        Row(ref y,item.n,item.d,owned?"Installed":"Add   $"+item.cost,()=>{if(Y.Pay(Data,item.cost)){Y.decor|=bit;RefreshTown();}},!owned&&Data.money>=item.cost);
                    }
                    if(Y.levels[10]>0){
                        Row(ref y,"Home style",Catalog.styles[Y.houseStyle].n,"Change",()=>Y.houseStyle=(Y.houseStyle+1)%3);
                        Row(ref y,"Wall color",Catalog.wallColors[Y.wall].n,"Change",()=>Y.wall=(Y.wall+1)%Catalog.wallColors.Length);
                        Row(ref y,"Roof color",Catalog.roofColors[Y.roof].n,"Change",()=>Y.roof=(Y.roof+1)%Catalog.roofColors.Length);
                        for(int i=0;i<3;i++){int bit=1<<i;Row(ref y,new[]{"Porch","Garage","Pool"}[i],"Custom house",(Y.extras&bit)!=0?"Remove":"Add",()=>Y.extras^=bit);}
                    }else Note(ref y,"Build the custom house to unlock home design.");
                    break;
                case 8:
                    Note(ref y,Enumerable.Range(0,Catalog.awards.Length).Count(YardEconomy.Has)+" / "+Catalog.awards.Length+" unlocked across games");
                    for(int i=0;i<Catalog.awards.Length;i++){
                        var a=Catalog.awards[i];TextAt(0,y,630,(YardEconomy.Has(i)?"DONE    ":"    —      ")+a.n+"    /    "+a.d,16,YardEconomy.Has(i)?Sea:Fog,55);y+=56;
                    }
                    break;
                case 9:
                    if(Btn(0,y,610,"Keyboard controls",true)){OpenKeys();GUIUtility.ExitGUI();}
                    y+=54;
                    Row(ref y,DisplayName,GameKeys.Hint("F11 cycles all three display modes",KeyContext),"Change mode",ToggleDisplay);
                    for(int channel=0;channel<Mix.Length;channel++){
                        TextAt(0,y,266,MixNames[channel]+"   "+Mathf.RoundToInt(Mix[channel]*100)+"%",18);
                        float volume=GUI.HorizontalSlider(new Rect(270,y+14,340,24),Mix[channel],0,1);
                        if(volume!=Mix[channel])AdjustMix(channel,volume);
                        y+=46;
                    }
                    Row(ref y,"Camera sensitivity",PlayerPrefs.GetFloat("JG.look",1).ToString("0.0")+"x","Cycle",()=>{var v=PlayerPrefs.GetFloat("JG.look",1);PlayerPrefs.SetFloat("JG.look",v>=2?.5f:v+.25f);});
                    Row(ref y,"Share results","Copies your stats to the clipboard.","Copy",()=>{GUIUtility.systemCopyBuffer="Junkyard Garage | "+Catalog.stages[Y.rank].n+" | Day "+Y.day+" | $"+Data.money+" | "+Y.sold+" sold, "+Y.contracts+" jobs";Y.message="Results copied.";});
                    Row(ref y,"Save game","F5 also saves in town.","Save",()=>Y.message="Saving your workshop.");
                    break;
            }
        }
        string Wish(ProjectCar c)=>"Bonus $"+c.bonus+"   /   "+(c.wishEngine>0?Catalog.engines[c.wishEngine].n:"Paint #"+c.wishPaint.ToString("X6"))+(c.Wish?"   /   Met":"");
        void Note(ref float y,string s){TextAt(0,y,632,s,17,Fog,54);y+=55;}
        void Accept(ProjectCar c,bool friendly){Y.Acquire(Data,c,friendly);Page(1);selection=Y.garage.Count-1;workshop=0;}
        static readonly string[] Complaints={
            "There is a puddle where I park.","It takes longer to stop.","The wheels shake at speed.",
            "The lights dim at idle.","It shakes and has no power.","The bodywork is creased.",
            "The finish is peeling.","It pulls to one side.","The boom sinks under load.",
            "The tracks keep slipping.","It bounces after bumps.","It rattles under load.",
            "The temperature keeps climbing.","The revs rise without picking up speed."
        };
        static readonly string[] Observations={
            "Low reservoir level","Uneven pad wear","Uneven tread depth","Low charging voltage",
            "Uneven cylinder pressure","Dented sheet metal","Clear coat lifting","Chassis out of square",
            "Cylinder pressure drops","Excess track slack","Damper rebound failed","Leaking exhaust joint",
            "Cooling system loses pressure","Clutch slips under load"
        };
        string Symptom(int i)=>i==3?"Battery light flickers with accessories on.":"Temperature rises only after warming up.";
        string TestStep(ProjectCar c,int i){
            string test=i==3?"F7 Charging":"F7 Cooling";
            if(c.done.Contains(i))return (c.verified&(1<<i))!=0?test+" retest passed":test+" / Retest before delivery";
            if(!c.NeedsDiagnosis(i))return test+" / Fault confirmed. Repair and retest.";
            return test+((c.baseline&(1<<i))==0?" / Run baseline":" / Repeat under stress");
        }
        bool KnownFault(ProjectCar c,int i)=>!c.Job||c.done.Contains(i)||(c.diagnosed&(1<<i))!=0;
        void Diagnose(ProjectCar c,int i){
            if(!Y.garage.Contains(c)||!c.issues.Contains(i)||c.done.Contains(i))return;
            c.diagnosed|=1<<i;c.inspections|=1<<i;
            Y.message=Catalog.problems[i].l+"   /   "+Observations[i];
        }
        ProjectCar crusherCar;
        int pressStroke;
        void Crusher(ref float y,ProjectCar c){
            if(crusherCar!=c||!Y.CanCrush(c))return;
            int weight=Y.ScrapWeight(c);
            Note(ref y,"SALVAGE PRESS   /   "+c.Name+"   /   "+weight+" kg");
            Note(ref y,"Permanent removal after confirmation. Scrap pays $"+weight/5+(c.Off(17)?".":" plus one rebuildable engine core."));
            Block(0,y,630,14,Slate);Block(0,y,210*pressStroke,14,Orange);y+=36;
            if(Btn(0,y,260,"Cancel")){ClearPreview();GUIUtility.ExitGUI();}
            if(pressStroke<3){
                if(Btn(275,y,355,"Lower press   "+(pressStroke+1)+" / 3",true)){
                    pressStroke++;PlayShopSound();GUIUtility.ExitGUI();
                }
            }else if(Btn(275,y,355,"Confirm permanent scrap",true)){
                if(Y.Crush(Data,c)){selection=0;scroll=0;Changed();}
                GUIUtility.ExitGUI();
            }
            y+=65;
        }
        void Service(ref float y,ProjectCar c){
            if(crusherCar==c&&Y.CanCrush(c)){Crusher(ref y,c);return;}
            bool active=c.uid==Y.active;
            if(!active){
                string status=c.Type.c?"Heavy shop   /   Service":"Bay "+(Y.garage.IndexOf(c)+1).ToString("00")+"   /   First-person service";
                string action="Work on vehicle";
                if(c.coatStep>0){
                    status=c.coatStep>=48?"F6   /   Clear coat curing":"F6   /   Paint pass "+c.coatStep+" of 48";
                    action="Resume painting";
                }else if(c.panelStep>16){
                    status=c.panelStep==PreparedPanel?"F6   /   Ready for primer":"B   /   Panel repair in progress";
                    action="Resume bodywork";
                }else if(c.fluidDeficit!=0){
                    status="I   /   Refill missing fluids";
                    action="Resume service";
                }else if(c.Incomplete){
                    status="Parts off   /   Reassemble before use";
                    action="Resume assembly";
                }
                TextAt(0,y,363,status,17,Sea);
                if(Btn(372,y,261,action,true)){
                    EnterShop(c);GUIUtility.ExitGUI();
                }
                y+=56;
            }
            if(c.Salvage){
                string fault=c.InspectionFault();
                Row(ref y,c.RoadLegal?"Rebuilt title   /   Day "+c.inspectedDay:"Salvage title   /   Road use locked",
                    fault??(c.RoadLegal?"Cleared for road use":"Ready for roadworthiness inspection"),
                    c.RoadLegal?"Passed":"Inspect",()=>Y.InspectTitle(c),!active&&!c.RoadLegal);
                if(!c.RoadLegal)Note(ref y,"Uncertified sale pays 60%. Repair, pass F7 and F8, then inspect. Cosmetic paint faults are exempt.");
            }
            if(!c.Type.c&&!c.Type.m&&!c.rented){
                Note(ref y,"Engine   /   "+c.Build.Status+"   /   "+Mathf.RoundToInt(c.Build.Output(5500)*100)+"% at 5500 rpm");
                if(c.EngineDead)Note(ref y,"Remove the hood, pull the engine and lower it onto the stand. T opens the stand. B opens engine builds.");
            }
            Row(ref y,c.Name,active?"Return it to the bay before selling.":"F to exit, B to manage your garage.",active?"Return to bay":"Drive",()=>{Dispatch(active?null:c,!active);GUIUtility.ExitGUI();},active||!c.EngineDead&&!c.Incomplete&&c.RoadLegal);
            if(c.rented){
                Row(ref y,"Rental until midnight","Park before returning. No resale or refund.","Return rental",()=>{Y.garage.Remove(c);RefreshTown();GUIUtility.ExitGUI();},!active&&payload!=c);
                return;
            }
            if(c.bonus>0)Note(ref y,Wish(c));
            Row(ref y,c.personal?"Sell personal vehicle":c.Job?"Customer handover":"Sell vehicle",Y.HasOrders(c)?"Fit parts or return them at the Parts Dock first.":c.Job?(c.Full&&c.NeedsRetest?"F7 retest required. Due day ":"Finish all repairs. Due day ")+c.due:"Net $"+(Y.Price(c)-c.buy-c.spent),
                (c.Job?"Deliver":"Sell")+"   $"+Y.Price(c),()=>{Y.Sell(Data,c);scroll=0;},!Y.HasOrders(c)&&!active&&!c.Incomplete&&!c.NeedsRetest&&(!c.Job||c.Full));
            if(Y.CanCrush(c))Row(ref y,"Crusher    /    $"+Y.ScrapWeight(c)/5,"Recycled so far   "+Y.scrapKg+" kg","Inspect scrap",()=>{
                crusherCar=c;pressStroke=0;scroll=0;GUIUtility.ExitGUI();
            });
            if(c.runInStage!=0)Note(ref y,c.RunInHint);
            if(c.Job&&c.Full)Note(ref y,c.roadVerified?"ROAD TEST    /    Passed":"Optional road test    /    Drive 100 m, reach 30 km/h and stop.");
            if(c.Job)Note(ref y,"WORK ORDER    /    "+c.issues.Count(i=>KnownFault(c,i))+" of "+c.issues.Count+" identified    /    "+c.done.Count+" fixed");
            if(c.warrantyOf>0)Note(ref y,"Warranty for #"+c.warrantyOf+"    /    Shop spent $"+c.spent+"    /    Customer $0");
            if(c.Job&&c.warrantyOf==0){
                bool identified=c.issues.All(i=>KnownFault(c,i));
                int projected=Y.JobEstimate(c);
                Row(ref y,c.quoted?"Saved estimate    /    $"+c.estimate:"Shop cost estimate",
                    identified?"Projected $"+projected+"    /    Expected net $"+(Y.Price(c)-projected):"Identify all symptoms to estimate costs.",
                    c.quoted?"Refresh costs":"Save estimate",()=>Y.QuoteJob(c),identified&&!c.Full);
                if(c.quoted&&!c.Full){
                    if(identified){
                        int step=c.BreakEvenStep(projected);
                        Row(ref y,"Break-even fee   /   $"+projected,
                            step>4?"No allowed fee covers costs without extras.":"Excludes optional tips and bonuses. Review before sending.",
                            step>4?"Above limit":"Set minimum",()=>c.quoteStep=step,step<=4);
                    }
                    Note(ref y,"CUSTOMER QUOTE    /    Original $"+c.fee+"    /    Agreed $"+c.AgreedFee);
                    if(Btn(0,y,105,"- 5%",false,c.quoteStep>-2)){c.quoteStep--;Changed();GUIUtility.ExitGUI();}
                    TextAt(134,y,333,"Proposed fee   $"+c.ProposedFee,19,Sea,42);
                    if(Btn(525,y,105,"+ 5%",false,c.quoteStep<4)){c.quoteStep++;Changed();GUIUtility.ExitGUI();}
                    y+=52;
                    Row(ref y,"Request customer approval","Projected net $"+(Y.Price(c)-c.AgreedFee+c.ProposedFee-projected)+" including tip and earned bonus.","Send quote",()=>Y.SubmitRevision(c),identified&&c.ProposedFee!=c.AgreedFee);
                    if(c.counterFee>0)Row(ref y,c.owner+" declined $"+c.lastOffer,"Counteroffer $"+c.counterFee+" or keep the current fee.","Accept $"+c.counterFee,()=>Y.SubmitRevision(c,true));
                }
                if(c.quoteAttempts>0&&c.counterFee==0)Note(ref y,c.lastOffer>c.CustomerLimit?"Declined $"+c.lastOffer+"    /    Previous fee retained":"Customer approved $"+c.AgreedFee);
                Note(ref y,"Contract $"+c.AgreedFee+"    /    Tip $"+c.tip+"    /    Bonus $"+(c.Wish?c.bonus:0)+"    /    Spent $"+(c.spent+c.buy));
            }
            if(c.Job&&!c.materials&&!c.Full){
                int cost=Mathf.RoundToInt(.7f*c.issues.Except(c.done).Sum(i=>Y.FixCost(c,i)));
                bool prepaid=Y.Freight.Exists(box=>box.owner==c.uid&&box.upgrade==0);
                Row(ref y,"Buy materials",prepaid?"Fit or return prepaid parts first.":"30% off all remaining repairs.","Buy   $"+cost,()=>{if(Y.Pay(Data,cost,c)){c.materials=true;YardEconomy.Award(42);}},!prepaid&&Data.money>=cost);
            }
            foreach(int i in c.issues){
                var p=Catalog.problems[i];bool fixedPart=c.done.Contains(i);int cost=Y.FixCost(c,i);
                if(c.Intermittent(i)){
                    Note(ref y,TestStep(c,i));
                    if(c.NeedsDiagnosis(i)){
                        Row(ref y,Symptom(i),"Release Space between tests.","Open workshop",()=>{EnterShop(c);GUIUtility.ExitGUI();},!active);
                        continue;
                    }
                }
                if(!KnownFault(c,i)){
                    Row(ref y,Complaints[i],"Check the reported symptom before ordering parts.","Diagnose",()=>Diagnose(c,i));continue;
                }
                if(!fixedPart&&!c.materials&&Reusable(i)){
                    var order=Y.Pending(c,i);
                    if(order==null){
                        if(selectedBuyer!=c){selectedBuyer=c;catalogFit=c.model;}
                        int fit=catalogFit;
                        Row(ref y,"Fitment / "+Catalog.cars[fit].n,fit==c.model?"Matches project":"Different model / will not fit","Next model",()=>catalogFit=(fit+1)%Catalog.cars.Length);
                        if(fit!=c.model)Row(ref y,"Recommended",c.Name,"Reset fit",()=>catalogFit=c.model);
                        Row(ref y,p.l+" / physical part","Collect from Parts Dock (-47, -13)","Order $"+Mathf.Max(1,cost),()=>{Y.OrderPart(Data,c,i,fit);RefreshTown();},Data.money>=Mathf.Max(1,cost)&&Y.Freight.Count<16);
                    }
                    else if(order.model!=c.model){
                        Row(ref y,"Wrong fit / "+Catalog.cars[order.model].n,"At dock press Shift + E on parcel to return","Mismatch",()=>{},false);
                        continue;
                    }else{
                        Row(ref y,order.Label,"Paid $"+order.price+" / "+(order.Ready?"Ready":"Deliver to bench"),order.Ready?"Fit order":order.unpacked?"Transport":"E to unpack",()=>{Y.InstallOrder(Data,c,order);RefreshTown();},order.Ready&&Y.tools[p.tool]>0);
                        continue;
                    }
                }
                Row(ref y,p.l,c.Job?Observations[i]+"   /   "+Catalog.tools[p.tool].n:Catalog.tools[p.tool].n,fixedPart?(c.Job?"Done   $"+Y.RepairSpend(c,i):"Repaired"):Y.tools[p.tool]==0?"Tool locked":"Repair   $"+cost,()=>Y.Fix(Data,c,i),!fixedPart&&Y.tools[p.tool]>0&&Data.money>=cost);
            }
            if(c.dents!=null&&c.dents.Count>0){
                int straightening=45*c.dents.Count;
                Row(ref y,"Body deformation / "+c.dents.Count+" impact zones","Park to restore the original body shape.","Straighten $"+straightening,()=>{
                    if(Y.Pay(Data,straightening,c)){c.dents.Clear();RefreshTown();}
                },c!=Y.Active&&Data.money>=straightening);
            }
            if(c.ImpactBill>0)Row(ref y,"Crash damage / mechanical","Front "+Mathf.RoundToInt(c.crushFront*100)+"%  Rear "+Mathf.RoundToInt(c.crushRear*100)+"%  Side "+Mathf.RoundToInt(Mathf.Abs(c.crushSide)*100)+"%","Repair $"+c.ImpactBill,()=>{
                if(Y.Pay(Data,c.ImpactBill,c))c.crushFront=c.crushRear=c.crushSide=0;
            },c!=Y.Active&&Data.money>=c.ImpactBill);
            for(int m=0;m<3;m++){
                int mount=m;
                float damage=m==0?c.leftMount:m==1?c.rightMount:c.boxMount;
                Row(ref y,new[]{"Left engine mount","Right engine mount","Transmission mount"}[m],Mathf.RoundToInt(damage*100)+"% damaged",
                    damage>0?"Replace $65":"Secure",()=>{
                        if(Y.Pay(Data,65,c)){if(mount==0)c.leftMount=0;else if(mount==1)c.rightMount=0;else c.boxMount=0;}
                    },damage>0&&c!=Y.Active&&Data.money>=65);
            }
            Note(ref y,"Connections / park before disconnecting or reconnecting");
            for(int lead=0;lead<(c.Type.c?7:5);lead++){
                int line=lead;
                Row(ref y,ProjectCar.Leads[line],c.Connected(line)?"Connected":"Open circuit / disconnected",c.Connected(line)?"Disconnect":"Reconnect",()=>c.ToggleLine(line),!active);
            }
            Note(ref y,"Mechanical wear / "+c.odometerKm.ToString("F2")+" km");
            for(int n=0;n<4;n++){
                int component=n,fee=new[]{160,65,120,180}[n];
                Row(ref y,new[]{"Engine bearings","Brake pads","Clutch disc","Tire set"}[n],(100*c.WearLevel(n)).ToString("F1")+"% worn",
                    "Renew $"+fee,()=>{if(c.Renew(component)){Y.Pay(Data,fee,c);}},!active&&Data.money>=fee&&c.WearLevel(n)>0);
            }
            Row(ref y,"Frame fatigue "+Mathf.RoundToInt(c.metalStress*100)+"% / welds "+Mathf.RoundToInt(c.jointStress*100)+"%",
                "Failures "+c.brokenJoints+" / re-weld lost sections in Fabrication","Reinforce $145",()=>{
                    if(Y.Pay(Data,145,c)){c.metalStress=0;c.jointStress=0;}
                },!active&&(c.metalStress>0||c.jointStress>0)&&Data.money>=145);
            if(active&&Car&&Car.Body&&!c.Type.m)Note(ref y,"Running weight "+Mathf.RoundToInt(Car.Body.mass)+" kg / Front "+Mathf.RoundToInt(Car.FrontFraction*100)+"% / Rear "+Mathf.RoundToInt(100-Car.FrontFraction*100)+"%");
            for(int k=0;k<4;k++){
                int corner=k,bill=c.CornerBill(k);
                if(bill==0)continue;
                string faults=(c.CornerSpring(k)<1?"Spring ":"")+(c.CornerDamping(k)<1?"Damper ":"")+(c.ArmBias(k)!=0?"Control arm":"");
                Row(ref y,new[]{"Front left","Front right","Rear left","Rear right"}[k]+" suspension",faults,"Restore $"+bill,()=>{
                    if(Y.Pay(Data,bill,c))c.RestoreCorner(corner);
                },!active&&Data.money>=bill);
            }
            Note(ref y,"Fuel rail "+c.railBar.ToString("F1")+" bar / pump "+Mathf.RoundToInt(c.feedRate*1000)+" ml/s / return "+Mathf.RoundToInt(c.returnRate*1000)+" ml/s");
            for(int j=0;j<4;j++){
                int partId=j,price10=new[]{115,35,150,60}[j];
                Row(ref y,new[]{"Fuel pump","Filter","Injectors","Fuel line"}[j],(100*c.FuelFault(j)).ToString("F1")+(j==1?"% blocked":j==3?"% leak":"% wear"),"Replace $"+price10,()=>{
                    if(Y.Pay(Data,price10,c))c.FuelRepair(partId);
                },!active&&c.FuelFault(j)>0&&Data.money>=price10);
            }
            TransmissionShop(ref y,c);
            foreach(int issue in c.towIssues){
                var p=Catalog.problems[issue];bool done=c.towDone.Contains(issue);
                int cost=Mathf.RoundToInt(.4f*Y.FixCost(c,issue));
                Row(ref y,"Trailer   /   "+p.l,Catalog.tools[p.tool].n,done?"Repaired":"Repair   $"+cost,()=>{
                    if(Y.Pay(Data,cost,c)){c.towDone.Add(issue);Y.repairs++;for(int j=0;j<3;j++)Y.today[j]++;}
                },!done&&Y.tools[p.tool]>0&&Data.money>=cost);
            }
            for(int i=1;i<Catalog.engines.Length;i++){
                int j=i;var e=Catalog.engines[i];
                var engineOrder=Y.Accessory(c,1,0);
                Row(ref y,e.n,"Hoist"+(i>=3?" + dyno":"")+"   /   +"+Mathf.RoundToInt(e.bonus*100)+"% resale",
                    c.engine==i?"Installed":engineOrder==null?"Order $"+e.cost:engineOrder.choice!=i?"Order pending":engineOrder.Ready?"Install":engineOrder.Location,
                    ()=>{Y.UpgradeOrder(Data,c,1,0,j);RefreshTown();},
                    !c.rented&&!c.Incomplete&&c.engine<i&&(engineOrder==null?Data.money>=e.cost&&Y.Freight.Count<16:engineOrder.choice==i&&engineOrder.Ready)&&Y.tools[4]>0&&(i<3||Y.tools[7]>0)&&(!c.issues.Contains(4)||c.done.Contains(4)));
            }
        }
        int sampleSlot;
        public static bool TryPaintHex(string hex,out int rgb){
            rgb=0;
            return hex!=null && hex.Length==6 && hex.IndexOf('\0')<0 &&
                int.TryParse(hex,System.Globalization.NumberStyles.AllowHexSpecifier,System.Globalization.CultureInfo.InvariantCulture,out rgb);
        }
        void Paint(ref float y,ProjectCar c){
            int wash=Mathf.RoundToInt((60+c.Value*.004f)*Y.Growth);
            if(!c.Type.m&&!c.Job){
                TextAt(0,y,135,"Glass tint");
                for(int film=0;film<4;film++){
                    if(Btn(134+film*124,y,119,new[]{"Stock","Smoke","Carbon","Limo"}[film],c.windowFilm==film)){
                        c.windowFilm=film;Changed();GUIUtility.ExitGUI();
                    }
                }
                y+=56;
            }
            Row(ref y,"Car wash",c.mud>0?"Mud coverage "+Mathf.CeilToInt(c.mud*100)+"%":"Clean vehicles sell for 5% more.",c.clean?"Washed":"Wash   $"+wash,()=>{if(Y.Pay(Data,wash,c))c.WashBody();},!c.clean&&Data.money>=wash);
            for(int i=0;i<4;i++)if(Btn(158*i,y,151,new[]{"Base","Roof","Graphics","Rims"}[i],paintTarget==i))paintTarget=i;
            y+=62;
            for(int i=0;i<Catalog.paints.Length;i++){
                var p=Catalog.paints[i];float x=i%5*125;
                Block(x,y,116,32,YardFleet.Tint(p.c));
                bool swatch=GUI.Button(new Rect(x,y,116,32),GUIContent.none,GUIStyle.none);
                if(Btn(x,y+32,116,p.n)||swatch){
                    customHex=p.c.ToString("X6");
                    SetColor(c,p.c);
                }
                if(i%5==4)y+=85;
            }
            if(Catalog.paints.Length%5!=0)y+=85;
            TextAt(0,y,90,"HEX #");customHex=GUI.TextField(new Rect(90,y,108,37),customHex,6);
            bool ok=TryPaintHex(customHex,out int rgb);
            if(ok){
                Block(207,y,68,37,Color.gray);
                Block(209,y+2,64,33,YardFleet.Tint(rgb));
            }else TextAt(207,y,78,"0–9 A–F");
            if(Btn(290,y,150,"Apply",false,ok))SetColor(c,rgb);
            if(Btn(450,y,175,"Reset"))SetColor(c,-1);
            y+=60;
            for(int i=0;i<3;i++){
                int sample=Y.StoredSample(i);
                float x=i*212;
                if(sample>0)Block(x,y,202,18,YardFleet.Tint(sample-1));
                if(Btn(x,y+20,202,"Slot "+(i+1)+(sample==0?"  Empty":"  #"+(sample-1).ToString("X6")),sampleSlot==i))sampleSlot=i;
            }
            y+=78;
            int stored=Y.StoredSample(sampleSlot);
            Row(ref y,"Paint match",stored==0?"Select a painted finish above.":"Replace slot "+(sampleSlot+1)+" with selected finish",stored==0?"Sample":"Replace",()=>{
                Y.message=Y.SampleFinish(c,paintTarget,sampleSlot)?"Paint sample saved":"Choose a painted finish first.";
            });
            if(stored>0){
                Block(0,y,405,36,YardFleet.Tint(stored-1));
                if(Btn(444,y,190,"Apply sample"))SetColor(c,stored-1);
                y+=50;
            }
            if(c.wishPaint>=0)Row(ref y,"Customer paint",Wish(c),"Match",()=>c.paint=c.wishPaint);
        }
        void SetColor(ProjectCar c,int rgb){
            if(paintTarget==0)c.paint=rgb;else if(paintTarget==1)c.roof=rgb;else if(paintTarget==2)c.graphicColor=rgb<0?0xffffff:rgb;else c.rims=rgb;
            Changed();GUIUtility.ExitGUI();
        }
        void Mods(ref float y,ProjectCar c){
            if(c.Job){Note(ref y,"Customer vehicles cannot receive permanent mods.");return;}
            if(c.Type.m)for(int i=0;i<3;i++){
                int j=i,l=c.bike[i];var b=Catalog.bikes[i];int cost=Mathf.RoundToInt(c.Value*b.cost[Math.Min(2,l+1)]*Y.Growth);
                ModOrder(ref y,c,10+j,l,cost,b.n,b.lv[l],l<2,()=>c.bike[j]++);
            }
            for(int i=0;i<Catalog.graphics.Length;i++){
                var item=Catalog.graphics[i];int bit=1<<i,cost=Mathf.RoundToInt(item.rate*c.Value*Y.Growth);bool owned=(c.graphics&bit)!=0;
                ModOrder(ref y,c,20+i,bit,cost,item.n,item.d,!owned,()=>c.graphics|=bit);
            }
            for(int i=0;i<Catalog.glows.Length;i++){
                int j=i,cost=c.glow<0?Mathf.RoundToInt(.07f*c.Value*Y.Growth):0;
                ModOrder(ref y,c,9,j,cost,Catalog.glows[i].n+" underglow","Free color changes after installation",i!=c.glow,()=>c.glow=j);
            }
        }
        void Parts(ref float y,ProjectCar c){
            if(c.Job||c.Type.m){Note(ref y,"Body kits require a privately owned car.");return;}
            if(YardFleet.Class(c)==0){
                Row(ref y,"Rim diameter",new[]{"Factory","Touring / tall sidewall","Sport / low profile"}[c.rimProfile],"Cycle",()=>c.rimProfile=(c.rimProfile+1)%3);
                Row(ref y,"Tread pattern",(c.model==34?new[]{"Trail","Track slick","All terrain","Street"}:new[]{"Street","Track slick","All terrain"})[c.treadStyle],"Cycle",()=>c.treadStyle=(c.treadStyle+1)%(c.model==34?4:3));
            }
            if(c.kit[0]>0||c.kit[12]>0)
                Row(ref y,"Wing mounts",new[]{"Standard","Low","Raised"}[c.wingHeight],"Cycle",()=>c.wingHeight=(c.wingHeight+1)%3);
            if(c.kit[0]>0||c.kit[12]>0||c.kit[3]>0||c.kit[6]>0)
                Row(ref y,"Aero finish",new[]{"Graphite","Body match","Rim match"}[c.aeroFinish],"Cycle",()=>c.aeroFinish=(c.aeroFinish+1)%3);
            if(!c.custom)Note(ref y,"Build in the Custom shop for additional body and interior options.");
            if(c.custom&&c.kit[13]>0){
                TextAt(0,y,212,"Roof sign text");
                c.sign=GUI.TextField(new Rect(213,y,250,38),c.sign??"",14);
                if(Btn(472,y,150,"Apply")){Changed();GUIUtility.ExitGUI();}
                y+=58;
            }
            for(int i=0;i<c.kit.Length;i++){
                if(!c.custom&&i!=2)continue;
                for(int k=0;k<Catalog.kits[i].items.Length;k++){
                    int j=i,l=k;var item=Catalog.kits[i].items[k];
                    if(!YardFleet.Supports(c,i,k)||k==c.kit[i])continue;
                    var kitOrder=Y.Accessory(c,2,j);
                    Row(ref y,item.n,KitNames[i]+"   /   +"+(100*item.bonus).ToString("0.#")+"%",
                        kitOrder==null?"Order $"+item.cost:kitOrder.choice!=l?"Order pending":kitOrder.Ready?"Install":kitOrder.Location,
                        ()=>{Y.UpgradeOrder(Data,c,2,j,l);RefreshTown();},
                        !c.rented&&!c.Incomplete&&(kitOrder==null?Data.money>=item.cost&&Y.Freight.Count<16:kitOrder.choice==l&&kitOrder.Ready));
                }
            }
        }
    }
}







