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
        // Tools/Fleet/build_mechanic.py exports joint origins in metres, followed
        // by flat-shaded triangles with one rigid bone, RGB and millimetre coordinates.
        Mesh mechanicMesh;
        Color32[] workshopColors;
        int wornOutfit;
        public void WearJacket(int index){
            if(!mechanicMesh||wornOutfit==index)return;
            if(workshopColors==null)workshopColors=mechanicMesh.colors32;
            var tint=(Color32[])workshopColors.Clone();
            if(index!=0)for(int i=0;i<tint.Length;i++){
                var c=tint[i];
                if(c.r>120&&c.r>c.g*1.8f&&c.g>c.b*1.4f)
                    tint[i]=index==1?new Color32(47,107,164,c.a):new Color32(245,213,43,c.a);
            }
            mechanicMesh.colors32=tint;wornOutfit=index;
        }
        Material mechanicMaterial;
        void OnDestroy(){
            if(mechanicMesh)Destroy(mechanicMesh);
            if(mechanicMaterial)Destroy(mechanicMaterial);
        }
        bool BuildMechanic(Transform visual){
            var asset=Resources.Load<TextAsset>("YardMechanic");
            if(!asset)return false;
            using var packed=new System.IO.MemoryStream(System.Convert.FromBase64String(asset.text));
            using var gzip=new System.IO.Compression.GZipStream(packed,System.IO.Compression.CompressionMode.Decompress);
            using var data=new System.IO.MemoryStream();
            gzip.CopyTo(data);data.Position=0;
            using var input=new System.IO.BinaryReader(data);
            string[] names={"spine","thigh.L","shin.L","foot.L","upper_arm.L","forearm.L","hand.L",
                            "thigh.R","shin.R","foot.R","upper_arm.R","forearm.R","hand.R"};
            int[] parents={-1,0,1,2,0,4,5,0,7,8,0,10,11};
            var bones=new Transform[names.Length];
            var bind=new Matrix4x4[names.Length];
            for(int j=0;j<bones.Length;j++){
                var t=bones[j]=new GameObject(names[j]).transform;
                t.SetParent(j==0?visual:bones[parents[j]],false);
                t.position=visual.TransformPoint(new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
                bind[j]=t.worldToLocalMatrix*visual.localToWorldMatrix;
            }
            for(int i=0;i<2;i++){
                int k=1+6*i;
                hips[i]=bones[k];knees[i]=bones[k+1];ankles[i]=bones[k+2];
                shoulders[i]=bones[k+3];elbows[i]=bones[k+4];
            }
            int count=(int)((data.Length-data.Position)/22)*3;
            var points=new Vector3[count];var colors=new Color32[count];
            var weights=new BoneWeight[count];var indices=new int[count];
            for(int j=0;j<count;){
                var weight=new BoneWeight{boneIndex0=input.ReadByte(),weight0=1};
                var color=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),111);
                for(int v=0;v<3;v++,j++){
                    points[j]=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())*.001f;
                    indices[j]=j;weights[j]=weight;colors[j]=color;
                }
            }
            mechanicMesh=new Mesh{name="Yard mechanic",vertices=points,colors32=colors,triangles=indices,bindposes=bind,boneWeights=weights};
            mechanicMesh.RecalculateNormals();
            var skin=visual.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mechanicMesh;skin.bones=bones;skin.rootBone=visual;
            skin.localBounds=new Bounds(Vector3.up*.94f,new Vector3(2,2.15f,2.2f));
            mechanicMaterial=new Material(Resources.Load<Shader>("Shaders/Fleet"));
            skin.sharedMaterial=mechanicMaterial;
            model=visual;Animate(0,true,0);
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
                var session=GameManager.Instance;
                if(session&&session.Data?.yard!=null)speed*=session.Data.yard.PaceFactor;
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

