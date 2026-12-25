using UnityEngine;

namespace JunkyardGarage
{
    public enum CameraMode
    {
        Menu,
        Foot,
        CarThird,
        CarFirst
    }

    /// <summary>One camera with four modes: title orbit, on foot, chase car, and in-car view.</summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        private const int CameraMask = ~((1 << GameBalance.PlayerLayer) | (1 << GameBalance.CarLayer));

        private Camera cam;
        private PlayerController player;
        private VehicleController car;
        private VehicleSpec spec;

        private CameraMode mode = CameraMode.Menu;
        public bool RecoveryView;
        bool? footChoice;
        public bool FootFirst=>footChoice??RecoveryView;
        public void ToggleFootCamera(){
            footChoice=!FootFirst;
            snapNext=true;
        }
        Transform footVisual;
        private float footYaw;
        private float footPitch = 12f;
        private float followYaw;
        private float orbitYaw,orbitPitch;
        private static bool Looking => Time.timeScale>0 && Cursor.lockState==CursorLockMode.Locked && Input.GetMouseButton(1);
        private static float LookAxis(string axis)=>Input.GetAxisRaw(axis)*PlayerPrefs.GetFloat("JG.look",1);
        private Vector3 smoothVelocity;
        private bool snapNext = true;
        private bool carFirstHidden;

        public float FootYaw
        {
            get { return footYaw; }
        }

        public CameraMode Mode
        {
            get { return mode; }
        }

        public void Initialize(Camera cameraComponent, PlayerController playerController, VehicleController carController, VehicleSpec vehicleSpec)
        {
            cam = cameraComponent;
            player = playerController;
            car = carController;
            spec = vehicleSpec;

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = Mat.Hex("#7fb5df");
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 510f;
            cam.fieldOfView = 52f;
            cam.allowHDR = true;
            cam.allowMSAA = true;

            SetMode(CameraMode.Menu);
        }

        /// <summary>Points the camera at a new vehicle object (after buying or swapping).</summary>
        public void SetVehicle(VehicleController carController, VehicleSpec vehicleSpec)
        {
            car = carController;
            spec = vehicleSpec;
            followYaw = car != null ? car.transform.eulerAngles.y : 0f;
            snapNext = true;
            carFirstHidden = mode == CameraMode.CarFirst;
            if (car != null && carFirstHidden)
            {
                car.SetFirstPersonCamera(true);
            }
        }

        public void SetFootYaw(float yaw)
        {
            footYaw = yaw;
        }

        public void SetMode(CameraMode newMode)
        {
            if (mode == CameraMode.CarFirst && newMode != CameraMode.CarFirst)
            {
                footPitch = 12f;
            }

            orbitYaw=orbitPitch=glance=tilt=0;
            mode = newMode;
            snapNext = true;

            if (newMode == CameraMode.CarThird && car != null)
            {
                followYaw = car.transform.eulerAngles.y;
            }

            bool hideCabin = newMode == CameraMode.CarFirst;
            if (car != null && hideCabin != carFirstHidden)
            {
                carFirstHidden = hideCabin;
                car.SetFirstPersonCamera(hideCabin);
            }
        }

        public void ToggleCarCamera()
        {
            if (mode == CameraMode.CarThird)
            {
                SetMode(CameraMode.CarFirst);
            }
            else if (mode == CameraMode.CarFirst)
            {
                SetMode(CameraMode.CarThird);
            }
        }

        private void Update()
        {
            if (mode != CameraMode.Foot || player == null)
            {
                return;
            }
            if (!Looking)
            {
                return;
            }

            footYaw += Input.GetAxisRaw("Mouse X") * PlayerPrefs.GetFloat("JG.look",1) * 2.4f;
            footPitch = Mathf.Clamp(footPitch - Input.GetAxisRaw("Mouse Y") * PlayerPrefs.GetFloat("JG.look",1) * 2.0f, -25f, 60f);
        }

        private void LateUpdate()
        {
            if (cam == null)
            {
                return;
            }

            switch (mode)
            {
                case CameraMode.Menu:
                    UpdateMenu();
                    break;
                case CameraMode.Foot:
                    UpdateFoot();
                    break;
                case CameraMode.CarThird:
                    UpdateCarThird();
                    break;
                case CameraMode.CarFirst:
                    UpdateCarFirst();
                    break;
            }

            snapNext = false;
        }

        private void UpdateMenu()
        {
            float angle = 0.8f + Time.unscaledTime * 0.035f;
            Vector3 focus = new Vector3(0f, 5f, 0f);
            Vector3 position = new Vector3(Mathf.Sin(angle) * 60f, 29f, Mathf.Cos(angle) * 60f);
            Vector3 direction = (focus - position).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 lookTarget = focus - right * 9.5f;

            transform.position = position;
            transform.rotation = Quaternion.LookRotation(lookTarget - position, Vector3.up);
            cam.fieldOfView = 50f;
        }

        private void UpdateFoot()
        {
            if (player == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            Quaternion rotation = Quaternion.Euler(footPitch, footYaw, 0f);
            if(!footVisual)footVisual=player.transform.Find("Visual");
            if(footVisual&&footVisual.gameObject.activeSelf==FootFirst)footVisual.gameObject.SetActive(!FootFirst);
            if(FootFirst){
                cam.fieldOfView=75f;
                transform.SetPositionAndRotation(player.transform.position+Vector3.up*1.59f,rotation);
                smoothVelocity=Vector3.zero;
                return;
            }
            // Keep the shoulder offset and cast radius inside the CharacterController's clearance
            // so the cast never starts inside a wall the player is touching.
            Vector3 pivot = player.transform.position + Vector3.up * 1.55f + rotation * Vector3.right * 0.15f;
            Vector3 direction = -(rotation * Vector3.forward);
            float distance = 4.6f;
            Vector3 desired = pivot + direction * distance;

            RaycastHit hit;
            if (Physics.SphereCast(pivot, 0.16f, direction, out hit, distance, CameraMask, QueryTriggerInteraction.Ignore))
            {
                desired = pivot + direction * Mathf.Max(1.0f, hit.distance - 0.05f);
            }
            if (desired.y < 0.35f)
            {
                desired.y = 0.35f;
            }

            if (snapNext)
            {
                transform.position = desired;
                smoothVelocity = Vector3.zero;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref smoothVelocity, 0.05f, 100f, dt);
            }

            Vector3 lookTarget = pivot + rotation * Vector3.forward * 2f + rotation * Vector3.right * 0.15f;
            transform.rotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            cam.fieldOfView = 60f;
        }

        private void UpdateCarThird()
        {
            if (car == null || spec == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            float targetYaw = car.transform.eulerAngles.y;
            if (dt > 0f)
            {
                followYaw = Mathf.LerpAngle(followYaw, targetYaw, 1f - Mathf.Exp(-4.5f * dt));
            }
            else if (snapNext)
            {
                followYaw = targetYaw;
            }

            Quaternion yawRotation = Quaternion.Euler(0f, followYaw, 0f);
            float back = Mathf.Max(4.8f, spec.cameraBack);
            float height = Mathf.Max(2.0f, spec.cameraHeight); bool towing=GameManager.Instance&&GameManager.Instance.Towing; if(towing){back=18.8f;height=9.4f;}
            float speedLift = Mathf.Clamp01(Mathf.Abs(car.ForwardSpeed) / 30f);

            Vector3 lookTarget = car.transform.position + Vector3.up * 1.15f + yawRotation * Vector3.forward * (towing?-4f:1f);
            Vector3 desired = car.transform.position + yawRotation * new Vector3(towing?5f:0f, height + speedLift * 0.4f, -back);

            if(Looking){
                orbitYaw=Mathf.DeltaAngle(0,orbitYaw+LookAxis("Mouse X")*2.6f);
                orbitPitch=Mathf.Clamp(orbitPitch-LookAxis("Mouse Y")*2.1f,-18f,54f);
            }else if(dt>0){
                orbitYaw=Mathf.MoveTowards(orbitYaw,0,dt*225f);
                orbitPitch=Mathf.MoveTowards(orbitPitch,0,dt*130f);
            }
            // Rotate the chase arm about the vehicle before casting for walls.
            if(orbitYaw!=0||orbitPitch!=0){
                var center=car.transform.position+Vector3.up*1.15f;
                var turn=Quaternion.AngleAxis(orbitYaw,Vector3.up)*
                    Quaternion.AngleAxis(orbitPitch,yawRotation*Vector3.right);
                desired=center+turn*(desired-center);
                lookTarget=Vector3.Lerp(lookTarget,center,Mathf.Clamp01((Mathf.Abs(orbitYaw)+Mathf.Abs(orbitPitch))/40));
            }
            float distance = Vector3.Distance(lookTarget, desired);
            if (distance > 0.01f)
            {
                Vector3 direction = (desired - lookTarget) / distance;
                RaycastHit hit;
                if (Physics.SphereCast(lookTarget, 0.25f, direction, out hit, distance, CameraMask, QueryTriggerInteraction.Ignore))
                {
                    desired = lookTarget + direction * Mathf.Max(1.6f, hit.distance - 0.05f);
                }
            }
            if (desired.y < 0.55f)
            {
                desired.y = 0.55f;
            }

            if (snapNext)
            {
                transform.position = desired;
                smoothVelocity = Vector3.zero;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref smoothVelocity, 0.07f, 100f, dt);
            }

            transform.rotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            cam.fieldOfView = Mathf.Lerp(62f, 67f, speedLift);
        }

        private float glance, tilt;
        private void UpdateCarFirst()
        {
            if (car == null)
            {
                return;
            }

            Vector3 desired = car.transform.TransformPoint(new Vector3(spec.eyeSide, spec.eyeHeight, spec.eyeForward));
            if(Time.timeScale>0){
                if(Looking){
                    glance=Mathf.Clamp(glance+LookAxis("Mouse X")*2.6f,-168,168);
                    tilt=Mathf.Clamp(tilt-LookAxis("Mouse Y")*2.6f,-58,78);
                }else{glance=Mathf.MoveTowards(glance,0,Time.deltaTime*300);tilt=Mathf.MoveTowards(tilt,0,Time.deltaTime*240);}
            }
            Quaternion desiredRotation=car.transform.rotation*Quaternion.Euler(tilt+7f,glance+car.CurrentSteer*.16f,0);
            transform.SetPositionAndRotation(desired, desiredRotation);
            cam.fieldOfView = 79f;
        }
    }
}



