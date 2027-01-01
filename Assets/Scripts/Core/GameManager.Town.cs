using UnityEngine;
using System.Collections.Generic;
namespace JunkyardGarage
{
    public sealed partial class GameManager
    {
        GameObject yardObjects;
        readonly List<Transform> traffic=new List<Transform>(),people=new List<Transform>();
        Vector3 Stall(int i)=>Y.garage[i].Type.c?MachineStall(Y.garage.GetRange(0,i).FindAll(c=>c.Type.c).Count):RoadStall(Y.garage.GetRange(0,i).FindAll(c=>!c.Type.c).Count);
        static Vector3 RoadStall(int i)=>new Vector3(i%2==0?-4f:-17f,.04f,i<2?-4.7f:-16.5f);
        static Vector3 Hydrant=>new Vector3(8,0,35);
        static readonly Vector3[] Stops={new Vector3(-3,0,-11),new Vector3(-19,0,-20),new Vector3(-10,0,35),new Vector3(35,0,9),new Vector3(35,0,-9),new Vector3(10,0,-35)};
        static readonly string[] StopNames={"PAINT BOOTH","CAR WASH","PARTS","CUSTOM SHOP","CREW","JUNKYARD"};
        static readonly int[] StopPages={1,1,3,6,4,0};
        Transform shower;
        AudioSource engineAudio,shopAudio;
        AudioClip tone,truckIdle,gearTick,hydraulic,hitchSnap; AudioSource compressor;
        int builtDay=-1;
        GameObject Piece(Transform root,Vector3 p,Vector3 scale,int color,bool bright=false){
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col=o.GetComponent<Collider>();col.enabled=false;Destroy(col);
            o.transform.SetParent(root,false);o.transform.localPosition=p;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=bright?Mat.Unlit(YardFleet.Tint(color)):Mat.Lit(YardFleet.Tint(color));
            return o;
        }
        void Plaque(Transform parent,Vector3 center,float yaw,float width,float height,string title){
            var mount=new GameObject(title+" plate").transform;
            mount.SetParent(parent,false);
            mount.localPosition=center;
            mount.localRotation=Quaternion.Euler(0,yaw,0);
            Piece(mount,Vector3.zero,new Vector3(width,height,.1f),0x17222b);
            Piece(mount,new Vector3(0,-height*.44f,-.054f),new Vector3(width,.045f,.012f),0xf39c35,true);
            var label=new GameObject("Lettering").AddComponent<TextMesh>();
            label.transform.SetParent(mount,false);
            label.transform.localPosition=new Vector3(0,height*.03f,-.058f);
            label.anchor=TextAnchor.MiddleCenter;
            label.fontSize=72;label.text=title;label.color=Orange;
            WallText.Fit(label,width*.91f,height*.72f);
        }
        // A service point without a building gets a fixed, two-sided street sign.
        void Sign(Vector3 p,string text){
            var parent=yardObjects.transform;
            float width=Mathf.Clamp(text.Length*.19f,1.45f,5.8f);
            float yaw=Mathf.Abs(p.x)>Mathf.Abs(p.z)?90:0;
            Piece(parent,p+Vector3.up*.94f,new Vector3(.11f,1.88f,.11f),0x47515b);
            foreach(int side in new[]{0,180}){
                var offset=Quaternion.Euler(0,yaw+side,0)*Vector3.back*.05f;
                Plaque(parent,p+Vector3.up*2.1f+offset,yaw+side,width,.5f,text);
            }
        }
        bool estateMenu;
        int parcelId;
        void EstateDesk(ref float y){
            for(int i=0;i<3;i++){
                int id=i;
                bool owned=Y.Lots[i].owned;
                Row(ref y,YardEconomy.Zones[i], "North road / "+YardEconomy.Sites[i].x+", 158",owned?"Manage":"Buy $"+YardEconomy.LandPrice(i),()=>{
                    if(owned||Y.BuyLand(Data,id)){
                        parcelId=id;RefreshTown();SaveProgress(false);
                    }
                },owned||Data.money>=YardEconomy.LandPrice(i));
            }
            if(Y.principalDue==0){
                Row(ref y,"Small business loan","10 payments of $220 daily / total $2,200","Borrow $2000",()=>Y.Finance(Data,2000));
                Row(ref y,"Building finance","10 payments of $550 daily / total $5,500","Borrow $5000",()=>Y.Finance(Data,5000));
            }else Row(ref y,"Balance $"+Y.principalDue+" / overdue $"+Y.missedPayment,
                "Next morning $"+Mathf.Min(Y.principalDue,Y.installment+Y.missedPayment)+" / prepay up to full balance",
                "Pay $"+Mathf.Min(Y.principalDue,Data.money),()=>Y.ServiceNote(Data,true),Data.money>0);
            int vendor=Counter();
            Note(ref y,vendor<0?"Visit Builders Supply for shells or County Hardware for lines. M for stores.":YardEconomy.Shops[vendor]+" / counter discount $15 per kit");
            var lot=Y.Lots[parcelId];
            if(!lot.owned)return;
            Note(ref y,"Managing "+YardEconomy.Zones[parcelId]+" / 24 x 24 m");
            Row(ref y,"Daily tax $"+YardEconomy.LandPrice(parcelId)/100+" / services $"+lot.Utilities,
                "Last bill $"+(lot.lastTax+lot.lastMeter)+" / unpaid $"+lot.arrears,
                "Pay $"+Mathf.Min(Data.money,lot.arrears),()=>lot.Settle(Data),lot.arrears>0&&Data.money>0);
            Note(ref y,"BLUEPRINT   /   North road above   /   "+lot.Bays+" of "+(3+parcelId*3)+" bays");
            for(int n=0;n<9;n++){
                if(Btn((n%3)*210,y+46*(n/3),203,lot.Planned(n)?"Bay "+(n+1)+"   5 x 6 m":"+ Add bay",lot.Planned(n),lot.finish==0)){
                    if(lot.ToggleBay(n,parcelId)){RefreshTown();Changed();}
                    else Y.message="Zoning limit reached. Remove a bay first.";
                    GUIUtility.ExitGUI();
                }
            }
            y+=144;
            Note(ref y,(lot.Bays*30)+" m2 / "+(lot.finish==0?"First installation locks the layout.":"Layout locked."));
            for(int j=0;j<YardEconomy.Parcel.Parts.Length;j++){
                int part=j;
                int quote=YardEconomy.KitQuote(j,vendor);
                if(quote<0)continue;
                Row(ref y,YardEconomy.Parcel.Parts[j]+" / "+lot.stock[j]+" on site","Outstanding "+Mathf.Max(0,lot.Need(j))+" / "+lot.transit[j]+" carried / "+lot.orders[j]+" due",(vendor<0?"Tomorrow $":"Pick up $")+quote,()=>Y.PurchaseKit(Data,lot,part,vendor),lot.Need(j)>0&&Data.money>=quote);
            }
            Note(ref y,"Utilities / "+lot.ReadyBays+" commissioned bays. Press E at both ends of each run.");
            Note(ref y,"Next morning "+lot.ArrivalCount+" kits / Collected "+lot.CarryCount+" kits. Unload with E at the parcel sign.");
            if(lot.worker==0){
                Note(ref y,"Hire one specialist per finished site. $40 per matching repair each morning. Tools required.");
                for(int j=1;j<=3;j++){
                    int hire=j;
                    Row(ref y,YardEconomy.StaffNames[j]+" / Lv "+Y.RankOf(j),YardEconomy.Trades[j],"Hire $150",()=>{Y.StaffSite(Data,lot,hire);RefreshTown();},lot.ReadyBays>0&&Data.money>=150&&!System.Array.Exists(Y.Lots,p=>p.worker==hire));
                }
            }else Row(ref y,YardEconomy.StaffNames[lot.worker]+" / Lv "+Y.RankOf(lot.worker)+" / "+Y.tradeXP[lot.worker]+" repairs",
                YardEconomy.Trades[lot.worker]+" / Last shift "+lot.completedShift,"Release",()=>{Y.StaffSite(Data,lot,0);RefreshTown();});
            if(!lot.branch)Row(ref y,"Open "+YardEconomy.Zones[parcelId]+" branch","Requires staff, a finished bay and paid bills.","Open $400",()=>{Y.OpenLocation(Data,parcelId);RefreshTown();},lot.Staffed&&lot.arrears==0&&Data.money>=400);
            else{
                Note(ref y,(lot.Trading?"OPEN":"PAUSED / check staff and bills")+"   /   Walk-ins today $"+lot.netToday+"   /   Total $"+lot.revenue);
                Note(ref y,"Your projects get priority. Spare capacity serves walk-ins for $"+(85+parcelId*30)+" each after wages.");
            }
            // Parcel tools
        }
        void BuildSites(Transform root){
            for(int i=0;i<3;i++){
                var lot=Y.Lots[i];var site=YardEconomy.Sites[i];
                Sign(site+new Vector3(8,0,11),YardEconomy.Zones[i]+(lot.owned?" / OWNED":" $"+YardEconomy.LandPrice(i)));
                foreach(int a in new[]{-12,12})foreach(int b in new[]{-12,12})
                    Piece(root,site+new Vector3(a,.55f,b),new Vector3(.15f,1.1f,.15f),lot.owned?0x48cb95:0xe99241);
                if(!lot.owned)continue;
                for(int n=0;n<9;n++)if(lot.Planned(n)){
                    var center=site+YardEconomy.Parcel.Offset(n);
                    for(int s=-1;s<=1;s+=2){
                        Piece(root,center+new Vector3(s*2.46f,.045f,0),new Vector3(.065f,.04f,6),0x40cbe3,true);
                        Piece(root,center+new Vector3(0,.045f,s*2.96f),new Vector3(5,.04f,.065f),0x40cbe3,true);
                    }
                    AssembleBay(root,lot,n,center);
                }
                if(lot.CarryCount>0)Sign(site+new Vector3(5,0,11),"E / UNLOAD "+lot.CarryCount);
                for(int j=0;j<lot.stock.Length;j++)if(lot.stock[j]>0){
                    var stack=site+new Vector3(10,0,j*2-6);
                    for(int k=0;k<lot.stock[j];k++)
                        Piece(root,stack+Vector3.up*(.14f+.28f*k),new Vector3(1.25f,.26f,1.32f),j<4?0xab7647:0x467898);
                }
                if(lot.branch){
                    var desk=site+new Vector3(-9,0,10);
                    Sign(desk+Vector3.left*1.8f,lot.Trading?"OPEN / E":"PAUSED / E");
                    Piece(root,desk+Vector3.up*.52f,new Vector3(2,.99f,.86f),0x3f5354).AddComponent<BoxCollider>();
                    Piece(root,desk+Vector3.up*1.09f,new Vector3(2.2f,.14f,.94f),0xb58855);
                    if(lot.Staffed){
                        var employee=desk+Vector3.back*.92f;
                        Piece(root,employee+Vector3.up*.97f,new Vector3(.49f,.8f,.3f),0x28465e);
                        Piece(root,employee+Vector3.up*1.56f,Vector3.one*.36f,0xba825e);
                        for(int s=-1;s<=1;s+=2){
                            Piece(root,employee+new Vector3(.13f*s,.32f,0),new Vector3(.21f,.64f,.24f),0x282c35);
                            Piece(root,employee+new Vector3(.32f*s,1.1f,.12f),new Vector3(.16f,.54f,.21f),0x28465e);
                        }
                    }
                }
                // Site fixtures
            }
        }
        Vector3 WorkPin(Vector3 center,int step)=>center+new Vector3(step%2==0?-1.9f:1.9f,0,step%4<2?2.4f:-2.4f);
        void AssembleBay(Transform root,YardEconomy.Parcel lot,int n,Vector3 center){
            int stage=lot.At(n);
            void Panel(Vector3 offset,Vector3 size,int tint){
                var wall=Piece(root,center+offset,size,tint);
                wall.AddComponent<BoxCollider>();
            }
            if(stage>=1)Piece(root,center+Vector3.up*.045f,new Vector3(5,.09f,6),0x858889);
            if(stage>=2)for(int s=-1;s<=1;s+=2){
                for(int d=-1;d<=1;d+=2)Panel(new Vector3(s*2.36f,2,d*2.85f),new Vector3(.17f,4,.17f),0x413e39);
                Panel(new Vector3(0,3.93f,s*2.85f),new Vector3(5,.22f,.18f),0xb47036);
            }
            if(stage>=3)Panel(Vector3.up*4.12f,new Vector3(5,.18f,6),0x405769);
            if(stage>=4){
                if(n%3==0||!lot.Planned(n-1))Panel(Vector3.left*2.42f+Vector3.up*2,new Vector3(.13f,4,6),0x747e78);
                if(n%3==2||!lot.Planned(n+1))Panel(Vector3.right*2.42f+Vector3.up*2,new Vector3(.13f,4,6),0x747e78);
                if(!lot.Planned(n+3))Panel(Vector3.back*2.91f+Vector3.up*2,new Vector3(5,4,.14f),0x747e78);
            }
            RunUtilities(root,stage,center);
            if(stage<YardEconomy.Parcel.Parts.Length){
                var pin=ConnectionPoint(lot,n,center);
                Piece(root,pin+Vector3.up*.45f,new Vector3(.18f,.9f,.18f),0xff9c29,true);
                Sign(pin+Vector3.right*.24f,(stage<4?"E / ":lot.Started(n)?"E FINISH ":"E RUN ")+YardEconomy.Parcel.Parts[stage]);
            }
        }
        bool SiteInput(){
            if(driving||!Player||!GameKeys.Down(KeyCode.E))return false;
            if(Counter()>=0){estateMenu=true;OpenBusiness(5);return true;}
            for(int id=0;id<3;id++){
                var lot=Y.Lots[id];
                if(!lot.owned)continue;
                if(lot.branch&&GameBalance.FlatDistance(Player.transform.position,YardEconomy.Sites[id]+new Vector3(-9,0,10))<3){
                    parcelId=id;estateMenu=true;OpenBusiness(5);return true;
                }
                if(lot.CarryCount>0&&GameBalance.FlatDistance(Player.transform.position,YardEconomy.Sites[id]+new Vector3(6.5f,0,11))<3){
                    lot.Receive(true);RefreshTown();SaveProgress(false);UI.ShowToast("Collected kits unloaded at "+YardEconomy.Zones[id],3);return true;
                }
                for(int n=0;n<9;n++)if(lot.Planned(n)){
                    int step=lot.At(n);
                    if(step>=YardEconomy.Parcel.Parts.Length)continue;
                    var center=YardEconomy.Sites[id]+YardEconomy.Parcel.Offset(n);
                    if(GameBalance.FlatDistance(Player.transform.position,ConnectionPoint(lot,n,center))>1.9f)continue;
                    var part=YardEconomy.Parcel.Parts[step];
                    if(step<4?lot.Install(n,step):lot.Connect(n,lot.Started(n))){
                        RefreshTown();SaveProgress(false);UI.ShowToast(lot.Started(n)?"Run "+part+" to the opposite post":part+" installed",2);
                    }else UI.ShowToast("Order "+part+" in Business / Land office",3);
                    return true;
                }
            }
            return false;
        }
        Vector3 ConnectionPoint(YardEconomy.Parcel lot,int n,Vector3 center){
            int step=lot.At(n);
            if(step<4)return WorkPin(center,step);
            return center+new Vector3(lot.Started(n)?2:-2,0,-2.4f);
        }
        void RunUtilities(Transform root,int stage,Vector3 center){
            for(int j=4;j<stage;j++){
                int tint=j==4?0xe8a132:j==5?0x469ce2:0xe84d32;
                float h=3.58f-.21f*(j-4);
                Piece(root,center+new Vector3(0,h,-2.68f),new Vector3(4.4f,.08f,.08f),tint);
                for(int s=-1;s<=1;s+=2){
                    Piece(root,center+new Vector3(s*2.13f,(h+1)*.5f,-2.68f),new Vector3(.08f,h-1,.08f),tint);
                    Piece(root,center+new Vector3(s*2.13f,1,-2.68f),new Vector3(.2f,.28f,.21f),tint);
                }
            }
            if(stage>=5){
                var lamp=Piece(root,center+Vector3.up*3.85f,new Vector3(2.6f,.1f,.32f),0xfff7ca,true);
                var light=lamp.AddComponent<Light>();light.range=6;light.intensity=1.6f;
            }
        }
        void BuildSuppliers(Transform root){
            for(int id=0;id<2;id++){
                var p=YardEconomy.Vendors[id];
                int tint=id==0?0xbf6335:0x357784;
                Piece(root,p+new Vector3(0,1.75f,3),new Vector3(8,3.5f,.25f),tint).AddComponent<BoxCollider>();
                Piece(root,p+new Vector3(0,3.6f,1.4f),new Vector3(8.6f,.24f,4),0x3c474e);
                Piece(root,p+Vector3.up*.53f,new Vector3(7,1.06f,.7f),0x82573d).AddComponent<BoxCollider>();
                Plaque(root,p+new Vector3(0,3,-.66f),0,7,.72f,YardEconomy.Shops[id]+" / E");
                for(int i=-3;i<=3;i++){
                    Piece(root,p+new Vector3(i,1.32f,0),new Vector3(.83f,.52f,.62f),i%2==0?tint:0xcfa474);
                    Piece(root,p+new Vector3(i,1.59f,0),new Vector3(.1f,.02f,.62f),0xe7d7ae);
                }
            }
        }
        int Counter(){
            if(!driving&&Player)for(int i=0;i<2;i++)
                if(GameBalance.FlatDistance(Player.transform.position,YardEconomy.Vendors[i])<3)return i;
            return -1;
        }
        void BuildFreight(Transform parent){
            var root=dispatchRoot=RigNode("Parts deliveries",parent);

            foreach(var box in Y.Freight){
                var item=RigNode(box.Label,root);item.position=box.Position;
                box.visual=item;
                if(box.OnBench)Piece(root,box.Station-Vector3.up*.43f,new Vector3(1.22f,.84f,1.24f),0x56606b);
                DrawOrder(item,box);
                if(box.place==3)ShippingHoist(item);
                if(box.place==5)for(int i=0;i<box.straps;i++){
                    float z=i==0?-.16f:.16f;
                    float h=box.part==4?.76f:.46f;
                    Piece(item,new Vector3(0,h,z),new Vector3(1.55f,.045f,.065f),0xfc841e,true);
                    for(int s=-1;s<=1;s+=2)
                        Piece(item,new Vector3(s*.75f,h*.5f,z),new Vector3(.045f,h,.065f),0xfc841e,true);
                }
            }

            Piece(root,YardEconomy.Shipment.Bench+Vector3.up*.045f,new Vector3(2,.07f,1),0xe39c34);
            for(int i=0;i<3;i++){
                var p=YardEconomy.Shipment.StoreAt(i);
                int color=i==0?0x9b6937:i==1?0x506073:0x984d38;
                for(int j=0;j<3;j++)Piece(root,p+Vector3.up*(.11f+j*1.18f),new Vector3(3.1f,.09f,1.34f),color);
                for(int s=-1;s<=1;s+=2)
                    Piece(root,p+new Vector3(s*1.55f,1.28f,0),new Vector3(.09f,2.56f,i==0?.12f:1.34f),color).AddComponent<BoxCollider>();
                Piece(root,p+new Vector3(0,1.28f,-.7f),new Vector3(3.1f,2.56f,.09f),color).AddComponent<BoxCollider>();
                Plaque(root,p+new Vector3(0,2.55f,.69f),180,3.1f,.36f,"E / "+YardEconomy.Shipment.Stores[i]);
            }
            // Freight scenery
        }
        void DrawOrder(Transform item,YardEconomy.Shipment box){
            float w=box.part==4?1.12f:.64f;
            if(!box.unpacked){
                for(int side=-1;side<=1;side+=2)Piece(item,new Vector3(side*w*.42f,.052f,0),new Vector3(.12f,.104f,w),0x785338);
                Piece(item,new Vector3(0,.12f,0),new Vector3(w+.18f,.07f,w),0xb28350);
            }
            if(box.unpacked){
                Piece(item,new Vector3(0,.045f,0),new Vector3(w,.09f,w*.82f),0x835f41);
                Piece(item,Vector3.up*w*.32f,new Vector3(w*.82f,w*.49f,w*.61f),0x495866);
                int fins=box.part==4?6:3;
                for(int i=0;i<fins;i++)Piece(item,new Vector3(w*.76f*((i+.5f)/fins-.5f),w*.6f,0),new Vector3(.06f,.09f,w*.66f),0xb1c0c4);
                Plaque(item,new Vector3(0,w*.34f,-w*.32f),0,w*.75f,.14f,"#"+box.id);
                return;
            }
            Piece(item,Vector3.up*(w*.41f+.15f),new Vector3(w,w*.82f,w*.82f),0xba8350);
            Piece(item,Vector3.up*(w*.825f+.15f),new Vector3(.09f,.012f,w*.83f),0xe8ce96);
            Plaque(item,new Vector3(0,w*.44f,-w*.42f),0,w*.94f,.17f,"#"+box.id);
        }
        Transform dispatchRoot;
        bool UpdateShipment(string note){
            if(dispatchRoot){dispatchRoot.gameObject.SetActive(false);Destroy(dispatchRoot.gameObject);}
            BuildFreight(yardObjects.transform);
            UI.ShowToast(note,3);SaveProgress(false);return true;
        }
        bool FreightInput(){
            if(driving||!Player)return false;
            var pos=Player.transform.position;
            YardEconomy.Shipment near=null;
            float range=1.85f;
            foreach(var package in Y.Freight){
                if(package.place==4||package.place==5)continue;
                float distance=GameBalance.FlatDistance(pos,package.Position);
                if(package.place>=6&&package.place<=8){
                    float eye=camComponent.transform.forward.y;
                    if((eye>-.22f)!=(package.bin>=2)&&Y.Freight.Exists(q=>q.place==package.place&&q.bin==(package.bin^2)))continue;
                }
                if(distance<range){range=distance;near=package;}
            }
            var held=Y.HeldPart;
            var returned=held??near;
            if(returned!=null&&GameKeys.Held(KeyCode.LeftShift)&&GameKeys.Down(KeyCode.E)&&Y.RefundOrder(Data,returned,pos))
                return UpdateShipment("Refunded $"+returned.price+" for "+returned.Label);
            if(held!=null){
                var forward=Player.transform.forward;
                if(held.visual){
                    var target=pos+Vector3.up*.99f+forward*.83f;
                    if(held.place==3){
                        target=pos+forward*1.5f;target.y=WorldBuilder.Grade(target.x,target.z)+.67f;
                    }
                    held.visual.SetPositionAndRotation(target,Player.transform.rotation);
                }
                if(GameKeys.Down(KeyCode.E)){
                    for(int i=0;i<3;i++)if(GameBalance.FlatDistance(pos,YardEconomy.Shipment.StoreAt(i))<2.45f){
                        if(Y.StowPart(held,i))return UpdateShipment("Stored on "+YardEconomy.Shipment.Stores[i]);
                        UI.ShowToast("Storage full",2);return true;
                    }
                    if(AtTailgate(pos)&&Y.LoadBed(held,Y.Active,CargoBed))return UpdateShipment("E twice at tailgate to strap / Shift + E unload");
                    var point=pos+forward;point.y=WorldBuilder.Grade(point.x,point.z);
                    held.SetDown(point);
                    return UpdateShipment(held.OnBench?"Ready in My bays / Service":"Set down "+held.Label);
                }
                if(GameKeys.Down(KeyCode.F)){UI.ShowToast("Set down the part with E first",2);return true;}
                return false;
            }
            if(Y.TruckCargo!=null&&AtTailgate(pos)&&GameKeys.Down(KeyCode.E)){
                var cargoBox=Y.TruckCargo;
                if(GameKeys.Held(KeyCode.LeftShift)){
                    var ground=pos;ground.y=WorldBuilder.Grade(pos.x,pos.z);
                    cargoBox.SetDown(ground);return UpdateShipment(cargoBox.OnBench?"Delivered":"Unloaded at your feet");
                }
                if(cargoBox.Ratchet())return UpdateShipment(cargoBox.straps==2?"Both straps secure":"One strap / E to tighten second");
                UI.ShowToast("Straps secure / Shift + E to unload",3);return true;
            }
            if(GameBalance.FlatDistance(pos,StockPC)<1.7f&&GameKeys.Down(KeyCode.E)){
                stockScreen=true;OpenBusiness(3);return true;
            }
            // Freight actions
            if(near==null||!GameKeys.Down(KeyCode.E))return false;
            if(near.Unpack())return UpdateShipment("Unpacked "+near.Label);
            if(Y.SlingEngine(near))return UpdateShipment("Engine on rolling hoist / E to lower at receiving");
            if(Y.TakePart(near))return UpdateShipment("Carrying "+near.Label+" / E at receiving (-19,-13)");
            UI.ShowToast(near.Label,2);return true;
        }
        void ShippingHoist(Transform item){
            for(int side=-1;side<=1;side+=2){
                Piece(item,new Vector3(.69f*side,-.5f,0),new Vector3(.11f,.12f,1.66f),0xbc3526);
                for(int end=-1;end<=1;end+=2)
                    Piece(item,new Vector3(.69f*side,-.59f,.76f*end),new Vector3(.13f,.16f,.16f),0x292932);
            }
            Piece(item,new Vector3(0,-.5f,-.77f),new Vector3(1.5f,.1f,.13f),0xbc3526);
            Piece(item,new Vector3(0,.57f,-.77f),new Vector3(.12f,2.16f,.12f),0xbc3526);
            Piece(item,new Vector3(0,1.65f,-.36f),new Vector3(.12f,.12f,1),0xbc3526);
            Piece(item,new Vector3(0,1.15f,0),new Vector3(.045f,1,.045f),0x323837);
        }
        Vector3 CargoBed=>Car.transform.TransformPoint(new Vector3(0,1.03f,-Spec.length*.29f));
        bool AtTailgate(Vector3 pos)=>Car&&haul<0&&Y.Active!=null&&TowTruck&&GameBalance.FlatDistance(pos,CargoBed)<2.45f;
        Vector3 previousTruckVelocity;
        int trackedShipment;
        bool trackingSpeed;
        void TrackShipment(){
            var cargoBox=Y.TruckCargo;
            if(cargoBox==null)return;
            if(!Car||Y.Active?.uid!=cargoBox.carrier){
                var pos=cargoBox.ground;pos.y=WorldBuilder.Grade(pos.x,pos.z);
                cargoBox.SetDown(pos);UpdateShipment("Cargo unloaded before vehicle switch");return;
            }
            if(haul>=0)return;
            cargoBox.ground=CargoBed;
            if(cargoBox.visual)cargoBox.visual.SetPositionAndRotation(CargoBed,Car.transform.rotation);
            if(!driving||!Car.Body||Time.deltaTime<=0){trackingSpeed=false;return;}
            Vector3 velocity=Car.Body.velocity;
            if(trackingSpeed&&trackedShipment==cargoBox.id){
                var acceleration=(velocity-previousTruckVelocity)/Time.deltaTime;
                float force=Mathf.Min(24,Mathf.Max(0,-Vector3.Dot(Car.transform.forward,acceleration))+Mathf.Abs(Vector3.Dot(Car.transform.right,acceleration)));
                if(cargoBox.ShiftCargo(Car.SpeedKmh,force,Time.deltaTime)){
                    Vector3 spill=Car.transform.position-Car.transform.forward*(Spec.length*.5f+1.3f);
                    spill.y=WorldBuilder.Grade(spill.x,spill.z);
                    cargoBox.SetDown(spill);cargoBox.lost=!cargoBox.OnBench;
                    UpdateShipment("Cargo fell off / M to locate "+cargoBox.Label);trackingSpeed=false;return;
                }
                if(cargoBox.visual)cargoBox.visual.position-=Car.transform.forward*cargoBox.slide*.78f;
            }
            trackedShipment=cargoBox.id;trackingSpeed=true;previousTruckVelocity=velocity;
        }
        ProjectCar selectedBuyer;
        int catalogFit;
        bool stockScreen;
        string searchParts="";
        int locatePart;
        static readonly Vector3 StockPC=new Vector3(-22,0,-11);
        void InventoryDesk(ref float y){
            int value=0,ready=0;
            foreach(var p in Y.Freight){value+=p.price;if(p.Ready)ready++;}
            Note(ref y,"On hand "+Y.Freight.Count+" / 16    Paid $"+value+"    Fit-ready "+ready);
            Note(ref y,"Search by part, model, order number or location");
            searchParts=GUI.TextField(new Rect(0,y,466,38),searchParts,40);
            if(Btn(474,y,148,"Clear"))searchParts="";
            y+=50;
            foreach(var box in Y.Freight){
                if(!box.Matches(searchParts))continue;
                var target=Y.garage.Find(c=>c.uid==box.owner);
                var fit=target==null?"No project":target.model!=box.model?"Mismatch":box.Ready?"Ready":box.unpacked?"Open":"Sealed";
                var pos=box.visual?box.visual.position:box.Position;
                Row(ref y,box.Label+"  /  "+fit+"  /  $"+box.price,
                    Catalog.cars[box.model].n+"  "+box.Location+" ("+Mathf.RoundToInt(pos.x)+", "+Mathf.RoundToInt(pos.z)+")",
                    locatePart==box.id?"Unmark":"Mark on M",()=>locatePart=locatePart==box.id?0:box.id);
            }
            Note(ref y,"Rebuild bench / ready and used stock");
            for(int i=0;i<Y.spares.Length;i++)if(Y.spares[i]+Y.cores[i]>0)
                Note(ref y,Catalog.problems[i].l+" / "+Y.spares[i]+" rebuilt / "+Y.cores[i]+" cores");
        }
        void ModOrder(ref float y,ProjectCar car,int group,int option,int cost,string title,string description,bool available,System.Action fit){
            var ticket=Y.Accessory(car,3,group);
            bool pending=ticket!=null;
            bool installed=group switch {
                1=>option==car.induction,
                2=>option/10==car.pipeSize&&(car.pipeSize==0||option%10==car.pipeRoute),
                3=>option==car.differential,
                4=>car.cooling>=2,
                6=>option==car.suspensionKit,
                7=>option==car.transmission,
                8=>option==car.clutch,
                _=>false
            };
            string button=installed?"Installed":!available?"Unavailable":pending?ticket.choice!=option?"Other pending":ticket.Ready?"Install":ticket.Location:cost==0?"Refit":"Order $"+cost;
            Row(ref y,title,description,button,()=>{
                if(Y.SupplyMod(Data,car,group,option,cost,title))fit();
                RefreshTown();
            },available&&(pending?ticket.choice==option&&ticket.Ready:cost==0||Data.money>=cost&&Y.Freight.Count<16));
        }
        int transferAmount=100;
        void Banking(ref float y){
            Note(ref y,"BANKING   /   Personal $"+Y.personalCash+"     Business $"+Mathf.FloorToInt(Data.money));
            int[] choices={10,35,100,500,1000,5000};
            for(int i=0;i<choices.Length;i++)
                if(Btn(i*104,y,99,"$"+choices[i],transferAmount==choices[i]))transferAmount=choices[i];
            y+=47;
            if(Btn(0,y,307,"To personal $"+transferAmount,false,Data.money>=transferAmount)){
                Y.TransferCash(Data,transferAmount,true);Changed();GUIUtility.ExitGUI();
            }
            if(Btn(312,y,307,"To business $"+transferAmount,false,Y.personalCash>=transferAmount)){
                Y.TransferCash(Data,transferAmount,false);Changed();GUIUtility.ExitGUI();
            }
            y+=50;
            Note(ref y,"Personal pays rent, home, meals, tuition, clothing, phone fuel and personal vehicles. Shop work uses business funds.");
        }
        bool lifeScreen;
        static readonly Vector3 Residence=new Vector3(-74,0,46);
        void LifeDesk(ref float y){
            if(Btn(0,y,620,phoneOpen?"Back to Personal life":"P / Phone, messages and GPS")){
                phoneOpen=!phoneOpen;scroll=0;GUIUtility.ExitGUI();
            }
            y+=50;
            Note(ref y,"Personal $"+Y.personalCash+" / Business $"+Mathf.FloorToInt(Data.money));
            if(phoneOpen){PhoneDesk(ref y);return;}
            Banking(ref y);
            Row(ref y,"Optional hunger and fatigue","Above 65 percent, walking and running slow down.",Y.needsEnabled?"Disable":"Enable",()=>Y.needsEnabled=!Y.needsEnabled);
            if(Y.needsEnabled)Row(ref y,"Hunger "+Mathf.RoundToInt(Y.hunger)+"% / fatigue "+Mathf.RoundToInt(Y.fatigue)+"%",
                "Meals restore 60 hunger. Rest at a bed or end the day.","Eat $8",()=>Y.Meal(Data),Y.hunger>0);
            Row(ref y,"Pine Lane house","West of town at (-74,46) / buy a bed to sleep",Y.homeowner?"Owned":"Buy $4800",()=>{if(Y.BuyHome(Data))RefreshTown();},!Y.homeowner);
            if(Y.homeowner)for(int i=0;i<4;i++){
                int id=i;bool placed=(Y.furniture&(1<<i))!=0;
                Row(ref y,YardEconomy.Furnish[i],"Pine Lane",placed?"Placed":"Buy $"+YardEconomy.DecorPrice[i],()=>{if(Y.FurnishHome(Data,id))RefreshTown();},!placed);
            }
            if(!Y.homeowner)Row(ref y,"Pine Lane apartment",Y.tenant?"$35 due day "+Y.rentDay+" / unpaid ends lease":"Rent $35 per day at (-55,72)",Y.tenant?"End lease":"Rent $35",()=>{
                if(Y.tenant)Y.tenant=false;else Y.Lease(Data);RefreshTown();
            });
            Note(ref y,"Personal showroom / road vehicles use a regular bay");
            if(Btn(0,y,130,"Previous")||Btn(490,y,130,"Next")){
                int direction=Event.current.mousePosition.x<250?-1:1;
                do retailModel=(retailModel+direction+Catalog.cars.Length)%Catalog.cars.Length;while(Catalog.cars[retailModel].c);
            }
            TextAt(150,y,330,Catalog.cars[retailModel].n,18,Sea,42);y+=48;
            Row(ref y,"Factory condition","Personal resale starts at 75% / "+Y.RoadCount+" of "+Y.slots+" bays","Buy $"+Y.Retail(retailModel),()=>{
                var purchase=Y.BuyPersonal(Data,retailModel);
                if(purchase!=null){RefreshTown();Page(1);selection=Y.garage.IndexOf(purchase);workshop=0;}
            },Y.RoadCount<Y.slots);
            Note(ref y,"Technical college / finish three matching repairs yourself to certify");
            for(int j=0;j<3;j++){
                int course=j;
                Row(ref y,YardEconomy.Courses[j]+" / "+Y.hoursLogged[j]+" of 3",YardEconomy.Trades[j+1],
                    (Y.licenses&(1<<j))!=0?"Certified -15%":(Y.enrolled&(1<<j))!=0?"Enrolled":"Enroll $120",
                    ()=>Y.Enroll(Data,course),(Y.enrolled&(1<<j))==0);
            }
            Note(ref y,"Wardrobe / visor reduces the simulated welding flash");
            for(int j=0;j<4;j++){
                int item=j;
                bool worn=j==3?Y.visor:j==Y.outfit;
                bool owned=j==0||(Y.wardrobe&(1<<j))!=0;
                Row(ref y,YardEconomy.Clothes[j],j==3?"Auto-darkening lens":"Jacket and sleeves",
                    worn?(j==3?"Remove":"Equipped"):owned?"Wear":j==3?"Buy $95":"Buy $45",()=>Y.Dress(Data,item),!worn||j==3);
            }
            // Career services
        }
        void Dwelling(Transform root,Vector3 pos,string title,int furnishing,int tint){
            var house=RigNode(title,root);house.position=pos;
            void Board(float x,float y,float z,float w,float h,float d,int color){
                Piece(house,new Vector3(x,y,z),new Vector3(w,h,d),color).AddComponent<BoxCollider>();
            }
            Board(0,.02f,0,9,.04f,7,0x976d4b);
            Board(0,1.6f,3.5f,9,3.2f,.2f,tint);
            for(int s=-1;s<=1;s+=2){
                Board(s*4.5f,1.6f,0,.2f,3.2f,7,tint);
                Board(s*2.75f,1.6f,-3.5f,3.5f,3.2f,.2f,tint);
                Board(s*2.75f,1.6f,-3.63f,1.9f,1.3f,.08f,0x536e7b);
                Board(s*2.75f,1.6f,-3.7f,.09f,1.3f,.08f,0xe9dec2);
            }
            Board(0,2.9f,-3.5f,2,.6f,.2f,tint);
            Board(0,3.28f,0,9.6f,.22f,7.6f,0x38444f);
            Plaque(house,new Vector3(0,2.91f,-3.64f),0,3,.49f,title);
            if((furnishing&1)!=0){
                Board(-3,.32f,1.6f,1.85f,.58f,2.7f,0x587787);
                Board(-3,.7f,2.5f,1.58f,.18f,.55f,0xf5e6cd);
            }
            if((furnishing&2)!=0){
                Board(2,.31f,2.5f,3,.6f,1.1f,0xb25936);Board(2,.83f,2.93f,3,.55f,.25f,0xa35130);
            }
            if((furnishing&4)!=0){
                Board(2,.8f,-1,2,.12f,1.2f,0xcc9258);Board(2,.43f,-1,.4f,.8f,.4f,0x573e30);
            }
            if((furnishing&8)!=0){
                Board(-3,.8f,-1.5f,.09f,1.6f,.09f,0x363132);
                var glow=Piece(house,new Vector3(-3,1.65f,-1.5f),Vector3.one*.46f,0xffda8a,true).AddComponent<Light>();
                glow.range=6;glow.color=new Color(1,.78f,.52f);
            }
        }
        static readonly Vector3 Apartment=new Vector3(-55,0,72);
        int retailModel;
        bool phoneOpen;
        static readonly string[] PhoneLabels={"Off","Garage","Apartment","House","Parts dock","West Works","Dispatch","Diner"};
        Vector3 PhonePoint(int id){
            switch(id){
                case 1:return GameBalance.BayPosition;
                case 2:return Apartment;
                case 3:return Residence;
                case 4:return YardEconomy.Shipment.Dock;
                case 5:return Depot;
                case 6:return CallSite;
                default:return new Vector3(48,0,-16);
            }
        }
        void PhoneDesk(ref float y){
            Note(ref y,"PHONE    /    "+Data.hour.ToString("00.0")+" h    /    Day "+Y.day);
            Row(ref y,"Fuel service","Deliver 5 L to your dispatched vehicle once per day","Call $25",()=>Y.CallFuel(Data),Y.Active!=null&&Y.Active.fuelUsed>=5&&Y.callStamp!=Y.day+1);
            Row(ref y,"County dispatch",Y.RoadCall?"Driver needs a jump start / $125":"No calls pending","Call",()=>{
                Y.TextPhone("Driver / Meet me at "+Mathf.RoundToInt(CallSite.x)+", "+Mathf.RoundToInt(CallSite.z)+". Hold E beside my car.");
                Y.gps=6;
            },Y.RoadCall);
            Note(ref y,"GPS / "+PhoneLabels[Y.gps]+" / compass distance on HUD");
            for(int i=0;i<PhoneLabels.Length;i++){
                if(Btn((i%4)*157,y+(i/4)*48,152,PhoneLabels[i],i==Y.gps)){
                    Y.gps=i;Changed();GUIUtility.ExitGUI();
                }
            }
            y+=98;
            Note(ref y,"AUTO EXCHANGE / private listings refresh each morning");
            for(int n=0;n<3;n++){
                int slot=n;
                Row(ref y,Catalog.cars[Y.ListingModel(slot)].n,(2-n)+" reported faults / personal purchase",
                    Y.ListingSold(n)?"Sold":"Buy $"+Y.ListingCost(n),()=>{if(Y.BuyListing(Data,slot)!=null)RefreshTown();},
                    !Y.ListingSold(n)&&Y.RoadCount<Y.slots);
            }
            foreach(var car in Y.garage)if(car.personal){
                Row(ref y,"Offer / "+car.Name,"Park, repair and clear orders before accepting.","Sell $"+Y.PrivateBid(car),()=>{
                    if(Y.AcceptBid(Data,car))RefreshTown();
                },car!=Y.Active&&car!=payload&&car.Full&&!car.Incomplete&&!car.NeedsRetest&&!Y.Freight.Exists(b=>b.owner==car.uid));
            }
            Banking(ref y);
            // Phone apps
            Note(ref y,"Messages / newest first");
            if(Y.inbox!=null)foreach(var sms in Y.inbox)Note(ref y,sms);
        }
        void RefreshTown(){
            Unhook();recoverable.Clear();parked.Clear();
            if(yardObjects)Destroy(yardObjects);
            traffic.Clear();people.Clear();deer.Clear();
            if(Y==null)return;
            EnsureDriveBays();builtDay=Y.day;
            yardObjects=new GameObject("Business district");yardObjects.transform.SetParent(transform,false);
            var root=yardObjects.transform;
            for(int i=0;i<Y.slots;i++){
                var pos=RoadStall(i);
                Piece(root,pos,new Vector3(3.45f,.025f,7.3f),Y.covered?0x59616a:0x917755);
                if(Y.covered){
                    Piece(root,pos+Vector3.up*3.95f,new Vector3(3.6f,.13f,7.35f),0x47515b);
                    for(int k=-1;k<=1;k+=2)Piece(root,pos+new Vector3(1.64f*k,2,3.4f),new Vector3(.1f,4,.1f),0xe39439);
                }
                }
            BuildDepot(root);FreightMarker(root);RecoverySites(root);
            for(int i=0;i<Y.garage.Count;i++){
                if(Y.garage[i]==Y.Active||Y.garage[i]==payload)continue;
                var pos=Stall(i);
                var c=Y.garage[i];var f=YardFleet.Create(c,root);f.transform.position+=pos;recoverable[f.transform]=c;parked[c]=f.transform;

            }
            for(int i=0;i<Stops.Length;i++){

                Sign(Stops[i],StopNames[i]);
            }
            if(Y.hydrant){Piece(root,Hydrant+Vector3.up*.5f,new Vector3(.42f,1,.42f),0xff4422);Sign(Hydrant,"BURST HYDRANT");}
            if(Y.rain){
                shower=new GameObject(Y.Snowing?"Flurries":"Rain").transform;shower.SetParent(root,false);
                for(int i=0;i<185;i++)Piece(shower,new Vector3(Random.Range(-9f,9),Random.Range(-5f,6),Random.Range(-9f,9)),Y.Snowing?Vector3.one*.052f:new Vector3(.012f,.28f,.012f),Y.Snowing?0xf2f8ff:0x94b7c9,true);
            }
            for(int i=0;i<6;i++){
                var a=new GameObject("Traffic").transform;a.SetParent(root,false);traffic.Add(a);
                YardFleet.Create(new ProjectCar{model=new[]{0,5,13,27,43,34}[i],paint=Catalog.paints[i].c},a);
                for(int j=-1;j<=1;j+=2)Piece(a,new Vector3(j*.6f,.6f,i==4?3.3f:2.04f),new Vector3(.32f,.18f,.1f),0xffedaa,true);
            }
            for(int i=0;i<10;i++){
                var a=new GameObject("Pedestrian").transform;a.SetParent(root,false);people.Add(a);
                Piece(a,new Vector3(0,1,0),new Vector3(.43f,.7f,.28f),Catalog.paints[i%6].c);
                Piece(a,new Vector3(0,1.54f,0),Vector3.one*.34f,0xc9906a);
                for(int j=-1;j<=1;j+=2)Piece(a,new Vector3(.11f*j,.36f,0),new Vector3(.18f,.72f,.19f),0x223347);
                for(int j=-1;j<=1;j+=2)Piece(a,new Vector3(.296f*j,1,0),new Vector3(.145f,.58f,.194f),Catalog.paints[i%6].c);
            }
        BuildLakes(root);
            BuildPumps(root);
            Roadside(root);
            BuildCrawl(root);
            ShowCars(root);
            BuildWildlife(root);
            if(Y.heavyYard)BuildRoadSite(root);
            if(Y.heavyYard)BuildFootings(root);
            if(Y.heavyYard)BuildWoodlot(root);
            if(Y.heavyYard)BuildLiftJobs(root);
            if(Y.heavyYard)BuildPlowRoute(root);
            BuildSites(root);
            BuildSuppliers(root);
            BuildFreight(root);
            Sign(YardEconomy.Shipment.Dock+Vector3.left*2,"PARTS DOCK");
            Sign(YardEconomy.Shipment.Bench+Vector3.left*1.2f,"E / RECEIVING");
            Piece(root,StockPC+Vector3.up*.55f,new Vector3(1.55f,1.1f,.76f),0x394957).AddComponent<BoxCollider>();
            Piece(root,StockPC+Vector3.up*1.32f,new Vector3(.16f,.45f,.16f),0x252831);
            Plaque(root,StockPC+Vector3.up*1.67f,0,1.42f,.68f,"E / INVENTORY");
            Piece(root,StockPC+new Vector3(0,1.14f,-.19f),new Vector3(.76f,.07f,.24f),0x222831);
            Dwelling(root,Residence,Y.homeowner?"PINE LANE":"FOR SALE",Y.homeowner?Y.furniture:0,0x89715a);
            Dwelling(root,Apartment,Y.tenant?"FLAT 2 / HOME":"TO LET",Y.tenant?7:0,0x596f7a);
            if(Player)Player.WearJacket(Y.outfit);
            Decorate(root);
        }
        static readonly Vector3[] Pumps={new Vector3(-104,0,58),new Vector3(154,0,105)};
        int nozzle=-1;
        LineRenderer hoseLine;
        Transform nozzleGrip;
        float pumped;
        void BuildPumps(Transform root){
            nozzle=-1;
            foreach(var p in Pumps){
                Piece(root,p+Vector3.up*.06f,new Vector3(2,.12f,2),0x727577);
                var pump=Piece(root,p+Vector3.up*.99f,new Vector3(.84f,1.8f,.7f),0xb63922);
                pump.AddComponent<BoxCollider>();
                Piece(root,p+Vector3.up*1.38f,new Vector3(.9f,.55f,.76f),0x132d33);
                Piece(root,p+Vector3.up*2.95f,new Vector3(3,.21f,3),0xffb624);
                Piece(root,p+Vector3.up*2.32f,new Vector3(.18f,1,.18f),0x41444b);
                Plaque(root,p+new Vector3(0,1.4f,-.39f),180,.78f,.33f,"$2 / L");
            }
            nozzleGrip=RigNode("Pump nozzle",root);
            Piece(nozzleGrip,Vector3.zero,new Vector3(.08f,.19f,.1f),0x129463);
            Piece(nozzleGrip,new Vector3(0,.1f,.1f),new Vector3(.04f,.04f,.26f),0xb6c0c4);
            hoseLine=nozzleGrip.gameObject.AddComponent<LineRenderer>();
            hoseLine.positionCount=3;hoseLine.widthMultiplier=.038f;
            hoseLine.sharedMaterial=Mat.Lit(YardFleet.Tint(0x14171b));
            nozzleGrip.gameObject.SetActive(false);
        }
        int PumpNear(){
            if(driving||!Player||Y?.Active==null||!Car)return -1;
            for(int i=0;i<Pumps.Length;i++)
                if(GameBalance.FlatDistance(Player.transform.position,Pumps[i])<2.4f)return i;
            return -1;
        }
        bool AtFiller()=>GameBalance.FlatDistance(Player.transform.position,Car.transform.position)<3.3f;
        string PumpHint(){
            if(Y?.Active==null||!Car||!Player||driving)return null;
            if(nozzle>=0)return (AtFiller()?"Hold LMB to pump":"Walk to vehicle")+"   /   "+pumped.ToString("F1")+" L   $"+(2*pumped).ToString("F2")+"   /   E return";
            if(PumpNear()>=0)return "E   Take nozzle   /   $2 per litre   /   Park within 7 m";
            return AtFiller()&&Y.Active.Litres<=0?"E   Emergency 2 L reserve":null;
        }
        void ReturnNozzle(){
            nozzle=-1;if(nozzleGrip)nozzleGrip.gameObject.SetActive(false);SaveProgress(false);
        }
        bool PumpControl(){
            if(nozzle<0){
                if(driving||Y.Active==null||!Car||!Player||!GameKeys.Down(KeyCode.E))return false;
                int i=PumpNear();
                if(i<0){
                    if(!AtFiller()||Y.Active.Litres>0)return false;
                    Y.Active.fuelUsed=Y.Active.Tank-2;SaveProgress(false);UI.ShowToast("2 L reserve added. Find Fuel on M.",3);return true;
                }
                if(GameBalance.FlatDistance(Car.transform.position,Pumps[i])>7){UI.ShowToast("Move the vehicle closer.",2);return true;}
                nozzle=i;pumped=0;nozzleGrip.gameObject.SetActive(true);return true;
            }
            Vector3 anchor=Pumps[nozzle]+Vector3.up*1.2f;
            if(driving||!Car||Y.Active==null||GameKeys.Down(KeyCode.E)||GameKeys.Down(KeyCode.Escape)||
               GameKeys.Down(KeyCode.F)||GameKeys.Down(KeyCode.B)||Vector3.Distance(Player.transform.position,anchor)>8){
                ReturnNozzle();return true;
            }
            var end=camComponent.transform.TransformPoint(.19f,-.13f,.52f);
            nozzleGrip.SetPositionAndRotation(end,camComponent.transform.rotation);
            hoseLine.SetPosition(0,anchor);hoseLine.SetPosition(1,(anchor+end)/2-Vector3.up*.55f);hoseLine.SetPosition(2,end);
            if(AtFiller()&&Input.GetMouseButton(0)){
                pumped+=Y.Active.Refuel(Data,Time.deltaTime);
                if(Y.Active.fuelUsed<=0||Data.money<=0){ReturnNozzle();UI.ShowToast("Pump stopped   /   "+pumped.ToString("F1")+" L",3);}
            }
            return false;
        }
        void Decorate(Transform r){
            bool Has(int i)=>(Y.decor&(1<<i))!=0;
            if(Has(0)){Piece(r,new Vector3(-17,7.8f,6),new Vector3(.08f,5,.08f),0xaaaaaa);Piece(r,new Vector3(-16,10,6),new Vector3(2,.9f,.08f),0xe66232);}
            if(Has(1))for(int i=0;i<20;i++)Piece(r,new Vector3(-20+i,4-.35f*Mathf.Sin(i*.5f),0),Vector3.one*.15f,Catalog.paints[i%6].c,true);
            if(Has(2))for(int i=0;i<12;i++)Piece(r,new Vector3(-15+i*.7f,3.7f,.05f),new Vector3(.7f,.16f,2),i%2==0?0xde532e:0xece2bd);
            if(Has(3))for(int i=0;i<24;i++)Piece(r,new Vector3(-21,.38f,-14+i*.9f),new Vector3(.48f,.76f,.58f),Catalog.paints[i%6].c);
            if(Has(4))Plaque(r,TownLift+new Vector3(0,4.75f,10.1f),180,10,1,"JUNKYARD   /   GARAGE");
            if(Has(5))for(int i=0;i<8;i++)Piece(r,new Vector3(-21,1,4+i),new Vector3(.15f,2,1),Catalog.paints[i%6].c);
            if(Has(6))for(int i=0;i<5;i++)Piece(r,new Vector3(-15+i*2,6.16f,6),new Vector3(1.9f,.12f,3),0x21375b);
            if(Has(7)){Piece(r,new Vector3(-11,5,-21),new Vector3(10,.6f,.6f),0xe39128);foreach(int x in new[]{-16,-6})Piece(r,new Vector3(x,2.5f,-21),new Vector3(.4f,5,.4f),0x3e4954);}
            if(Y.levels[10]==0)return;
            float h=3+Y.houseStyle;
            Piece(r,new Vector3(-50,h/2,76),new Vector3(8,h,5),Catalog.wallColors[Y.wall].c);
            Piece(r,new Vector3(-50,h,76),new Vector3(9,.6f,6),Catalog.roofColors[Y.roof].c);
            Piece(r,new Vector3(-50,1,78.53f),new Vector3(1,2,.1f),0x633e26);
            if((Y.extras&1)>0)Piece(r,new Vector3(-50,.13f,79.3f),new Vector3(4,.26f,1.6f),0xad7754);
            if((Y.extras&2)>0)Piece(r,new Vector3(-56,1.4f,76),new Vector3(4,2.8f,5),0x5a656b);
            if((Y.extras&4)>0)Piece(r,new Vector3(-43,.12f,76),new Vector3(4,.24f,5),0x299cca);
        }
        static void Loop(Transform a,float time,float radius){
            float segment=Mathf.Repeat(time,8*radius)/(radius*2);
            int side=(int)segment;
            var rotation=Quaternion.Euler(0,-side*90,0);
            a.position=rotation*new Vector3((segment-side)*2*radius-radius,.04f,-radius);
            a.rotation=rotation*Quaternion.Euler(0,90,0);
        }
        void AudioSetup(){
            if(engineAudio)return;
            AudioListener.volume=PlayerPrefs.GetFloat("JG.volume",1);
            tone=AudioClip.Create("Motor",22050,1,22050,false);
            float[] data=new float[22050];
            for(int i=0;i<data.Length;i++){float x=2*Mathf.PI*52*i/data.Length;data[i]=.45f*Mathf.Sin(x)+.27f*Mathf.Sin(2*x)+.15f*Mathf.Sin(4*x);}
            tone.SetData(data,0);engineAudio=gameObject.AddComponent<AudioSource>();engineAudio.loop=true;engineAudio.clip=tone;engineAudio.volume=0;engineAudio.Play();
            shopAudio=gameObject.AddComponent<AudioSource>();shopAudio.volume=Mix[2];
            truckIdle=Resources.Load<AudioClip>("Sonniss/Diesel");
            gearTick=Resources.Load<AudioClip>("Sonniss/Pawl");
            hydraulic=Resources.Load<AudioClip>("Sonniss/Hydraulics");
            hitchSnap=Resources.Load<AudioClip>("Sonniss/Catch");
            compressor=gameObject.AddComponent<AudioSource>();compressor.loop=true;compressor.volume=.085f*Mix[3];
            compressor.clip=Resources.Load<AudioClip>("Sonniss/Workshop");
        }
        void PlayShopSound(){AudioSetup();shopAudio.pitch=3;shopAudio.PlayOneShot(tone,.035f);}
        void LateUpdate(){DrawTrailerWheels();
            if(onLift!=null)UpdateLeads();
            if(!engineAudio)return;
            var clip=truckIdle&&Car&&Spec.mass>2000?truckIdle:tone;
            if(engineAudio.clip!=clip){engineAudio.clip=clip;engineAudio.Play();}
            engineAudio.volume=Mode==GameMode.Playing&&driving&&(haul>=0||Y?.Active?.EngineDead!=true)?.19f*Mix[1]:0;
            if(Car)engineAudio.pitch=(Spec.mass>2000&&truckIdle?1f:Spec.mass>2000?.62f:1)+Mathf.Min(2,Car.SpeedKmh/40);
        }
        int Place(){
            if(driving||Y==null)return -1;
            var pos=Player.transform.position;
            if(Y.hydrant&&GameBalance.FlatDistance(pos,Hydrant)<2)return 21;
            for(int i=0;i<Stops.Length;i++)if(GameBalance.FlatDistance(pos,Stops[i])<2.2f)return 10+i;
            for(int i=0;i<Y.garage.Count;i++)if(Y.garage[i]!=Y.Active&&Y.garage[i]!=payload&&GameBalance.FlatDistance(pos,parked.TryGetValue(Y.garage[i],out var parkedAt)&&parkedAt?parkedAt.position:Stall(i))<3.6f)return i;
            return -1;
        }
        float restUntil;
        int restRoom=-1;
        bool InteriorAction(bool use){
            if(driving||haul>=0||entrant!=null||!Player||Mode!=GameMode.Playing)return false;
            Vector3 at=Player.transform.position;
            bool Near(Transform room,float x,float z,float radius){
                return room&&(room.InverseTransformPoint(at)-new Vector3(x,0,z)).sqrMagnitude<radius*radius;
            }
            bool Rest(int i,string label){
            if(Data.job.active){
                PromptText="Finish your active driving job before sleeping";
                if(use)restRoom=-1;
                return true;
            }
            bool confirm=restRoom==i&&Time.unscaledTime<restUntil;
            PromptText=confirm?"E   Confirm rest until 07:00   /   Deadlines still apply":"E   Rest until 07:00   /   "+label;
            if(use){
                if(!confirm){restRoom=i;restUntil=Time.unscaledTime+5;return true;}
                restRoom=-1;
                float hours=7-Data.hour;
                if(hours<=0)hours+=24;
                AdvanceClock(hours*GameBalance.DayLengthSeconds/24f);
                Y.Slept(hours);
                SaveProgress(false);
                UI.ShowToast("Rested until 07:00",2);
            }
            return true;
            }
            if(Y.tenant&&GameBalance.FlatDistance(at,Apartment+new Vector3(-3,0,1.6f))<1.9f)return Rest(7,"Apartment");
            if(Y.homeowner&&(Y.furniture&1)!=0&&GameBalance.FlatDistance(at,Residence+new Vector3(-3,0,1.6f))<1.9f)return Rest(6,"Home");
            if(WorldBuilder.rooms.TryGetValue("Riverside",out var inn)&&Near(inn,0,1,2.15f))
                return Rest(4,"River Inn");
            if(WorldBuilder.rooms.TryGetValue("House5",out var cottage)&&Near(cottage,0,1,2.15f))
                return Rest(5,"Guest cottage");
            if(WorldBuilder.motel){
                for(int i=0;i<4;i++){
                    if(!Near(WorldBuilder.motel,-8.1f+i*5.4f,0,2.08f))continue;
                    return Rest(i,"Room "+(i+1));
                }
            }
            restRoom=-1;
            if(WorldBuilder.rooms.TryGetValue("Warehouse",out var room)&&Near(room,5.5f,1,2.15f)){
                PromptText="E   Browse hauling jobs";
                if(use){OpenJobs();}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Hardware",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Buy workshop tools";
                if(use){OpenBusiness(3);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Apartments",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Review customer requests";
                if(use){OpenBusiness(2);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("HillsideHomes",out room)&&(Near(room,-4,1,2.15f)||Near(room,4,1,2.15f))){
                PromptText="E   Review customer repairs";
                if(use){OpenBusiness(2);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("AutoParts",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Browse vehicle parts";
                if(use){OpenBusiness(1);workshop=3;}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("SouthsideHomes",out room)&&(Near(room,-4,1,2.15f)||Near(room,4,1,2.15f))){
                PromptText="E   Manage your crew";
                if(use){OpenBusiness(4);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Marina",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Check waterfront jobs";
                if(use){OpenJobs();}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Sawmill",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Recruit mill workers";
                if(use){OpenBusiness(4);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Freight",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Check the daily freight route";
                if(use){UI.ShowToast(FreightOpen?FreightSite+"   /   $"+FreightPay+"   /   Load at West Works":"Delivery complete today",5);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Speedway",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Review race setup";
                if(use){OpenBusiness(1);workshop=6;}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("WestDepot",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Review the heavy yard offer";
                if(use){OpenBusiness(5);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("VillageMill",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Read the field guide";
                if(use){OpenHowToPlay();}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("VillageStore",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Browse tools and supplies";
                if(use){OpenBusiness(3);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("House1",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Browse local jobs";
                if(use){OpenJobs();}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("House2",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Check customer requests";
                if(use){OpenBusiness(2);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("House3",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Read the field guide";
                if(use){OpenHowToPlay();}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("House4",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Manage your crew";
                if(use){OpenBusiness(4);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Lookout",out var tower)&&tower){
                var local=tower.InverseTransformPoint(at);
                bool up=local.y>7.9f&&Mathf.Abs(local.x)<2.3f&&Mathf.Abs(local.z)<2.3f;
                if(up||Near(tower,-2,-1.1f,1.12f)){
                    PromptText=up?"E   Descend to the ranger station":"E   Climb to the lookout";
                    if(use)Player.Teleport(tower.TransformPoint(up?new Vector3(-1.26f,.12f,-1.1f):new Vector3(0,8.22f,0)),tower.eulerAngles.y+180);
                    return true;
                }
            }
            if(WorldBuilder.rooms.TryGetValue("Lookout",out room)&&Near(room,0f,1,1.77f)){
                PromptText="E   Check the daily freight route";
                if(use){UI.ShowToast(FreightOpen?FreightSite+"   /   $"+FreightPay+"   /   Load at West Works":"Delivery complete today",5);}
                return true;
            }
            if(WorldBuilder.rooms.TryGetValue("Grandstand",out room)&&Near(room,0f,1,2.15f)){
                PromptText="E   Review race setup";
                if(use){OpenBusiness(1);workshop=6;}
                return true;
            }
            if(Near(WorldBuilder.library,0,2.6f,2.2f)){
                PromptText="E   Read the field guide";
                if(use)OpenHowToPlay();
                return true;
            }
            if(Near(WorldBuilder.diner,0,3,2.35f)){
                PromptText="E   Browse local jobs at the diner register";
                if(use)OpenJobs();
                return true;
            }
            return false;
        }
        readonly float[] lanePosition=new float[6],laneSpeed=new float[6];
        Transform stranded,beacon;
        float assistTime;
        static readonly Vector3[] Calls={new Vector3(-88,.04f,-74),new Vector3(88,.04f,54),new Vector3(-36,.04f,96),new Vector3(170,.04f,-52)};
        Vector3 CallSite=>Calls[Y.day%Calls.Length];
        bool NearCall()=>Y.RoadCall&&!driving&&Player&&GameBalance.FlatDistance(Player.transform.position,CallSite)<3.5f;
        void Roadside(Transform root){
            assistTime=0;stranded=beacon=null;
            for(int i=0;i<traffic.Count;i++){
                lanePosition[i]=i*232f/traffic.Count;laneSpeed[i]=0;
                Loop(traffic[i],lanePosition[i],29);
            }
            if(!Y.RoadCall)return;
            stranded=YardFleet.Create(new ProjectCar{model=5,paint=0xb78842},root).transform;
            stranded.position=CallSite;
            beacon=Piece(stranded,new Vector3(0,2.05f,0),new Vector3(.48f,.13f,.2f),0xff8a18,true).transform;
            for(int j=0;j<3;j++)
                Piece(stranded,new Vector3(1.35f,.25f,-1.5f*j),new Vector3(.22f,.5f,.22f),0xf4661b);
        }
        bool HelpDriver(float dt){
            if(!NearCall()||!GameKeys.Held(KeyCode.E)){assistTime=0;return false;}
            assistTime+=dt;
            if(assistTime>=3&&Y.Assist(Data)){
                if(stranded)stranded.gameObject.SetActive(false);
                assistTime=0;SaveProgress(false);UI.ShowToast("Jump start complete   +$125",3);
            }
            return true;
        }
        bool TrafficObstacle(Transform vehicle,Vector3 point){
            Vector3 delta=vehicle.InverseTransformPoint(point);
            return delta.z>0&&delta.z<10&&Mathf.Abs(delta.x)<2.15f;
        }
        readonly List<Transform> deer=new List<Transform>();
        Vector3 DeerHome(int i)=>new Vector3(i%2==0?-96:96,0,-85+40*(i/2));
        void BuildWildlife(Transform root){
            for(int side=-1;side<=1;side+=2)
                for(int stripe=-5;stripe<=5;stripe++)
                    Piece(root,new Vector3(12*side,.055f,29*side+stripe*.86f),new Vector3(3,.015f,.4f),0xe4dfcd);
            for(int i=0;i<10;i++){
                var d=RigNode("Roe deer",root);
                deer.Add(d);
                d.position=DeerHome(i);
                int coat=i%2==0?0xa16538:0x825033;
                for(int j=0;j<4;j++){
                    var leg=RigNode("Leg",d);
                    leg.localPosition=new Vector3(j%2==0?.14f:-.14f,.74f,j<2?.36f:-.36f);
                    Piece(leg,Vector3.down*.35f,new Vector3(.09f,.7f,.11f),coat);
                    Piece(leg,Vector3.down*.69f,new Vector3(.1f,.1f,.14f),0x352923);
                }
                Piece(d,new Vector3(0,.84f,0),new Vector3(.4f,.39f,1.02f),coat);
                Piece(d,new Vector3(0,1.13f,.49f),new Vector3(.23f,.6f,.24f),coat).transform.localRotation=Quaternion.Euler(26,0,0);
                Piece(d,new Vector3(0,1.41f,.7f),new Vector3(.25f,.24f,.38f),coat);
                Piece(d,new Vector3(0,1.36f,.91f),new Vector3(.16f,.11f,.09f),0x291f19);
                Piece(d,new Vector3(0,.96f,-.54f),new Vector3(.15f,.18f,.09f),0xffedcf);
                for(int s=-1;s<=1;s+=2){
                    Piece(d,new Vector3(s*.13f,1.6f,.61f),new Vector3(.09f,.22f,.07f),coat).transform.localRotation=Quaternion.Euler(0,0,-30*s);
                    Piece(d,new Vector3(s*.126f,1.45f,.79f),Vector3.one*.046f,0x231c16);
                }
            }
            MoveWildlife(0);
        }
        void MoveWildlife(float dt){
            Vector3 threat=Player?Player.transform.position:Vector3.zero;
            for(int i=0;i<deer.Count;i++){
                var d=deer[i];var p=d.position;p.y=0;
                var away=p-threat;away.y=0;
                if(Car&&HasVehicle){
                    var delta=p-Car.transform.position;delta.y=0;
                    if(delta.sqrMagnitude<away.sqrMagnitude)away=delta;
                }
                bool flee=away.sqrMagnitude<324;
                float t=Time.time*.12f+i*5;
                var home=DeerHome(i);
                var goal=flee?p+away.normalized*8:home+new Vector3(12*Mathf.Sin(t),0,6*Mathf.Cos(t));
                goal=home+Vector3.ClampMagnitude(goal-home,24);
                var next=Vector3.MoveTowards(p,goal,dt*(flee?8:1.6f));
                bool moving=(next-p).sqrMagnitude>.0000001f;
                if(moving)d.rotation=Quaternion.LookRotation(next-p);
                next.y=WorldBuilder.Grade(next.x,next.z);
                d.position=next;
                float swing=moving?(flee?42:18)*Mathf.Sin(Time.time*(flee?16:6)+i):0;
                for(int j=0;j<4;j++)d.GetChild(j).localRotation=Quaternion.Euler(j==0||j==3?swing:-swing,0,0);
            }
        }
        bool YieldToWalker(Transform vehicle){
            foreach(var walker in people)if(TrafficObstacle(vehicle,walker.position))return true;
            return false;
        }
        void MoveTraffic(float dt){
            if(beacon)beacon.gameObject.SetActive(Mathf.Repeat(Time.time,.9f)<.45f);
            for(int i=0;i<traffic.Count;i++){
                var a=traffic[i];
                float gap=Mathf.Repeat(lanePosition[(i+1)%traffic.Count]-lanePosition[i],232);
                bool stop=gap<8||YieldToWalker(a)||Player&&TrafficObstacle(a,Player.transform.position)||Car&&HasVehicle&&TrafficObstacle(a,Car.transform.position);
                float speed=stop?0:Y.snow>.2f?3:Y.rain?4.6f:7;
                laneSpeed[i]=Mathf.MoveTowards(laneSpeed[i],speed,dt*(stop?9:2.7f));
                lanePosition[i]=Mathf.Repeat(lanePosition[i]+laneSpeed[i]*dt,232);
                Loop(a,lanePosition[i],29);
            }
        }
        bool TownInput(){
            if(GameKeys.Down(KeyCode.E)&&InteriorAction(true))return true;
            AudioSetup();if(!yardObjects||builtDay!=Y.day)RefreshTown();
            MoveWildlife(Time.deltaTime);
            for(int i=0;i<people.Count;i++){
                var p=people[i];
                if(i<2){
                    int side=i==0?1:-1;
                    float distance=Mathf.Repeat(Time.time*1.35f+i*9,26);
                    p.position=new Vector3(side*12,.06f,side*(22+Mathf.PingPong(distance,13)));
                    p.forward=Vector3.forward*side*(distance<13?1:-1);
                }else Loop(p,Time.time*1.35f+i*28,35.4f);
                for(int j=2;j<6;j++){
                    bool leg=j<4;float angle=(j%2==0?1:-1)*(leg?25:-21)*Mathf.Sin(Time.time*8+i);
                    var limb=p.GetChild(j);limb.localRotation=Quaternion.Euler(angle,0,0);
                    limb.localPosition=new Vector3(limb.localPosition.x,leg?.72f:1.29f,0)+limb.localRotation*Vector3.down*(leg?.36f:.29f);
                }
            }
            MoveTraffic(Time.deltaTime);
            if(shower){
                shower.position=camComponent.transform.position;
                foreach(Transform drop in shower){var p=drop.localPosition;p.y-=Time.deltaTime*(Y.Snowing?1.8f:12);if(p.y< -5)p.y+=11;drop.localPosition=p;}
            }
            CrawlTick();
            TrackShipment();
            if(FreightInput()||SiteInput())return true;
            int k=Place();
            if(!driving&&GameKeys.Down(KeyCode.G)){
                int bay=k>=0&&k<10?k:GameBalance.FlatDistance(Player.transform.position,GameBalance.BayZoneCenter)<=GameBalance.BayZoneRadius?Y.garage.FindIndex(c=>c!=Y.Active):-1;
                if(bay>=0){OpenBusiness(1);selection=bay;enterFromYard=true;}
                else UI.ShowToast("Stand by a parked project or return it to Bay 01 first.",3);
                return true;
            }
            if(k==-1)return false;
            if(k<10&&GameKeys.Down(KeyCode.F)){Dispatch(Y.garage[k],true);return true;}
            if(!GameKeys.Down(KeyCode.E))return false;
            if(k==21){Y.hydrant=false;Data.money+=50;Y.Check(Data);RefreshTown();SaveProgress(false);UI.ShowToast("Leak fixed   +$50",2);return true;}
            if(k>=10){OpenBusiness(StopPages[k-10]);workshop=1;return true;}
            OpenBusiness(1);selection=k;workshop=0;return true;
        }
    }
}




