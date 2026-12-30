using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
public sealed partial class GameManager {
    Rigidbody trailerBody;
    public bool Towing=>trailerBody!=null;
    ProjectCar payload;
    Transform cargo;
    int loadIndex;
    readonly Transform[] trailerWheels=new Transform[4];
    readonly float[] wheelTravel=new float[4],spinAngle=new float[4];
    int contactCount;
    readonly Transform[] trailerTires=new Transform[4];
    static V MachineStall(int i)=>new V(-155+i*6,.04f,23);
    static V Depot=>new V(-144,0,22);
    void YardOffer(ref float y){
        Row(ref y,"West Works   /   Heavy yard",Y.heavyYard?Y.MachineCount+" parked  /  2 spaces. J hitch, L load here.":"Separate shop and two bays west of town.",Y.heavyYard?"Owned":"Buy $3500",BuyYard,!Y.heavyYard&&Data.money>=3500);
    }
    void BuyYard(){
        if(Y.heavyYard||!Y.Pay(Data,3500))return;
        // The sales desk is replaced by the vehicle lift on purchase.
        if(!driving&&Player&&WorldBuilder.rooms.TryGetValue("WestDepot",out var office)&&office){
            var local=office.InverseTransformPoint(Player.transform.position);
            if(Mathf.Abs(local.x)<16&&Mathf.Abs(local.z)<6)Player.Teleport(new V(-144,.13f,30),0);
        }
        Y.heavyYard=true;Y.message="West Works opened. Follow the west road and turn north at the orange gate.";RefreshTown();
    }
    void BuildDepot(Transform root){
        Piece(root,new V(-144,.012f,25),new V(34,.025f,39),0x655e54);
        if(Y.heavyYard)Sign(new V(-149,0,7),"L   /   LOAD");
        else Plaque(root,new V(-144,6.57f,33.3f),0,14,.83f,"WEST WORKS    /    HEAVY YARD    /    $3500    /    B");
        if(!Y.heavyYard&&!WorldBuilder.CountyBuilding("WestDepot",root,new V(-144,0,39),Quaternion.identity)){
        var shed=Piece(root,new V(-144,3.6f,39),new V(31,7.2f,11),0x363e43);
        shed.AddComponent<BoxCollider>();
        Piece(root,new V(-144,7.25f,39),new V(32,.24f,12),0xc3511c);
        for(int i=-15;i<=15;i++)Piece(root,new V(-144+i,3.6f,33.43f),new V(.08f,7,.16f),0x626563);
        for(int i=-1;i<=1;i++){
            float x=-144+i*10;
            for(int k=0;k<14;k++)Piece(root,new V(x,.2f+k*.4f,33.24f),new V(7,.382f,.2f),k==9?0x749da9:0x898780);
            Piece(root,new V(x,5.95f,33.05f),new V(7.3f,.35f,.36f),0xf48b29);
            Piece(root,new V(x,6.46f,32.98f),new V(3,.13f,.26f),0xfff5dc,true);
        }
        }
        for(int i=0;i<4;i++)Piece(root,new V(-157+6*i,.03f,28),new V(.1f,.02f,9),0xf9b533);
        foreach(int s in new[]{-1,1}){
            Piece(root,new V(-144+s*6,2,6),new V(.36f,4,.36f),0xf08524);
            for(int j=0;j<6;j++)Piece(root,new V(-144+s*6,.3f+j*.5f,6),new V(.38f,.19f,.38f),0x25272b);
            Piece(root,new V(-144+s*11,1,6),new V(10,2,.18f),0x424751);
            Piece(root,new V(-144+s*16,1,25),new V(.18f,2,38),0x424751);
        }
        if(!Y.heavyYard)Piece(root,new V(-144.84f,1,6),new V(10.32f,.22f,.23f),0xe45128);
    }
    void StoreTrailer(){
        if(trailerBody){trailerBody.gameObject.SetActive(false);Destroy(trailerBody.gameObject);}
        ClearDeck();trailerBody=null;payload=null;cargo=null;builtDay=-1;
    }
    void SnapHook(){
        AudioSetup();if(hitchSnap){shopAudio.pitch=1;shopAudio.PlayOneShot(hitchSnap,.47f);}
    }
    bool TowTruck=>Y.Active==null?Data.vehicleIndex==1:System.Text.RegularExpressions.Regex.IsMatch(Y.Active.Name,"Truck|Pickup|Semi|Hauler|Carrier|Flatbed|Logger");
    class TowSpec {
        public string title,author,source,kind;
        public float pin,half,width,axle,spacing,track,deck;
    }
    static readonly string[] TowColors={"Original","Cherry","Cobalt","Gold","Forest","Graphite","Ivory"};
    static readonly int[] TowPaint={0xffffff,0xe64b3a,0x438cec,0xf9b737,0x409865,0x515966,0xf3efdb};
    readonly System.Collections.Generic.List<Mesh> towMeshes=new System.Collections.Generic.List<Mesh>();
    readonly System.Collections.Generic.List<Material> towMaterials=new System.Collections.Generic.List<Material>();
    readonly System.Collections.Generic.List<Texture2D> towTextures=new System.Collections.Generic.List<Texture2D>();
    static TowSpec ReadTow(int i){
        var data=Resources.Load<TextAsset>("Haul"+i);
        if(!data)return null;
        using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes)))
            return JsonUtility.FromJson<TowSpec>(r.ReadString());
    }
    static string[] DeckNames(){
        var names=new System.Collections.Generic.List<string>{"Timber lowboy","Circuit transporter","Quarry flatbed"};
        for(int i=0;i<16;i++){var d=ReadTow(i);if(d==null)break;names.Add(d.title);}
        return names.ToArray();
    }
    string[] trailerNames;
    string[] TrailerNames=>trailerNames??(trailerNames=DeckNames());
    TowSpec attached;
    int wheelCount;
    int Finish(bool rims){
        int bits=rims?Y.towRims:Y.towPaint;
        return ((bits>>(DeckStyle*3))&7)%TowPaint.Length;
    }
    void Refinish(bool rims){
        if(Towing)return;
        int shift=DeckStyle*3, value=((Finish(rims)+1)%TowPaint.Length)<<shift;
        if(rims)Y.towRims=(Y.towRims&~(7<<shift))|value;
        else Y.towPaint=(Y.towPaint&~(7<<shift))|value;
    }
    void MountImported(Transform t){
        var asset=Resources.Load<TextAsset>("Haul"+(DeckStyle-3));
        var mats=new System.Collections.Generic.Dictionary<int,Material>();
        using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(asset.bytes))){
            r.ReadString();
            while(r.BaseStream.Position<r.BaseStream.Length){
                int n=r.ReadInt32(),count=r.ReadInt32(),slot=r.ReadInt32(),rgb=r.ReadInt32();
                var vertices=new V[n];var uv=new Vector2[n];var indices=new int[count];
                for(int k=0;k<n;k++){
                    vertices[k]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());
                }
                for(int k=0;k<count;k++)indices[k]=r.ReadInt32();
                int size=r.ReadInt32();
                if(!mats.TryGetValue(slot,out var mat)){
                    mat=new Material(Resources.Load<Shader>("Shaders/TowFinish"));
                    mat.color=YardFleet.Tint(Finish(false)==0?rgb:TowPaint[Finish(false)]);
                    if(size>0){
                        var tex=new Texture2D(2,2);
                        tex.LoadImage(r.ReadBytes(size),true);
                        towTextures.Add(tex);mat.mainTexture=tex;
                    }
                    mats.Add(slot,mat);towMaterials.Add(mat);
                }
                var mesh=new Mesh{vertices=vertices,uv=uv,triangles=indices};
                mesh.RecalculateNormals();mesh.RecalculateBounds();towMeshes.Add(mesh);
                var part=new GameObject("Coachwork");part.transform.SetParent(t,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }
        // The imported static wheels are replaced by suspended hubs on a common frame.
        foreach(int sign in new[]{-1,1}){
            float x=sign*attached.track*.74f;
            Piece(t,new V(x,-.065f,0),new V(.096f,.15f,attached.half*1.95f),0x363b40);
            if(attached.kind=="equipment")
                Piece(t,new V(x,-.13f,-attached.half+.05f),new V(.09f,.48f,.085f),0x414448);
        }
        for(int j=0;j<(attached.spacing==0?1:2);j++){
            float z=attached.axle-j*attached.spacing;
            Piece(t,new V(0,-.21f,z),new V(attached.track*2,.09f,.1f),0x35383d);
            foreach(int sign in new[]{-1,1})
                Piece(t,new V(sign*attached.track*.74f,-.165f,z),new V(.115f,.13f,.72f),0x25272b);
        }
        Piece(t,new V(0,0,-attached.half+.09f),new V(attached.width*1.85f,.14f,.16f),0x323538);
        float gap=attached.pin-attached.half;
        Piece(t,V.forward*(attached.half+gap*.5f),new V(.15f,.13f,gap+.18f),0x47484b);
        foreach(int side in new[]{-1,1}){
            Piece(t,new V(side*attached.width*.76f,0,-attached.half),new V(.24f,.1f,.06f),0xee3018,true);
        }
    }
    void ClearDeck(){
        foreach(var m in towMeshes)Destroy(m);
        foreach(var m in towMaterials)Destroy(m);
        foreach(var m in towTextures)Destroy(m);
        towMeshes.Clear();towMaterials.Clear();towTextures.Clear();attached=null;
    }

    int DeckStyle=>Mathf.Clamp(Y.trailerStyle,0,TrailerNames.Length-1);
    void BuildDeck(Transform t,int style,int paint){
        const int dark=0x252b31,metal=0x939da4;
        void Bar(V a,V b,float width,float height,int color){
            Piece(t,(a+b)*.5f,new V(width,height,(b-a).magnitude),color).transform.localRotation=Quaternion.LookRotation(b-a);
        }
        for(int i=0;i<13;i++){
            int tint=style==0?(i%3==0?0x916442:0xaa7d57):style==1?(Mathf.Abs(i-6)<3?dark:metal):(i%2==0?0x484d50:0x515659);
            Piece(t,new V((i-6)*.18f,.115f,0),new V(.174f,.07f,7.1f),tint);
        }
        for(int j=-3;j<=3;j++)Piece(t,new V(0,-.085f,j),new V(2.38f,.11f,.11f),dark);
        Piece(t,new V(0,.02f,3.54f),new V(2.48f,.19f,.13f),paint);
        Piece(t,new V(0,.12f,3.94f),new V(.96f,.28f,.48f),dark);
        Piece(t,new V(0,.28f,3.94f),new V(1,.055f,.51f),metal);
        Piece(t,new V(0,.14f,4.19f),new V(.17f,.09f,.025f),metal);
        Piece(t,new V(0,.13f,4.9f),new V(.075f,.06f,.24f),paint);
        foreach(int s in new[]{-1,1}){
            float x=1.41f*s;
            Bar(new V(x,.005f,-1.78f),new V(x,.32f,-1.34f),.34f,.055f,paint);
            Bar(new V(x,.32f,-1.34f),new V(x,.32f,.21f),.34f,.055f,paint);
            Bar(new V(x,.32f,.21f),new V(x,.005f,.65f),.34f,.055f,paint);
            Piece(t,new V(x,-.14f,-1.78f),new V(.34f,.32f,.035f),dark);
            Piece(t,new V(x,-.23f,-1.802f),new V(.28f,.038f,.012f),paint);
            foreach(float z in new[]{-3.34f,-1.94f,.84f,2.1f,3.34f}){
                Piece(t,new V(s*1.23f,.109f,z),new V(.135f,.085f,.16f),metal);
                Piece(t,new V(s*1.306f,.11f,z),new V(.018f,.05f,.085f),dark);
            }
            Piece(t,new V(s*1.13f,0,-3.66f),new V(.14f,.12f,.065f),0xff8e20,true);
            if(style==0){
                // Pair of open ladder ramps secured behind the tail beam.
                for(int k=-1;k<=1;k+=2)
                    Bar(new V(s*.79f+k*.26f,.05f,-3.69f),new V(s*.79f+k*.26f,1.41f,-3.85f),.08f,.09f,dark);
                for(int j=0;j<7;j++)Piece(t,new V(s*.79f,.19f+j*.19f,-3.707f-j*.022f),new V(.52f,.07f,.065f),metal);
            }else if(style==1){
                for(int j=0;j<22;j++)Piece(t,new V(s*.78f,.151f,-3.36f+j*.32f),new V(.4f,.006f,.088f),dark);
                Piece(t,new V(s*1.11f,.164f,0),new V(.05f,.035f,7),paint);
            }else{
                foreach(float z in new[]{-3.4f,-2.16f,1.12f,2.24f,3.4f})
                    Piece(t,new V(s*1.245f,.25f,z),new V(.09f,.5f,.12f),dark);
                Piece(t,new V(s*1.245f,.47f,0),new V(.09f,.095f,7),paint);
                Piece(t,new V(s*1.245f,.29f,0),new V(.065f,.065f,7),metal);
            }
        }
    }
    void Hitch(){
        if(Y.rollbackCargo!=0){UI.ShowToast("Unload the rollback first.",2);return;}
        if(!TowTruck||!Y.trailer){UI.ShowToast("Drive a truck and buy the $800 trailer in Business.",3);return;}
        if(Car.Body.velocity.magnitude>.55f){UI.ShowToast("Stop to use the hitch.",2);return;}
        if(trailerBody){StoreTrailer();SnapHook();UI.ShowToast("Flatbed stowed. Cargo returned to the yard.",3);return;}
        var deck=DeckStyle>=3?ReadTow(DeckStyle-3):null;
        float length=deck?.pin??5f,half=deck?.half??3.61f,width=deck?.width??1.27f;
        var pin=new V(0,.62f,-Spec.length*.5f-.25f);
        var t=new GameObject(TrailerNames[DeckStyle]).transform;
        t.SetParent(transform,false);
        t.SetPositionAndRotation(Car.transform.TransformPoint(pin)-Car.transform.rotation*new V(0,0,length),Car.transform.rotation);
        if(Physics.CheckBox(t.position+V.up*.48f,new V(width+.05f,.6f,half),t.rotation,~0,QueryTriggerInteraction.Ignore)){
            Destroy(t.gameObject);UI.ShowToast("Find more clear road behind the truck.",3);return;
        }
        trailerBody=t.gameObject.AddComponent<Rigidbody>();t.gameObject.layer=GameBalance.CarLayer;
        const int steel=0x33383d;
        int rail=DeckStyle==0?0xd56520:DeckStyle==1?0x1866ae:0xe9a820;
        attached=deck;
        if(deck!=null)MountImported(t);else BuildDeck(t,DeckStyle,rail);
        int n=0;
        foreach(int s in new[]{-1,1}){
            if(deck==null){
            Piece(t,new V(s*1.2f,0,0),new V(.13f,.21f,7.25f),rail);
            Piece(t,new V(s*.54f,0,4.24f),new V(.13f,.15f,1.92f),steel).transform.localRotation=Quaternion.Euler(0,-s*35,0);
            
            Piece(t,new V(s*.94f,0,-3.66f),new V(.4f,.12f,.06f),0xff2e19,true);
            for(int j=-4;j<=4;j++)Piece(t,new V(s*1.269f,0,j*.8f),new V(.012f,.065f,.32f),j%2==0?0xfff1cf:0xae251a);
            }
            for(int j=0;j<(deck!=null&&deck.spacing==0?1:2);j++){
                var axle=new GameObject("Leaf spring").transform;axle.SetParent(t,false);
                axle.localPosition=new V((deck?.track??1.39f)*s,-.134f,(deck?.axle??-.12f)-j*(deck?.spacing??.89f));
                spinAngle[n]=0;trailerWheels[n]=axle;wheelTravel[n]=.12f;
                var holder=trailerTires[n++]=new GameObject("Steel wheel").transform;holder.SetParent(t,false);
                void Disc(float radius,float depth,float x,int color){
                    var d=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    var col=d.GetComponent<Collider>();col.enabled=false;Destroy(col);
                    d.transform.SetParent(holder,false);d.transform.localRotation=Quaternion.Euler(0,0,90);
                    d.transform.localPosition=V.right*s*x;d.transform.localScale=new V(radius*2,depth*.5f,radius*2);
                    d.GetComponent<Renderer>().sharedMaterial=Mat.Lit(YardFleet.Tint(color));
                }
                Disc(.37f,.26f,0,0x191b1e);Disc(.225f,.025f,.135f,Finish(true)==0?0xb6b6af:TowPaint[Finish(true)]);Disc(.152f,.02f,.15f,steel);Disc(.074f,.04f,.17f,0xaaaaaa);
                for(int k=0;k<6;k++)Piece(holder,new V(s*.17f,.11f*Mathf.Sin(k*1.047f),.11f*Mathf.Cos(k*1.047f)),V.one*.03f,0xcccccc);
            }
        }
        wheelCount=n;DrawTrailerWheels();
        Piece(t,new V(0,0,length-.01f),new V(.17f,.17f,.56f),steel);
        if(deck==null)Piece(t,new V(0,0,-3.57f),new V(2.49f,.21f,.15f),steel);
        var box=t.gameObject.AddComponent<BoxCollider>();box.size=new V(width*2,.25f,half*2);
        trailerBody.mass=680;trailerBody.interpolation=RigidbodyInterpolation.Interpolate;
        trailerBody.centerOfMass=new V(0,-.14f,-.23f);
        var joint=t.gameObject.AddComponent<ConfigurableJoint>();joint.connectedBody=Car.Body;
        joint.autoConfigureConnectedAnchor=false;joint.anchor=V.forward*length;joint.connectedAnchor=pin;
        joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
        joint.angularZMotion=joint.angularYMotion=ConfigurableJointMotion.Limited;
        joint.angularYLimit=new SoftJointLimit{limit=78};joint.angularZLimit=new SoftJointLimit{limit=12};
        joint.projectionMode=JointProjectionMode.PositionAndRotation;joint.projectionDistance=.08f;
        SnapHook();UI.ShowToast(TrailerNames[DeckStyle]+(deck?.kind=="cars"?" / L near home loads cars. J stows.":" / L at West Works loads cargo. J stows."),4);
    }
    // Shared contract for the day. Payment and day marker persist together.
    bool FreightOpen=>Y.lastFreightDay!=Y.day+1;
    V FreightGate=>Y.day%2==0?new V(-187,0,87):new V(-127,0,-107);
    string FreightSite=>Y.day%2==0?"Freight depot":"Race shop";
    int FreightPay=>Y.day%2==0?425:625;
    void FreightMarker(Transform root){
        if(payload==null||!FreightOpen)return;
        Sign(FreightGate,"L   /   DELIVER   +$"+FreightPay);
        foreach(int side in new[]{-1,1}){
            Piece(root,FreightGate+V.right*side*6+V.up*.052f,new V(.14f,.03f,15),0x35fca1,true);
            Piece(root,FreightGate+V.forward*side*7.5f+V.up*.052f,new V(12,.03f,.14f),0x35fca1,true);
        }
    }
    bool DeliverFreight(){
        if(payload==null||!trailerBody||!FreightOpen||GameBalance.FlatDistance(Car.transform.position,FreightGate)>8)return false;
        if(Car.Body.velocity.magnitude>.55f||trailerBody.velocity.magnitude>.65f){UI.ShowToast("Stop the rig before unloading.",2);return true;}
        if(payload.uid!=-500&&payload.Type.c&&!Y.LicensedHaul){UI.ShowToast("Renew equipment permit in Business.",4);return true;}
        Y.lastFreightDay=Y.day+1;Data.money+=FreightPay;
        ReleaseCargo();RefreshTown();SnapHook();SaveProgress(false);
        UI.ShowToast(FreightSite+" delivery +$"+FreightPay+". Cargo delivered.",5);return true;
    }
    void ReleaseCargo(){
        Destroy(cargo.gameObject);cargo=null;payload=null;trailerBody.mass=680;
        trailerBody.centerOfMass=new V(0,-.14f,-.23f);
    }
    void LoadMachine(){
        if(DeliverFreight())return;
        bool cars=attached?.kind=="cars";
        bool near=cars?GameBalance.FlatDistance(Car.transform.position,RoadStall(0))<30:Y.heavyYard&&GameBalance.FlatDistance(Car.transform.position,Depot)<=16;
        if(!trailerBody||!near||Car.Body.velocity.magnitude>.55f||trailerBody.velocity.magnitude>.65f){
            if(cars){UI.ShowToast("Stop near the home garage with your trailer.",3);return;}
            UI.ShowToast("Stop with a trailer inside West Works to load or unload.",3);return;}
        if(payload!=null){
            ReleaseCargo();UI.ShowToast("Cargo unloaded.",2);
        }else{
            if(attached?.kind=="scrap"){
                payload=new ProjectCar{uid=-500};
                cargo=new GameObject("Scrap shipment").transform;cargo.SetParent(trailerBody.transform,false);
                for(int k=0;k<24;k++)Piece(cargo,new V((k%3-1)*.43f,.255f+.17f*(k/6),((k/3)%2-.5f)*1.16f),new V(.4f,.17f,1.12f),k%2==0?0x874c31:0x49575c).transform.localRotation=Quaternion.Euler(0,k%3*3,0);
                for(int k=0;k<7;k++){
                    var beam=Piece(cargo,new V((k%3-1)*.35f,.90f+.063f*k,(k%2-.5f)*.32f),new V(.19f,.103f,1.64f),k%2==0?0x9e5131:0x949b9e);
                    beam.transform.localRotation=Quaternion.Euler(k%2==0?7:-8,k*9-24,k*14);
                }
                trailerBody.mass=1080;UI.ShowToast("Scrap loaded. L to unload or M for delivery.",4);
            }else{
            if(!cars&&!Y.LicensedHaul){UI.ShowToast("Buy a daily transport permit in Business.",4);return;}
            var list=Y.garage.FindAll(c=>c.Type.c!=cars&&!c.Incomplete&&c!=Y.Active&&(!cars||(!c.Job&&VehicleCatalog.Get(YardFleet.Class(c)).length<5.6f)));
            if(list.Count==0){UI.ShowToast(cars?"No other assembled car under 5.6 m at home.":"No assembled equipment available.",3);return;}
            payload=list[loadIndex++%list.Count];cargo=YardFleet.Create(payload,trailerBody.transform).transform;
            cargo.localPosition=V.up*(attached?.deck??.16f);trailerBody.mass=1780;UI.ShowToast(FreightOpen?"Deliver to "+FreightSite+" for $"+FreightPay+". M map / L unload.":payload.Name+" secured. L to unload.",5);
            }
        }
        trailerBody.centerOfMass=new V(0,payload==null?-.14f:.28f,-.23f);
        SnapHook();RefreshTown();
    }
    void FixedUpdate(){
        if(rope&&rope.enabled)WinchStep(GameKeys.Held(KeyCode.H));
        else if(Data!=null&&Y!=null&&Y.winchHeat>0)Y.WinchDuty(Time.fixedDeltaTime,0);
        if(!trailerBody)return;
        if(!Car||!Car.Body||V.Distance(Car.transform.position,trailerBody.position)>13){StoreTrailer();return;}
        contactCount=0;
        for(int i=0;i<wheelCount;i++){
            var a=trailerWheels[i];V up=a.up;
            if(!Physics.Raycast(a.position+up*.16f,-up,out var hit,.79f,~(1<<GameBalance.CarLayer),QueryTriggerInteraction.Ignore)){
                wheelTravel[i]=.26f;continue;
            }
            contactCount++;
            wheelTravel[i]=Mathf.Clamp(hit.distance-.53f,-.1f,.26f);
            V v=trailerBody.GetPointVelocity(hit.point);
            V forward=V.ProjectOnPlane(a.forward,hit.normal).normalized;
            V right=V.Cross(hit.normal,forward);
            float speed=V.Dot(v,forward);
            float spring=Mathf.Clamp(((.18f-wheelTravel[i])*48000f-V.Dot(v,hit.normal)*4300f)*(4f/wheelCount),0,16000);
            float side=Mathf.Clamp(-V.Dot(v,right)*4400,-spring*.85f,spring*.85f);
            float roll=Mathf.Clamp(-speed*(!driving||GameKeys.Held(KeyCode.Space)?3300:6),-spring*.7f,spring*.7f);
            trailerBody.AddForceAtPosition(hit.normal*spring+right*side+forward*roll,hit.point);
            spinAngle[i]+=speed*Time.fixedDeltaTime*Mathf.Rad2Deg/.37f;
        }
    }
    void DrawTrailerWheels(){
        if(!trailerBody)return;
        for(int i=0;i<wheelCount;i++){
            var a=trailerWheels[i];
            trailerTires[i].SetPositionAndRotation(a.position-a.up*wheelTravel[i],a.rotation*Quaternion.Euler(spinAngle[i],0,0));
        }
    }
}
}
