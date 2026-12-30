using UnityEngine;
namespace JunkyardGarage
{
    public sealed class YardFleet : MonoBehaviour
    {
        static Material finish,glass;
        public Transform[] wheels;
        public Transform tippingBed,tailgate;
        public GameObject interior;
        ProjectCar source;
        MaterialPropertyBlock mudBlock;
        Renderer[] mudSurfaces;
        float displayedMud;
        public void Splash(float amount){
            source.mud=Mathf.Clamp01(source.mud+amount);
            source.clean=false;
            if(displayedMud==0||source.mud-displayedMud>=.01f||source.mud==1&&displayedMud<1)ApplyMud();
        }
        public void ApplyMud(){
            displayedMud=source.mud;
            if(displayedMud==0&&mudBlock==null)return;
            if(mudBlock==null) mudBlock=new MaterialPropertyBlock();
            if(mudSurfaces==null) mudSurfaces=GetComponentsInChildren<Renderer>(true);
            foreach(var skin in mudSurfaces){
                if(!skin||skin.sharedMaterial!=finish||(interior&&skin.transform.IsChildOf(interior.transform)))continue;
                skin.GetPropertyBlock(mudBlock);
                mudBlock.SetFloat("_BodyMud",displayedMud);
                skin.SetPropertyBlock(mudBlock);
            }
        }
        public HydraulicRig hydraulics;
        public bool ImportedBody{get;private set;}
        Transform[] tandem,steerPair;
        sealed class ContactPatch {
            public Mesh mesh;
            public Vector3[] original,points;
            public float radius,compression;
        }
        readonly ContactPatch[] patches=new ContactPatch[4];
        public void FlexTire(int index,Vector3 ground,float force,float dt){
            var wheel=wheels[index];var patch=patches[index];
            if(patch==null){
                var mesh=wheel.GetComponent<MeshFilter>().sharedMesh;
                if(!mesh||!mesh.isReadable)return;
                patch=patches[index]=new ContactPatch{mesh=mesh,original=mesh.vertices,points=mesh.vertices,radius=mesh.bounds.extents.y};
            }
            var axis=wheel.InverseTransformDirection(ground.normalized);
            if(force<=0&&patch.compression==0)return;
            float edge=0;
            for(int j=0;j<patch.original.Length;j++)edge=Mathf.Max(edge,-Vector3.Dot(patch.original[j],axis));
            float target=Mathf.Clamp(force*.000006f,0,edge*.14f);
            if(target==0&&patch.compression==0)return;
            patch.compression=Mathf.MoveTowards(patch.compression,target,.65f*dt);
            var up=wheel.InverseTransformDirection(ground.normalized);
            for(int j=0;j<patch.original.Length;j++){
                var p=patch.original[j];
                float bottom=-Vector3.Dot(p,up);
                float lift=Mathf.Max(0,bottom-edge+patch.compression);
                float bulge=Mathf.InverseLerp(.55f*patch.radius,patch.radius,bottom)*patch.compression;
                if(patch.compression>0){
                    p+=up*lift;p.x+=Mathf.Clamp(p.x*9,-1,1)*bulge*.33f;
                }
                patch.points[j]=p;
            }
            patch.mesh.vertices=patch.points;patch.mesh.RecalculateBounds();
            wheel.localPosition-=Vector3.up*patch.compression*wheel.localScale.y;
        }
        Mesh shell;
        Vector3[] originalShell,restShell,flexShell,velocityShell;
        float relax;
        void RestShape(){
            if(!shell){
                shell=GetComponent<MeshFilter>().sharedMesh;
                if(!shell||!shell.isReadable)return;
                originalShell=shell.vertices;
                restShell=(Vector3[])originalShell.Clone();
            }
            for(int i=0;i<originalShell.Length;i++){
                var p=originalShell[i];var offset=Vector3.zero;
                foreach(var d in source.dents){
                    float falloff=Mathf.Clamp01(1-(p-d.center).sqrMagnitude/(d.radius*d.radius+.00001f));
                    offset+=d.push*(falloff*falloff);
                }
                restShell[i]=p+Vector3.ClampMagnitude(offset,.55f);
            }
        }
        void ApplyShape(Vector3[] points){
            shell.vertices=points;shell.RecalculateBounds();shell.RecalculateNormals();
        }
        public void Crush(Vector3 contact,Vector3 normal,float speed){
            if(speed<3||source==null||normal.sqrMagnitude<.01f)return;
            float depth=Mathf.Clamp((speed-2)*.022f,.02f,.38f);
            source.RecordDent(contact,normal.normalized*depth,.76f+depth*2);
            RestShape();if(originalShell==null)return;
            if(flexShell==null){flexShell=shell.vertices;velocityShell=new Vector3[flexShell.Length];}
            for(int i=0;i<flexShell.Length;i++)velocityShell[i]+=(restShell[i]-flexShell[i])*32;
            relax=.65f;
        }
        public void Flex(float dt){
            if(relax<=0)return;
            dt=Mathf.Clamp(dt,0,.033f);relax-=dt;
            if(relax<=0){ApplyShape(restShell);flexShell=velocityShell=null;return;}
            for(int i=0;i<flexShell.Length;i++){
                velocityShell[i]+=((restShell[i]-flexShell[i])*420-velocityShell[i]*23)*dt;
                flexShell[i]+=velocityShell[i]*dt;
            }
            ApplyShape(flexShell);
        }
        void LateUpdate(){
            Flex(Time.deltaTime);
            if(tandem==null)return;
            for(int i=0;i<2;i++){
                var original=wheels[i+2];
                if(steerPair!=null){
                    steerPair[i].gameObject.SetActive(wheels[i].gameObject.activeSelf);
                    steerPair[i].localRotation=wheels[i].localRotation;
                    steerPair[i].localScale=wheels[i].localScale;
                }
                tandem[i].gameObject.SetActive(original.gameObject.activeSelf);
                tandem[i].localRotation=original.localRotation;
                tandem[i].localScale=original.localScale;
            }
        }
        public float axleShift;
        public float wheelDrop;
        public readonly Vector3[] offsets=new Vector3[4];
        public void View(bool inside){
            GetComponent<Renderer>().enabled=!inside;
            for(int i=0;i<wheels.Length;i++)wheels[i].gameObject.SetActive(!inside&&!source.Off(i));
            if(interior)interior.SetActive(inside);
        }
        public static Color Tint(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        public static int Class(ProjectCar c)=>c.Type.m?2:c.Type.c||System.Text.RegularExpressions.Regex.IsMatch(c.Name,"Truck|Semi|Carrier|Hauler|Sweeper|Logger|Flatbed|Camper|Delivery Van")?1:0;
        public static bool Supports(ProjectCar c,int category,int option){
            return category<14||category>16||c.Name.Contains("Pickup")||c.Name.Contains("Flatbed");
        }
        public static void WorkMesh(GameObject obj,Mesh mesh){
            
            Attach(obj,mesh);
        }
        internal static void Attach(GameObject obj,Mesh mesh){
            EnsureMaterials();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            if(mesh.subMeshCount==2)renderer.sharedMaterials=new[]{finish,glass};
            else renderer.sharedMaterial=finish;
        }
        public static YardFleet Create(ProjectCar c,Transform parent,VehicleSpec spec=null,System.Collections.Generic.Dictionary<int,Mesh> parts=null)
        {
            EnsureMaterials();
            bool playable=spec!=null;
            if(spec==null)spec=VehicleCatalog.Get(Class(c));
            var obj=new GameObject(c.Name);
            return Populate(c,parent,spec,parts,playable,obj);
        }
        static void EnsureMaterials(){
            if(!finish){
                finish=new Material(Resources.Load<Shader>("Shaders/Fleet"));
                glass=new Material(Resources.Load<Shader>("Shaders/AutoGlass"));
                var env=Resources.Load<Texture2D>("Workshop");
                finish.SetTexture("_Studio",env);glass.SetTexture("_Studio",env);
            }
        }
        static YardFleet Populate(ProjectCar c,Transform parent,VehicleSpec spec,System.Collections.Generic.Dictionary<int,Mesh> parts,bool playable,GameObject obj){
            obj.transform.SetParent(parent,false);
            var fleet=obj.AddComponent<YardFleet>();
            fleet.source=c;
            var builder=new Coachwork(c,spec){separated=parts,buildAttachments=true};
            fleet.AttachOwned(obj,builder.Body());fleet.ImportedBody=builder.importedBody;
            if(c.dents!=null&&c.dents.Count>0){fleet.RestShape();if(fleet.restShell!=null)fleet.ApplyShape(fleet.restShell);}
            if(c.siteTruck){
                var bed=fleet.tippingBed=new GameObject("Rear hinge").transform;
                bed.SetParent(obj.transform,false);bed.localPosition=new Vector3(0,1.41f,-3.3f);
                fleet.AttachOwned(bed.gameObject,builder.TipBody(false));
                var tail=fleet.tailgate=new GameObject("Tailgate").transform;
                tail.SetParent(bed,false);tail.localPosition=new Vector3(0,.7f,0);
                fleet.AttachOwned(tail.gameObject,builder.TipBody(true));
            }
            if(builder.links.Count>0){
                fleet.hydraulics=obj.AddComponent<HydraulicRig>();
                fleet.hydraulics.machine=c;
                fleet.hydraulics.Fit(builder);
                if(c.plant>0&&GameManager.Instance)GameManager.Instance.FitPlant(fleet.hydraulics,c.plant);
                if(c.model==11)fleet.wheelDrop=.088f*builder.machineScale;
                fleet.axleShift=(c.model==19?2.1f:c.model==11?.46f:.58f)*builder.machineScale-spec.wheelBase*.5f;
            }
            if(playable){
                fleet.interior=new GameObject("Cab view");
                fleet.interior.transform.SetParent(obj.transform,false);
                fleet.interior.transform.localPosition=new Vector3(spec.eyeSide,spec.eyeHeight,spec.eyeForward);
                fleet.AttachOwned(fleet.interior,builder.Cockpit());
                fleet.interior.SetActive(false);
            }
            if(c.kit[13]>0){
                var sign=new GameObject("Roof lettering").AddComponent<TextMesh>();
                sign.transform.SetParent(obj.transform,false);
                sign.transform.localPosition=new Vector3(0,spec.dualRearWheels?2.84f:1.83f,0);
                sign.text=string.IsNullOrWhiteSpace(c.sign)?"GARAGE":c.sign;sign.anchor=TextAnchor.MiddleCenter;
                sign.fontSize=56;sign.characterSize=.036f;sign.color=Color.white;
                sign.transform.localRotation=Quaternion.Euler(0,180,0);
                WallText.Fit(sign,1.45f,.25f);
            }
            fleet.wheels=new Transform[spec.twoWheeler?2:4];
            for(int i=0;i<fleet.wheels.Length;i++){
                var t=new GameObject("Wheel "+i).transform;
                t.SetParent(obj.transform,false);fleet.wheels[i]=t;
                int side=i%2==0?-1:1;
                t.localPosition=new Vector3(side*spec.track*.5f,spec.wheelRadius-fleet.wheelDrop,(i<fleet.wheels.Length/2?1:-1)*(spec.wheelBase*.5f+fleet.axleShift));
                if(!spec.twoWheeler)t.localPosition-=Vector3.up*c.RideOffset(i/2);
                var tire=builder.jcb?builder.jcbTires[i]:builder.Wheel(side);
                if(builder.jcb){
                    t.localPosition=new Vector3(side*(i<2?.956f:.838f),i<2?.517f:.715f,i<2?1.256f:-1.314f);
                    fleet.offsets[i]=t.localPosition-new Vector3(side*spec.track*.5f,spec.wheelRadius,(i<2?1:-1)*spec.wheelBase*.5f);
                }else fleet.offsets[i]=new Vector3(0,-fleet.wheelDrop,fleet.axleShift*(i<2?1:-1));
                if(c.model==64&&builder.importedBody&&!c.siteTruck){
                    // Keep the selectable wheel mesh and its service index on the lifted chassis.
                    float scale=.79f/spec.wheelRadius;
                    var points=tire.vertices;
                    for(int k=0;k<points.Length;k++)points[k]*=scale;
                    tire.vertices=points;tire.RecalculateBounds();
                    var lift=new Vector3(side*.23f,.79f-spec.wheelRadius,0);
                    fleet.offsets[i]+=lift;
                    t.localPosition+=lift;
                }
                if(c.model==11&&fleet.hydraulics){
                    var points=tire.vertices;
                    for(int k=0;k<points.Length;k++)points[k]=points[k]*.54f;
                    tire.vertices=points;tire.RecalculateBounds();
                }
                fleet.AttachOwned(t.gameObject,tire);
                if(i<2&&c.model==19&&builder.extraAxle>.01f){
                    if(fleet.steerPair==null)fleet.steerPair=new Transform[2];
                    var second=new GameObject("Second steering axle").transform;
                    second.SetParent(obj.transform,false);
                    second.localPosition=t.localPosition-Vector3.forward*1.43f;
                    fleet.AttachOwned(second.gameObject,Object.Instantiate(tire));
                    second.gameObject.SetActive(!c.Off(i));
                    fleet.steerPair[i]=second;
                }
                if(i>=2&&builder.extraAxle>.01f){
                    if(fleet.tandem==null)fleet.tandem=new Transform[2];
                    var paired=new GameObject("Tandem tire "+i).transform;
                    paired.SetParent(obj.transform,false);
                    paired.localPosition=t.localPosition+Vector3.forward*builder.extraAxle;
                    fleet.AttachOwned(paired.gameObject,Object.Instantiate(tire));
                    paired.gameObject.SetActive(!c.Off(i));
                    fleet.tandem[i-2]=paired;
                }
                if(c.Off(i))t.gameObject.SetActive(false);
            }
            if(c.glow>=0){
                var light=new GameObject("Underglow").AddComponent<Light>();light.transform.SetParent(obj.transform,false);
                light.transform.localPosition=new Vector3(0,.14f,0);light.color=Tint(YardCatalog.Get.glows[c.glow].c);light.range=3;light.intensity=4;
            }
            if(parts==null)fleet.ApplyMud();
            return fleet;
        }
        // Child props can borrow Unity primitives and cached tool meshes.
        readonly System.Collections.Generic.HashSet<Mesh> ownedMeshes=new System.Collections.Generic.HashSet<Mesh>();
        internal void AttachOwned(GameObject obj,Mesh mesh){
            Attach(obj,mesh);
            ownedMeshes.Add(mesh);
        }
        void OnDestroy(){
            if(!Application.isPlaying)return;
            foreach(var mesh in ownedMeshes)if(mesh)Destroy(mesh);
            ownedMeshes.Clear();
        }
    }
}





