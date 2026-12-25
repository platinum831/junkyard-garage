using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>On-foot mechanic. Moves relative to the camera and animates a skinned workshop character.</summary>
    public sealed class PlayerController : MonoBehaviour
    {
        public bool ControlEnabled { get; set; }
        public CharacterController Controller { get; private set; }

        private CameraDirector cameraDirector;
        private float verticalVelocity;

        readonly Transform[] hips=new Transform[2],knees=new Transform[2],ankles=new Transform[2],shoulders=new Transform[2],elbows=new Transform[2];
        Transform model;
        float stride,pace,air;
        void Rig(Transform visual,Material denim,Material boot,Material skin){
            model=visual;
            Transform Bone(Transform parent,string n,float x,float y,float z=0){
                Transform t=new GameObject(n).transform;t.SetParent(parent,false);
                t.localPosition=new Vector3(x,y,z);return t;
            }
            for(int i=0;i<2;i++){
                int s=i*2-1;
                var h=hips[i]=Bone(visual,"Hip",s*.14f,.815f);
                var k=knees[i]=Bone(h,"Knee",0,-.36f);
                var a=ankles[i]=Bone(k,"Ankle",0,-.355f);
                Part(h,PrimitiveType.Cylinder,"Thigh",new Vector3(0,-.178f,0),new Vector3(.209f,.185f,.209f),denim);
                Part(k,PrimitiveType.Sphere,"Kneecap",Vector3.zero,Vector3.one*.203f,denim);
                Part(k,PrimitiveType.Cylinder,"Shin",new Vector3(0,-.169f,0),new Vector3(.182f,.174f,.182f),denim);
                Part(a,PrimitiveType.Cube,"Boot",new Vector3(0,-.025f,.05f),new Vector3(.218f,.15f,.338f),boot);
                var u=shoulders[i]=Bone(visual,"Shoulder",.349f*s,1.302f);
                var e=elbows[i]=Bone(u,"Elbow",0,-.309f);
                Part(u,PrimitiveType.Sphere,"Sleeve",Vector3.zero,Vector3.one*.19f,denim);
                Part(u,PrimitiveType.Cylinder,"Upper arm",new Vector3(0,-.15f,0),new Vector3(.178f,.157f,.178f),denim);
                Part(e,PrimitiveType.Sphere,"Joint",Vector3.zero,Vector3.one*.173f,denim);
                Part(e,PrimitiveType.Cylinder,"Forearm",new Vector3(0,-.116f,0),new Vector3(.159f,.124f,.159f),denim);
                Part(e,PrimitiveType.Sphere,"Hand",new Vector3(0,-.27f,0),Vector3.one*.175f,skin);
            }
        }
        // Bind rotations are measured in character space. The imported bones use
        // different local axes from the procedural fallback.
        readonly Quaternion[,] rest=new Quaternion[2,5];
        bool skinned;
        bool BuildMechanic(Transform visual){
            var prefab=Resources.Load<GameObject>("LocalFleet/Mechanic/male03_1");
            if(!prefab)return false;
            var actor=Instantiate(prefab,visual,false);
            actor.name="Workshop mechanic";
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!skin){Destroy(actor);return false;}
            var mats=skin.sharedMaterials;
            for(int j=0;j<mats.Length;j++){
                string color;
                switch(mats[j]?mats[j].name:""){
                    case "cardigan":color="#c45127";break;
                    case "pants":color="#304457";break;
                    case "skin":color="#b67b57";break;
                    case "eyes_white":color="#f4e7cf";break;
                    case "mouth":color="#643531";break;
                    case "shoes":color="#24292c";break;
                    default:color="#30221d";break;
                }
                mats[j]=Mat.Lit(Mat.Hex(color),.16f,0);
            }
            skin.sharedMaterials=mats;
            Transform Bone(string name)=>System.Array.Find(skin.bones,b=>b&&b.name==name);
            for(int i=0;i<2;i++){
                string side=i==0?".L":".R";
                var thigh=hips[i]=Bone("thigh"+side);
                var shin=knees[i]=Bone("shin"+side);
                var foot=ankles[i]=Bone("foot"+side);
                var arm=shoulders[i]=Bone("upper_arm"+side);
                var elbow=elbows[i]=Bone("forearm"+side);
                var hand=Bone("hand"+side);
                if(!thigh||!shin||!foot||!arm||!elbow||!hand){Destroy(actor);return false;}
                var inv=Quaternion.Inverse(visual.rotation);
                Quaternion Align(Transform a,Transform b)=>Quaternion.FromToRotation(inv*(b.position-a.position),Vector3.down)*inv*a.rotation;
                rest[i,0]=Align(thigh,shin);rest[i,1]=Align(shin,foot);
                rest[i,2]=inv*foot.rotation;
                rest[i,3]=Align(arm,elbow);rest[i,4]=Align(elbow,hand);
            }
            model=visual;skinned=true;Animate(0,true,0);
            // Measure the posed vertices in player space, including FBX axis conversion.
            var mesh=new Mesh();
            skin.BakeMesh(mesh);
            // BakeMesh already includes scale. Apply just world rotation and translation.
            var toPlayer=visual.worldToLocalMatrix*Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            foreach(var vertex in mesh.vertices){
                float y=toPlayer.MultiplyPoint3x4(vertex).y;
                low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            }
            Destroy(mesh);
            if(!(high-low>.01f)){skinned=false;Destroy(actor);return false;}
            float scale=1.8f/(high-low);
            actor.transform.localScale*=scale;
            actor.transform.localPosition=Vector3.up*((actor.transform.localPosition.y-low)*scale);
            return true;
        }
        void Animate(float speed,bool grounded,float dt){
            pace=Mathf.MoveTowards(pace,Mathf.Clamp01(speed/6.6f),dt*6);
            air=Mathf.MoveTowards(air,grounded?0:1,dt*9);
            stride+=dt*speed*2.03f*(1-air);
            float action=pace*(1-air);
            model.localPosition=Vector3.up*(.043f*action*Mathf.Abs(Mathf.Cos(stride)));
            model.localRotation=Quaternion.Euler(3*action,5*action*Mathf.Cos(stride),0);
            for(int i=0;i<2;i++){
                float p=stride+i*Mathf.PI,swing=Mathf.Sin(p),s=i*2-1;
                float lift=Mathf.Max(0,Mathf.Cos(p));
                float hip=-(swing*42+lift*21)*action-air*(s==1?43:8);
                float knee=(6+lift*57)*action+air*48;
                if(skinned){
                    var basis=model.rotation;
                    hips[i].rotation=basis*Quaternion.Euler(hip,0,0)*rest[i,0];
                    knees[i].rotation=basis*Quaternion.Euler(hip+knee,0,0)*rest[i,1];
                    ankles[i].rotation=basis*Quaternion.Euler(lift*21*action,0,0)*rest[i,2];
                    var arm=basis*Quaternion.Euler(6+action*(43*swing+19)-air*32,0,s*(8+air*46));
                    shoulders[i].rotation=arm*rest[i,3];
                    elbows[i].rotation=arm*Quaternion.Euler(-12-action*(28+18*lift)-air*15,0,0)*rest[i,4];
                    continue;
                }
                hips[i].localRotation=Quaternion.Euler(hip,0,0);
                knees[i].localRotation=Quaternion.Euler(knee,0,0);
                ankles[i].localRotation=Quaternion.Euler(-hip-knee+lift*21*action,0,0);
                shoulders[i].localRotation=Quaternion.Euler(6+action*(43*swing+19)-air*32,0,s*(7+air*46));
                elbows[i].localRotation=Quaternion.Euler(-12-action*(28+18*lift)-air*15,0,0);
            }
        }
        public void Build()
        {
            gameObject.layer = GameBalance.PlayerLayer;

            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = 1.8f;
            Controller.radius = 0.32f;
            Controller.center = new Vector3(0f, 0.92f, 0f);
            Controller.stepOffset = 0.3f;
            Controller.slopeLimit = 45f;
            Controller.skinWidth = 0.04f;
            Controller.minMoveDistance = 0f;

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            if(BuildMechanic(visual)){
                SetLayerRecursively(gameObject,GameBalance.PlayerLayer);
                return;
            }

            Material denim = Mat.Lit(Mat.Hex("#3f5f86"), 0.12f, 0f);
            Material darkDenim = Mat.Lit(Mat.Hex("#2b435f"), 0.12f, 0f);
            Material skin = Mat.Lit(Mat.Hex("#d6a37a"), 0.15f, 0f);
            Material cap = Mat.Lit(Mat.Hex("#c26b2a"), 0.15f, 0f);
            Material boot = Mat.Lit(Mat.Hex("#2a241f"), 0.12f, 0f);

            Rig(visual,denim,boot,skin);
            void Shape(string label,float x,float y,float z,float w,float h,float d,Material mat,PrimitiveType form=PrimitiveType.Sphere){
                Part(visual,form,label,new Vector3(x,y,z),new Vector3(w,h,d),mat);
            }
            Shape("Shoulder yoke",0,1.345f,0,.599f,.215f,.365f,denim);
            Shape("Neck",0,1.47f,0,.21f,.112f,.21f,skin,PrimitiveType.Cylinder);
            Shape("Collar",0,1.423f,0,.281f,.032f,.274f,darkDenim,PrimitiveType.Cylinder);
            Shape("Hair",0,1.682f,-.055f,.395f,.347f,.319f,boot);
            Shape("Belt",0,.881f,0,.568f,.04f,.385f,boot,PrimitiveType.Cylinder);
            Shape("Buckle",0,.881f,.202f,.106f,.066f,.024f,cap,PrimitiveType.Cube);
            Shape("Pouch",.267f,.834f,-.044f,.103f,.172f,.155f,boot,PrimitiveType.Cube);
            Shape("Hammer grip",.274f,.964f,-.045f,.033f,.085f,.033f,cap,PrimitiveType.Cylinder);
            Shape("Hammer head",.274f,1.048f,-.045f,.057f,.052f,.158f,darkDenim,PrimitiveType.Cube);
            foreach(int s in new[]{-1,1}){
                Shape("Ear",s*.185f,1.651f,0,.058f,.098f,.063f,skin);
                Shape("Eye",s*.071f,1.69f,.17f,.028f,.036f,.024f,boot);
                Shape("Strap",s*.124f,1.287f,.16f,.054f,.256f,.025f,darkDenim,PrimitiveType.Cube);
                Shape("Snap",s*.124f,1.174f,.196f,.025f,.025f,.012f,cap);
                Shape("Rear pocket",s*.115f,.827f,-.16f,.138f,.142f,.026f,darkDenim,PrimitiveType.Cube);
            }
            Part(visual, PrimitiveType.Cylinder, "Torso", new Vector3(0f, 1.07f, 0f), new Vector3(0.54f, 0.30f, 0.36f), denim);
            Part(visual, PrimitiveType.Cube, "OverallBib", new Vector3(0f, 1.02f, 0.18f), new Vector3(0.36f, 0.34f, 0.03f), darkDenim);
            Part(visual, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.66f, 0f), new Vector3(0.38f, 0.42f, 0.38f), skin);
            Part(visual, PrimitiveType.Sphere, "Cap", new Vector3(0f, 1.86f, 0f), new Vector3(0.416f, 0.18f, 0.414f), cap);
            Part(visual, PrimitiveType.Sphere, "CapBrim", new Vector3(0f, 1.835f, 0.19f), new Vector3(0.36f, 0.04f, 0.24f), cap);

            SetLayerRecursively(gameObject, GameBalance.PlayerLayer);
        }

        public void SetCamera(CameraDirector director)
        {
            cameraDirector = director;
        }

        public void SetControlEnabled(bool enabled)
        {
            ControlEnabled = enabled;
            if (!enabled)
            {
                verticalVelocity = 0f;
            }
        }

        public void Teleport(Vector3 position, float yaw)
        {
            if (Controller == null)
            {
                transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                return;
            }

            bool wasEnabled = Controller.enabled;
            Controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Controller.enabled = wasEnabled;
            verticalVelocity = 0f;
        }

        private void Update()
        {
            if (Controller == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            bool grounded = Controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            Vector3 planar = Vector3.zero;
            if (ControlEnabled && cameraDirector != null)
            {
                float horizontal = 0f;
                float vertical = 0f;
                if (GameKeys.Held(KeyCode.D) || GameKeys.Held(KeyCode.RightArrow)) horizontal += 1f;
                if (GameKeys.Held(KeyCode.A) || GameKeys.Held(KeyCode.LeftArrow)) horizontal -= 1f;
                if (GameKeys.Held(KeyCode.W) || GameKeys.Held(KeyCode.UpArrow)) vertical += 1f;
                if (GameKeys.Held(KeyCode.S) || GameKeys.Held(KeyCode.DownArrow)) vertical -= 1f;

                float speed = (GameKeys.Held(KeyCode.LeftShift) || GameKeys.Held(KeyCode.RightShift)) ? 6.6f : 4.4f;
                Vector3 wish = Quaternion.Euler(0f, cameraDirector.FootYaw, 0f) * new Vector3(horizontal, 0f, vertical);
                if (wish.sqrMagnitude > 1f)
                {
                    wish.Normalize();
                }
                planar = wish * speed;

                if (wish.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(wish, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-12f * dt));
                }

                if (GameKeys.Down(KeyCode.Space) && grounded)
                {
                    verticalVelocity = 6.2f;
                }
            }

            verticalVelocity += -22f * dt;
            Vector3 prev=transform.position;
            Controller.Move((planar + Vector3.up * verticalVelocity) * dt);
            Vector3 actual=transform.position-prev;actual.y=0;
            if(dt>0)Animate(actual.magnitude/dt,Controller.isGrounded,dt);

            if (transform.position.y < -6f)
            {
                Teleport(new Vector3(GameBalance.PlayerStart.x, 0.08f, GameBalance.PlayerStart.z), 0f);
            }
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material)
        {
            return Part(parent, type, name, localPos, localScale, material, Vector3.zero);
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            return go;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
            }
        }
    }
}

