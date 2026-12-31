using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>
    /// Arcade vehicle physics. Cars and the tow truck use four WheelColliders (rear-wheel drive,
    /// plus a little front pull when the spec says so). The motorcycle uses two wheels in a line
    /// and stays upright, leaning its visual model into turns.
    /// </summary>
    public sealed class VehicleController : MonoBehaviour
    {
        public VehicleSpec Spec { get; private set; }
        public Rigidbody Body { get; private set; }
        public bool IsDriven { get; set; }
        public bool ControlEnabled { get; set; }
        public System.Action<Collision> DerbyHit;
        void OnCollisionEnter(Collision contact){
            DerbyHit?.Invoke(contact);
            if(!project||tuning==null||contact.contactCount==0||tuning.siteTruck)return;
            var hit=contact.GetContact(0);
            float impact=Mathf.Abs(Vector3.Dot(contact.relativeVelocity,hit.normal));
            if(impact<3||hit.normal.y>.78f)return;
            var local=transform.InverseTransformPoint(hit.point);
            var normal=transform.InverseTransformDirection(hit.normal);
            float deltaV=contact.impulse.magnitude/Mathf.Max(1,Body.mass);
            if(deltaV<2)return;
            project.Crush(local,normal,Mathf.Min(impact,deltaV));
            tuning.ImpactDamage(local,normal,impact,deltaV);
            if(local.z>Spec.length*.27f&&!Spec.twoWheeler&&!tuning.Type.c&&!tuning.rented&&!tuning.Job){
                tuning.Build.Hurt(0,Mathf.Max(0,Mathf.Min(impact,deltaV)-15)/14);
                if(tuning.EngineDead)tuning.roadVerified=false;
            }
            if(local.z<0&&Mathf.Min(impact,deltaV)>10)tuning.lineLeak=Mathf.Clamp01(tuning.lineLeak+.35f);
            if(!Spec.twoWheeler&&Mathf.Abs(local.x)>Spec.track*.28f){
                tuning.StrikeCorner(local,Mathf.Min(deltaV,impact));TuneSprings();
            }
            tuning.StressCycle(Mathf.Pow(Mathf.Clamp01((Mathf.Min(impact,deltaV)-5)/20),2)*.85f);
            if(deltaV>13&&impact>13){
                int lead=local.z<0?1:local.x<0?2:3;
                tuning.disconnected|=1<<lead;
                if(tuning.Type.c&&deltaV>17)tuning.disconnected|=1<<5;
            }
            tuning.MountShock(local,Mathf.Min(impact,deltaV));
        }
        public float ForwardSpeed { get; private set; }
        public float CurrentSteer { get; private set; }

        public float SpeedKmh
        {
            get { return Mathf.Abs(ForwardSpeed) * 3.6f; }
        }

        public sealed class Gearbox {
            public readonly string name,description;
            public readonly int cost;
            public readonly float shiftTime;
            public readonly float[] ratios;
            public Gearbox(string title,string summary,int price,float delay,params float[] gears){
                name=title;description=summary;cost=price;shiftTime=delay;ratios=gears;
            }
        }
        public static readonly Gearbox[] Boxes={
            new Gearbox("Factory drive","Original acceleration and speed limit",0,0,1f),
            new Gearbox("Street 5-speed","Balanced ratios   /   240 ms shifts",450,.24f,3.2f,2.1f,1.47f,1.1f,.91f),
            new Gearbox("Close-ratio 6-speed","Quick shifts   /   110 ms   /   Short top gear",1150,.11f,3.7f,2.7f,2.04f,1.59f,1.28f,1.04f),
            new Gearbox("Overdrive 4-speed","Long cruising gear   /   340 ms shifts",650,.34f,2.92f,1.84f,1.22f,.79f)
        };
        int cog;
        float shiftLeft;
        public int DriveGear=>cog+1;
        bool nitrousHeld;
        float shot=1;
        public float BottleSeconds=>tuning!=null&&tuning.nitrousKit?tuning.bottle:-1;
        public bool Injecting=>shot>1;
        public float RailPressure=>tuning?.railBar??3.4f;
        public float FuelRemaining=>tuning?.Litres??-1;
        public float CoolantC=>tuning==null?0:tuning.coolantC;
        public float EngineRpm{get;private set;}
        public bool ChangingGear=>shiftLeft>0;
        public int BoxIndex=>tuning==null?0:Mathf.Clamp(tuning.transmission,0,Boxes.Length-1);
        float TransmissionTorque(float dt,float limit){
            var box=Boxes[BoxIndex];
            var ratios=box.ratios;
            if(BoxIndex==0){EngineRpm=Mathf.Clamp(6500f*Mathf.Abs(ForwardSpeed)/Mathf.Max(1,limit),850,6500);return 1;}
            float speed=Mathf.Max(0,ForwardSpeed)/Mathf.Max(1,limit);
            shiftLeft=Mathf.Max(0,shiftLeft-dt);
            if(ForwardSpeed<.5f){cog=0;shiftLeft=0;}
            if(shiftLeft<=0){
                int before=cog;
                if(cog+1<ratios.Length&&speed*ratios[cog]>=.93f)cog++;
                else if(cog>0&&speed*ratios[cog-1]<.76f)cog--;
                if(before!=cog)shiftLeft=box.shiftTime;
            }
            float revs=Mathf.Clamp01(speed*ratios[cog]);
            EngineRpm=Mathf.Max(850,6500*revs);
            // Wheel torque is already scaled by GameBalance. Limit extra launch torque for traction.
            float factor=Mathf.Sqrt(ratios[cog])*Mathf.Lerp(.87f,1.03f,revs);
            return ChangingGear?0f:Mathf.Clamp(factor,.77f,1.48f);
        }
        private CarState state;
        private CarVisual visual;
        private YardFleet project;
        public YardFleet CurrentFleet=>project;
        private ProjectCar tuning;
        public float ClutchSlip { get; private set; }
        float flare;
        void ResetClutch(){ClutchSlip=flare=0;}
        // Limit the engine's share of wheel torque, independent of gear multiplication.
        float ThroughClutch(float wheelTorque,float throttle,float dt){
            ClutchSlip=0;
            if(wheelTorque!=0 && tuning!=null && !tuning.Type.m && !tuning.Type.c){
                float demand=GameBalance.EngineTorque(Spec,state)*tuning.PowerFactor(EngineRpm)*shot*Mathf.Abs(throttle);
                float capacity=Spec.torque*tuning.ClutchLimit;
                if(demand>capacity)ClutchSlip=1-capacity/demand;
            }
            flare=Mathf.MoveTowards(flare,ClutchSlip*5200f,dt*(ClutchSlip>0?9000f:12500f));
            EngineRpm=Mathf.Min(6500f,EngineRpm+flare);
            return wheelTorque*(1-ClutchSlip);
        }
        public void FitProject(ProjectCar car)
        {
            if(project){project.gameObject.SetActive(false);Destroy(project.gameObject);}
            visual.Root.gameObject.SetActive(false);
            Body.mass=Spec.mass+car.TubeMass;
            engineRoll=rollSpeed=gearTravel=gearVelocity=0;
            nextEnginePuff=ventUntil=0;
            tuning=car;ResetClutch();cog=0;shiftLeft=0;EngineRpm=850;
            project=YardFleet.Create(car,transform,Spec);
            project.View(firstPersonVisuals);
            TuneSprings();
        }
        float engineRoll,rollSpeed,gearTravel,gearVelocity;
        public float MountMotion=>Mathf.Abs(engineRoll)+Mathf.Abs(gearTravel);
        void MountStep(float torque,float dt){
            if(tuning==null||Spec.twoWheeler||tuning.Type.c)return;
            float left=ProjectCar.Bushing(engineRoll,rollSpeed,tuning.leftMount);
            float right=ProjectCar.Bushing(-engineRoll,-rollSpeed,tuning.rightMount);
            float gearbox=ProjectCar.Bushing(gearTravel,gearVelocity,tuning.boxMount);
            float input=Mathf.Clamp(torque,-2500,2500);
            rollSpeed+=dt*(input*.72f-left+right)/115;
            engineRoll=Mathf.Clamp(engineRoll+rollSpeed*dt,-.085f,.085f);
            gearVelocity+=dt*(input*.44f-gearbox)/85;
            gearTravel=Mathf.Clamp(gearTravel+gearVelocity*dt,-.085f,.085f);
            void React(float x,float z,float force){
                Body.AddForceAtPosition(transform.up*Mathf.Clamp(force,-2800,2800),transform.TransformPoint(x,.45f,z));
            }
            React(-.37f,.62f,left);React(.37f,.62f,right);React(0,-.44f,gearbox);
            Body.AddForce(-transform.up*(Mathf.Clamp(left,-2800,2800)+Mathf.Clamp(right,-2800,2800)+Mathf.Clamp(gearbox,-2800,2800)));
        }
        public float FrontFraction=>Mathf.Clamp01(.5f+Body.centerOfMass.z/Mathf.Max(.5f,Spec.wheelBase));
        public static Vector3 Balance(float empty,Vector3 center,float load,Vector3 point){
            return (empty*center+load*point)/Mathf.Max(1,empty+load);
        }
        public void Weigh(float payloadKg,Vector3 localLoad){
            if(!Body||Spec==null||tuning==null||Spec.twoWheeler)return;
            float kg=Spec.mass;
            var center=new Vector3(0,Spec.centerOfMassY,.02f);
            void Add(float extra,Vector3 point){
                if(extra<=0)return;
                center=Balance(kg,center,extra,point);kg+=extra;
            }
            Add(tuning.TubeMass+12*tuning.cage,new Vector3(0,1,0));
            Add(tuning.engine*17,new Vector3(0,.45f,Spec.wheelBase*.4f));
            Add(tuning.Litres*.74f,new Vector3(0,.25f,-Spec.wheelBase*.33f));
            Add(tuning.frontSoil*1450,new Vector3(0,1,Spec.length*.6f));
            Add(tuning.rearSoil*1450,new Vector3(0,1,-Spec.length*.6f));
            Add(payloadKg,localLoad);
            if(Mathf.Abs(Body.mass-kg)>.1f)Body.mass=kg;
            if((Body.centerOfMass-center).sqrMagnitude>.000001f)Body.centerOfMass=center;
        }
        public float MudResistance;
        public float SnowCover;
        public float SurfaceWetness;
        private WheelCollider[] wheels;
        private Light[] headlights;
        private bool firstPersonVisuals;
        private float lean;

        public void Build(VehicleSpec spec, CarState carState)
        {
            Spec = spec; tuning=null;ResetClutch();
            state = carState;

            Body = gameObject.GetComponent<Rigidbody>();
            if (Body == null)
            {
                Body = gameObject.AddComponent<Rigidbody>();
            }
            Body.mass = spec.mass;
            Body.drag = spec.twoWheeler ? 0.05f : 0.06f;
            Body.angularDrag = spec.twoWheeler ? 2.5f : 1.4f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.centerOfMass = new Vector3(0f, spec.centerOfMassY, spec.twoWheeler ? 0f : 0.02f);
            if (spec.twoWheeler)
            {
                // A bike with one WheelCollider per axle would fall over at once.
                // Lock roll and pitch and lean the visual model instead.
                Body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }

            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, spec.colliderCenterY, 0f);
            box.size = new Vector3(spec.width, spec.colliderHeight, spec.length);

            visual = VehicleVisualBuilder.Build(transform, spec);

            int wheelCount = spec.twoWheeler ? 2 : 4;
            wheels = new WheelCollider[wheelCount];
            string[] names = spec.twoWheeler
                ? new string[] { "WheelCollider_Front", "WheelCollider_Rear" }
                : new string[] { "WheelCollider_FL", "WheelCollider_FR", "WheelCollider_RL", "WheelCollider_RR" };
            for (int i = 0; i < wheelCount; i++)
            {
                GameObject wheelGo = new GameObject(names[i]);
                wheelGo.transform.SetParent(transform, false);
                wheelGo.transform.localPosition = WheelPosition(i, spec.wheelRadius);
                WheelCollider wheel = wheelGo.AddComponent<WheelCollider>();
                wheel.suspensionDistance = spec.suspensionDistance;
                wheel.forceAppPointDistance = 0f;
                wheel.mass = spec.mass * 0.023f;
                wheel.wheelDampingRate = 0.7f;
                wheel.center = Vector3.zero;
                wheels[i] = wheel;
            }

            headlights = new Light[2];
            float[] lightX = { -spec.width * 0.32f, spec.width * 0.32f };
            for (int i = 0; i < 2; i++)
            {
                GameObject lightGo = new GameObject(i == 0 ? "Headlight_L" : "Headlight_R");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(lightX[i], spec.headlightY, spec.length * 0.5f + 0.22f);
                lightGo.transform.localRotation = Quaternion.identity;
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 38f;
                light.spotAngle = 58f;
                light.innerSpotAngle = 32f;
                light.intensity = 3.3f;
                light.color = new Color(1f, 0.93f, 0.78f, 1f);
                light.shadows = LightShadows.None;
                light.enabled = false;
                headlights[i] = light;
            }

            SetLayerRecursively(gameObject, GameBalance.CarLayer);
            ApplyState(carState);
            SetHeadlights(false);
        }

        /// <summary>Call after repairs, upgrades, paint, or loading a save.</summary>
        public void ApplyState(CarState carState)
        {
            state = carState;
            if (Spec == null || wheels == null)
            {
                return;
            }

            VehicleVisualBuilder.ApplyState(visual, carState, Spec);
            if(Spec==VehicleCatalog.Daisy||Spec==VehicleCatalog.Bruno||Spec==VehicleCatalog.Wasp){
                var tint=(Color32)Spec.paints[carState.paintIndex];
                var c=new ProjectCar{model=Spec.twoWheeler?57:Spec.dualRearWheels?43:0,paint=(tint.r<<16)|(tint.g<<8)|tint.b};
                c.kit[1]=carState.engineLevel>0?1:0;c.kit[2]=carState.tireLevel;
                FitProject(c);
            }

            float radius = GameBalance.WheelRadius(Spec, carState);
            float grip = GameBalance.TireGrip(carState) * Spec.gripScale;
            float spring = GameBalance.Spring(Spec, carState);
            float damper = GameBalance.Damper(Spec, carState);

            for (int i = 0; i < wheels.Length; i++)
            {
                WheelCollider wheel = wheels[i];
                SetRide(wheel,i,radius);
                wheel.radius = radius;
                wheel.suspensionSpring = new JointSpring
                {
                    spring = spring*(1+.15f*(tuning?.springTune??0)),
                    damper = damper*(1+.15f*(tuning?.damperTune??0)),
                    targetPosition = 0.5f
                };
                wheel.forwardFriction = MakeFriction(0.45f, 1.10f * grip, 0.85f, 0.80f * grip);
                wheel.sidewaysFriction = MakeFriction(0.22f, 1.25f * grip, 0.65f, 0.95f * grip);
            }
        }

        void SetRide(WheelCollider wheel,int i,float radius){
            float travel=Spec.suspensionDistance*(tuning?.TravelScale??1);
            float height=tuning?.RideOffset(i/2)??0;
            wheel.suspensionDistance=travel;
            // Offset the midpoint of the extended stroke so trim and travel remain independent.
            wheel.transform.localPosition=WheelPosition(i,radius)+Vector3.up*((travel-Spec.suspensionDistance)*.5f-height);
        }
        void TuneSprings(){
            for(int i=0;i<wheels.Length;i++){
                var wheel=wheels[i];
                SetRide(wheel,i,wheel.radius);
                var joint=wheel.suspensionSpring;
                joint.spring=GameBalance.Spring(Spec,state)*(1+.15f*tuning.springTune);
                joint.damper=GameBalance.Damper(Spec,state)*(1+.15f*tuning.damperTune);
                joint.spring*=tuning.CornerSpring(i);joint.damper*=tuning.CornerDamping(i);
                wheel.suspensionSpring=joint;
            }
        }
        public void SetControlEnabled(bool enabled)
        {
            ControlEnabled = enabled;
            if (!enabled)
            {
                CurrentSteer = 0f;
            }
        }

        public void SetHeadlights(bool on)
        {
            if (headlights == null)
            {
                return;
            }
            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null)
                {
                    headlights[i].enabled = on&&(tuning==null||tuning.Connected(2+i));
                }
            }
        }

        public void SetFirstPersonCamera(bool on)
        {
            if(project)project.View(on);
            firstPersonVisuals = on;
            VehicleVisualBuilder.SetFirstPerson(visual, on);
        }

        /// <summary>Moves the car at once and stops all motion. Used on load, reset, enter/exit.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (Body == null)
            {
                return;
            }

            Body.velocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(position, rotation);
            Body.position = position;
            Body.rotation = rotation;
            Body.isKinematic = false;
            ForwardSpeed = 0f;ResetClutch();cog=0;shiftLeft=0;EngineRpm=850;
            CurrentSteer = 0f;
        }

        float nextEnginePuff,ventUntil;
        void VentEngine(){
            if(ventUntil==0)ventUntil=Time.time+12;
            if(Time.time<nextEnginePuff||Time.time>=ventUntil)return;
            nextEnginePuff=Time.time+.16f;
            bool steam=tuning.Build.damage[8]>=1;
            Vector3 outlet=transform.TransformPoint(new Vector3(.18f,.85f,Spec.length*.31f));
            var cloud=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.name=steam?"Head gasket steam":"Engine failure smoke";
            var collider=cloud.GetComponent<Collider>();
            collider.enabled=false;Destroy(collider);
            var renderer=cloud.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial=Mat.Transparent(steam?new Color(.82f,.9f,.96f,.36f):new Color(.12f,.13f,.15f,.48f));
            cloud.transform.position=outlet;
            cloud.transform.localScale=Vector3.one*.12f;
            StartCoroutine(DriftPuff(cloud.transform,outlet,Time.unscaledTime));
        }
        static System.Collections.IEnumerator DriftPuff(Transform puff,Vector3 start,float born){
            while(puff){
                float age=Time.unscaledTime-born;
                if(age>=1.55f){Destroy(puff.gameObject);yield break;}
                float radius=.12f+.55f*Mathf.Sin(Mathf.Clamp01(age/1.55f)*Mathf.PI);
                puff.localScale=Vector3.one*radius;
                puff.position=start+new Vector3(age*(.24f+.15f*Mathf.Sin(born*7)),age*1.3f,-.16f*age);
                yield return null;
            }
        }

        private void FixedUpdate()
        {
            if (Body == null || wheels == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            bool bike = Spec.twoWheeler;
            ForwardSpeed = Vector3.Dot(Body.velocity, transform.forward);

            bool active = IsDriven && ControlEnabled;
            float throttle = 0f;
            float steerInput = 0f;
            bool handbrake = false;

            if (active)
            {
                if(project&&project.hydraulics)project.hydraulics.Drive();
                if (GameKeys.Held(KeyCode.W) || GameKeys.Held(KeyCode.UpArrow))
                {
                    throttle += 1f;
                }
                if (GameKeys.Held(KeyCode.S) || GameKeys.Held(KeyCode.DownArrow))
                {
                    throttle -= 1f;
                }
                if (GameKeys.Held(KeyCode.D) || GameKeys.Held(KeyCode.RightArrow))
                {
                    steerInput += 1f;
                }
                if (GameKeys.Held(KeyCode.A) || GameKeys.Held(KeyCode.LeftArrow))
                {
                    steerInput -= 1f;
                }
                handbrake = GameKeys.Held(KeyCode.Space);
            }

            nitrousHeld=active&&!handbrake&&GameKeys.Held(KeyCode.N);
            DriveStep(active,throttle,steerInput,handbrake,bike,dt);
        }

        private void DriveStep(bool active,float throttle,float steerInput,bool handbrake,bool bike,float dt)
        {
            float topSpeed = GameBalance.MaxSpeed(Spec, state)*(tuning?.gear==1?.965f:tuning?.gear==2?1.16f:1f);
            if(active&&tuning!=null){
                float delivery=tuning.FuelStep(dt,EngineRpm,throttle,ForwardSpeed,Body.angularVelocity.y*ForwardSpeed);
                // Fuel starvation limits propulsion while retaining the opposite-pedal brake.
                if(throttle*ForwardSpeed>=0||Mathf.Abs(ForwardSpeed)<=1)throttle*=delivery;
            }
            float driveFactor=TransmissionTorque(dt,topSpeed);
            if(tuning!=null&&!bike&&!tuning.Type.c)tuning.HeatStep(dt,EngineRpm,active?throttle:0,ForwardSpeed);
            shot=tuning==null?1:tuning.Inject(active&&nitrousHeld&&!ChangingGear,dt,throttle,ForwardSpeed,EngineRpm);
            if(active&&tuning!=null&&!bike&&!tuning.Type.c){
                tuning.EngineLoad(dt,EngineRpm,throttle,shot>1);
            }
            if(tuning!=null&&tuning.EngineDead){
                EngineRpm=0;
                VentEngine();
            }else ventUntil=0;
            float reverseLimit=topSpeed*.45f;
            var ratios=Boxes[BoxIndex].ratios;
            topSpeed/=ratios[ratios.Length-1];
            float steerLimit = Mathf.Lerp(Spec.steerLow, Spec.steerHigh, Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / Mathf.Max(1f, topSpeed)));
            float caster=bike||tuning==null?0:tuning.casterSteps*.5f;
            float response=bike?190f:150f+caster*(Mathf.Abs(steerInput)<.01f?12:-4);
            CurrentSteer = Mathf.MoveTowards(CurrentSteer, steerInput * steerLimit + (tuning==null ? 0f : tuning.TrackingBias+3*tuning.crushSide), response * dt);

            float motorTorque = 0f;
            float fullBrake = Spec.brakeTorque * (1f+.15f*(tuning?.brakes??0));
            if(active&&tuning!=null)fullBrake*=1-.52f*tuning.padWear;
            float brakeScale = fullBrake / 6500f;
            float frontBrake = fullBrake;
            float rearBrake = fullBrake;

            if (active)
            {
                float rearTorque = GameBalance.EngineTorque(Spec, state)*(tuning?.gear==1?1.2f:tuning?.gear==2?.86f:1f);
                if(tuning!=null)rearTorque*=tuning.PowerFactor(EngineRpm)*shot*tuning.CrashPower;
                frontBrake = 0f;
                rearBrake = throttle == 0f ? 35f * brakeScale : 0f;

                if (throttle > 0.01f)
                {
                    if (ForwardSpeed < -1f)
                    {
                        frontBrake = 2600f * brakeScale;
                        rearBrake = 2600f * brakeScale;
                    }
                    else if (ForwardSpeed < topSpeed)
                    {
                        motorTorque = rearTorque * throttle * driveFactor;
                    }
                }
                else if (throttle < -0.01f)
                {
                    if (ForwardSpeed > 1.5f)
                    {
                        frontBrake = 3200f * brakeScale;
                        rearBrake = 2400f * brakeScale;
                    }
                    else if (ForwardSpeed > -reverseLimit)
                    {
                        motorTorque = rearTorque * 0.75f * throttle;
                    }
                }

                // Limit service braking on slick ground, keeping parking and handbrake controls independent.
                if (frontBrake > 0f)
                {
                    if(tuning!=null&&!tuning.Connected(4)){frontBrake=0;rearBrake*=.3f;}
                    float efficiency = Mathf.Clamp(1f - .36f * SurfaceWetness - .69f * MudResistance, .22f, 1f);
                    frontBrake *= efficiency*(1-.35f*Mathf.Abs(tuning?.crushSide??0));
                    rearBrake *= efficiency;
                }

                if (handbrake)
                {
                    rearBrake = fullBrake * 0.65f;
                    frontBrake = Mathf.Max(frontBrake, 300f * brakeScale);
                }

                float downforce = Mathf.Abs(ForwardSpeed) * Spec.mass * 0.018f;
                Body.AddForce(-transform.up * downforce, ForceMode.Force);
            }

            if(tuning!=null&&(!tuning.IgnitionLive||tuning.Litres<=0))motorTorque=0;
            motorTorque=ThroughClutch(motorTorque,throttle,dt);
            if(active&&tuning!=null){
                tuning.AccrueWear(Mathf.Abs(ForwardSpeed)*dt,Mathf.Abs(throttle),handbrake?1:frontBrake>0?.8f:0,ClutchSlip,Mathf.Clamp01(Mathf.Abs(CurrentSteer)/30));
                float rough=Mathf.Abs(Body.angularVelocity.x)+Mathf.Abs(Body.angularVelocity.z);
                if(rough>.65f)tuning.StressCycle(Mathf.Min(rough,3)*dt*.0025f);
                motorTorque*=1-.27f*tuning.bearingWear;
            }
            MountStep(motorTorque,dt);
            if(tuning!=null)motorTorque*=tuning.MountDrive;
            if (bike)
            {
                // Index 0 is the front wheel, index 1 is the rear wheel.
                wheels[0].steerAngle = CurrentSteer;
                wheels[0].motorTorque = 0f;
                wheels[1].motorTorque = motorTorque;
                wheels[0].brakeTorque = frontBrake;
                wheels[1].brakeTorque = rearBrake;
            }
            else
            {
                // Front wheels: index 0 (FL), 1 (FR). Rear wheels: index 2 (RL), 3 (RR).
                float toe=.1f*(tuning?.toeSteps??0);
                wheels[0].steerAngle = CurrentSteer+toe;
                wheels[1].steerAngle = CurrentSteer-toe;
                if(tuning!=null){
                    wheels[0].steerAngle+=tuning.ArmBias(0);
                    wheels[1].steerAngle+=tuning.ArmBias(1);
                    wheels[2].steerAngle=tuning.ArmBias(2);
                    wheels[3].steerAngle=tuning.ArmBias(3);
                    if(active&&Mathf.Abs(ForwardSpeed)>4)for(int k=0;k<4;k++){
                        if(wheels[k].GetGroundHit(out WheelHit shock)&&shock.force>Body.mass*Physics.gravity.magnitude*2.4f&&tuning.CornerDamping(k)==1){
                            tuning.failedDampers|=1<<k;TuneSprings();
                        }
                    }
                }

                wheels[0].motorTorque = motorTorque * Spec.frontDrive;
                wheels[1].motorTorque = motorTorque * Spec.frontDrive;
                float split=active&&tuning!=null?tuning.AxleTransfer(wheels[2].rpm,wheels[3].rpm,motorTorque):0;
                wheels[2].motorTorque = motorTorque-split;
                wheels[3].motorTorque = motorTorque+split;

                wheels[0].brakeTorque = frontBrake;
                wheels[1].brakeTorque = frontBrake;
                wheels[2].brakeTorque = rearBrake;
                wheels[3].brakeTorque = rearBrake;
            }

            // Lower rear lateral grip under handbrake so the back can step out.
            float traction=(1-MudResistance*.62f)*(1-.46f*SnowCover)*(1-.4f*(tuning?.treadWear??0));
            bool braking=active&&(frontBrake>0f||handbrake);
            float longitudinal = braking
                ? Mathf.Min(traction, Mathf.Max(.25f, 1f - .30f * SurfaceWetness - .58f * MudResistance))
                : traction;
            if(active&&MudResistance>0){
                var planar=Vector3.ProjectOnPlane(Body.velocity,Vector3.up);
                Body.AddForce(-planar*Physics.gravity.magnitude*(braking ? .018f : .105f)*MudResistance,ForceMode.Acceleration);
            }
            foreach(var wheel in wheels){
                var curve=wheel.forwardFriction;
                if(Mathf.Abs(curve.stiffness-longitudinal)>.001f){curve.stiffness=longitudinal;wheel.forwardFriction=curve;}
            }
            float frontGrip=traction*(bike||tuning==null?1:tuning.FrontGrip(CurrentSteer));
            SetSidewaysStiffness(wheels[0],frontGrip);
            if(!bike)SetSidewaysStiffness(wheels[1],frontGrip);
            float rearStiffness = (handbrake && active) ? (bike ? 0.8f : 0.62f) : 1f;
            if (bike)
            {
                SetSidewaysStiffness(wheels[1], rearStiffness*traction);
            }
            else
            {
                SetSidewaysStiffness(wheels[2], rearStiffness*traction);
                SetSidewaysStiffness(wheels[3], rearStiffness*traction);
            }
        }

        private void LateUpdate()
        {
            if (wheels == null || visual == null)
            {
                return;
            }

            // The motorcycle leans into turns. The wheels keep their own world pose below.
            if (Spec.twoWheeler && visual.Root != null)
            {
                float speedRatio = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / Mathf.Max(1f, Spec.topSpeed));
                float targetLean = -CurrentSteer * Mathf.Lerp(0.15f, 0.75f, speedRatio);
                lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-8f * Time.deltaTime));
                visual.Root.localRotation = Quaternion.Euler(0f, 0f, lean);
            }

            for (int i = 0; i < wheels.Length && i < visual.WheelRoots.Count; i++)
            {
                Vector3 position;
                Quaternion rotation;
                wheels[i].GetWorldPose(out position, out rotation);
                if(project){
                    if(!Spec.twoWheeler&&i<2&&tuning!=null){
                        float tilt=(i==0?1:-1)*tuning.camberSteps*.5f+Mathf.Sin(CurrentSteer*Mathf.Deg2Rad)*tuning.casterSteps*.5f;
                        rotation=Quaternion.AngleAxis(tilt,transform.forward)*rotation;
                    }
                    project.wheels[i].SetPositionAndRotation(position+transform.TransformDirection(project.offsets[i]),rotation);
                    project.wheels[i].localScale=Vector3.one*wheels[i].radius/Spec.wheelRadius;
                    bool contact=wheels[i].GetGroundHit(out WheelHit patch);
                    project.FlexTire(i,contact?patch.normal:Vector3.up,contact?patch.force:0,Time.deltaTime);
                }else visual.WheelRoots[i].SetPositionAndRotation(position, rotation);
            }
        }

        private Vector3 WheelPosition(int index, float radius)
        {
            if (Spec.twoWheeler)
            {
                float z = index == 0 ? Spec.wheelBase * 0.5f : -Spec.wheelBase * 0.5f;
                return new Vector3(0f, radius, z);
            }
            float x = (index == 0 || index == 2) ? -Spec.track * 0.5f : Spec.track * 0.5f;
            float wheelZ = (index == 0 || index == 1) ? Spec.wheelBase * 0.5f : -Spec.wheelBase * 0.5f;
            return new Vector3(x, radius, wheelZ);
        }

        private static WheelFrictionCurve MakeFriction(float extremumSlip, float extremumValue, float asymptoteSlip, float asymptoteValue)
        {
            WheelFrictionCurve curve = new WheelFrictionCurve();
            curve.extremumSlip = extremumSlip;
            curve.extremumValue = extremumValue;
            curve.asymptoteSlip = asymptoteSlip;
            curve.asymptoteValue = asymptoteValue;
            curve.stiffness = 1f;
            return curve;
        }

        private static void SetSidewaysStiffness(WheelCollider wheel, float stiffness)
        {
            WheelFrictionCurve curve = wheel.sidewaysFriction;
            if (Mathf.Abs(curve.stiffness - stiffness) > 0.01f)
            {
                curve.stiffness = stiffness;
                wheel.sidewaysFriction = curve;
            }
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


