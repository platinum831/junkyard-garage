using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JunkyardGarage
{
    /// <summary>Owns the game loop and connects the town, car, jobs, saving, and UI.</summary>
    public sealed partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public SaveData Data { get; private set; }
        public GameMode Mode { get; private set; }
        public VehicleSpec Spec { get; private set; }
        public VehicleController Car { get; private set; }
        public PlayerController Player { get; private set; }
        public CameraDirector Cam { get; private set; }
        public DayNightCycle Sky { get; private set; }
        public JobMarker Marker { get; private set; }
        public UIManager UI { get; private set; }

        public bool IsDriving
        {
            get { return driving; }
        }

        public string PromptText { get; private set; }
        public string ObjectiveTitle { get; private set; }
        public string ObjectiveText { get; private set; }

        private bool driving;
        private GameMode howToReturn = GameMode.MainMenu;
        private float autosaveTimer = 20f;
        private const float AutosaveInterval = 20f;
        private Camera camComponent;

        private void Awake()
        {
            Instance = this;
            GameKeys.Close();GameKeys.Reload();
            for(int i=0;i<Mix.Length;i++)Mix[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(MixKeys[i],1));
            AudioListener.volume=Mix[0];
            if(PlayerPrefs.HasKey("JG.fullscreen"))SetDisplay(DisplayIndex);

            QualitySettings.vSyncCount = 1;
            QualitySettings.pixelLightCount = 8;
            QualitySettings.shadowDistance = 85f;
            QualitySettings.antiAliasing = 4;
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;

            Data = SaveData.CreateNew();
            PromptText = "";
            ObjectiveTitle = "NO JOB";
            ObjectiveText = "Press Tab to open the Job Board.";

            Mat.Reset();
            UIFactory.Init();

            Material windowMaterial = Mat.Unlit(Mat.Hex("#182633"));
            Material lampMaterial = Mat.Unlit(Mat.Hex("#494a45"));
            GameObject townGo = new GameObject("Town");
            townGo.transform.SetParent(transform, false);
            List<Light> streetLights;
            WorldBuilder.Build(townGo.transform, windowMaterial, lampMaterial, out streetLights);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camComponent = cam;

            GameObject skyGo = new GameObject("Sky");
            skyGo.transform.SetParent(transform, false);
            Sky = skyGo.AddComponent<DayNightCycle>();
            Sky.Initialize(cam, windowMaterial, lampMaterial, streetLights.ToArray());

            Spec = VehicleCatalog.Get(Data.vehicleIndex);
            SpawnCar();

            GameObject playerGo = new GameObject("Mechanic");
            playerGo.transform.SetParent(transform, false);
            Player = playerGo.AddComponent<PlayerController>();
            Player.Build();

            Cam = camGo.AddComponent<CameraDirector>();
            Player.SetCamera(Cam);
            Cam.Initialize(cam, Player, Car, Spec);

            GameObject markerGo = new GameObject("JobMarker");
            markerGo.transform.SetParent(transform, false);
            Marker = markerGo.AddComponent<JobMarker>();
            Marker.Build();

            GameObject uiGo = new GameObject("UI");
            uiGo.transform.SetParent(transform, false);
            UI = uiGo.AddComponent<UIManager>();
            UI.Initialize(this);

            ScreenshotHelper shots = gameObject.AddComponent<ScreenshotHelper>();
            shots.Initialize(this);

            SetUpTitleScene();
        }

        private void SetUpTitleScene()
        {
            driving = false;
            Car.IsDriven = false;
            Car.SetControlEnabled(false);
            Player.SetControlEnabled(false);

            Car.ApplyState(Data.car);
            Sky.Apply(Data.hour);
            if(entrant!=null)FinishStrip("Run cancelled");
            StoreTrailer();Car.Teleport(BaySpawn(), GameBalance.BayYaw);
            Player.Teleport(GroundPoint(GameBalance.PlayerStart.x, GameBalance.PlayerStart.z), 0f);
            Cam.SetFootYaw(0f);
            Cam.SetMode(CameraMode.Menu);
            RefreshJobMarker();
            UpdateObjective();

            Mode = GameMode.MainMenu;
            Time.timeScale = 0f;
            SetCursorLocked(false);
            UI.ShowMode(GameMode.MainMenu);
        }

        internal static readonly string[] MixNames={"Master","Engine","Tools & effects","Workshop","Welding"};
        static readonly string[] MixKeys={"JG.volume","JG.engineGain","JG.toolGain","JG.roomGain","JG.weldGain"};
        internal readonly float[] Mix={1,1,1,1,1};
        internal void AdjustMix(int i,float value){
            Mix[i]=Mathf.Clamp01(value);
            if(i==0)AudioListener.volume=Mix[i];
            if(shopAudio)shopAudio.volume=Mix[2];
            if(compressor)compressor.volume=.085f*Mix[3];
            PlayerPrefs.SetFloat(MixKeys[i],Mix[i]);
        }
        // Preserve the old fullscreen preference (1 was borderless).
        internal int DisplayIndex=>Mathf.Clamp(PlayerPrefs.GetInt("JG.fullscreen",Screen.fullScreenMode==FullScreenMode.ExclusiveFullScreen?2:Screen.fullScreen?1:0),0,2);
        internal string DisplayName=>Screen.fullScreenMode==FullScreenMode.ExclusiveFullScreen?"Exclusive fullscreen":Screen.fullScreen?DisplayIndex==2?"Borderless (fallback)":"Fullscreen windowed":"Windowed";
        void SetDisplay(int mode){
            if(Application.isEditor)return;
            int w=Display.main.systemWidth,h=Display.main.systemHeight;
            var style=mode==2?FullScreenMode.ExclusiveFullScreen:mode==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            Screen.SetResolution(mode==0?Mathf.Min(1440,w*9/10):w,mode==0?Mathf.Min(900,h*9/10):h,style);
        }
        internal void ToggleDisplay(){
            int next=(DisplayIndex+1)%3;
            PlayerPrefs.SetInt("JG.fullscreen",next);PlayerPrefs.Save();SetDisplay(next);
        }
        ProjectCar lastEngineFailure;
        private void Update()
        {
            if(GameKeys.editing){ReadKeyboard();return;}
            if(GameKeys.Down(KeyCode.F11))ToggleDisplay();
            if(Input.GetMouseButtonUp(0)&&(Mode==GameMode.Paused||Mode==GameMode.Business))PlayerPrefs.Save();
            if (Mode == GameMode.Playing)
            {
                if (BusinessInput()) return;
                EarthTick();
                UpdatePlaying();
                return;
            }

            if(Mode==GameMode.Setup||Mode==GameMode.Business){PanelInput();return;}
            if (!GameKeys.Down(KeyCode.Escape))
            {
                return;
            }

            if (Mode == GameMode.Garage || Mode == GameMode.Jobs)
            {
                ClosePanel();
            }
            else if (Mode == GameMode.Paused)
            {
                Resume();
            }
            else if (Mode == GameMode.HowToPlay)
            {
                CloseHowToPlay();
            }
        }

        private void UpdatePlaying()
        {
            if (GameKeys.Down(KeyCode.Escape))
            {
                OpenPause();
                return;
            }
            if (haul<0 && entrant==null && GameKeys.Down(KeyCode.Tab))
            {
                OpenJobs();
                return;
            }
            if (GameKeys.Down(KeyCode.C))
            {
                if(driving)Cam.ToggleCarCamera();
                else {
                    Cam.ToggleFootCamera();
                    UI.ShowToast(Cam.FootFirst?"First person":"Third person",2);
                }
            }
            if (entrant==null && GameKeys.Down(KeyCode.F))
            {
                ToggleVehicle();
            }
            if (haul<0 && entrant==null && GameKeys.Down(KeyCode.E))
            {
                TryInteract();
                if (Mode != GameMode.Playing)
                {
                    return;
                }
            }
            if (GameKeys.Down(KeyCode.F5))
            {
                SaveProgress(true);
            }

            float dt = Time.deltaTime;
            Y?.AwakeHours(dt*24f/GameBalance.DayLengthSeconds);
            AdvanceClock(dt);
            UpdateJob(dt);

            var motor=Y?.Active;
            if(motor==null||!motor.EngineDead)lastEngineFailure=null;
            else if(driving&&haul<0&&lastEngineFailure!=motor){
                lastEngineFailure=motor;SaveProgress(false);
                UI.ShowToast("Engine stopped / "+motor.Build.Status+". Return to My bays for a rebuild.",6);
            }
            if(driving&&haul<0&&motor!=null&&motor.runInStage!=0&&Car.ControlEnabled){
                bool gas=GameKeys.Held(KeyCode.W)||GameKeys.Held(KeyCode.UpArrow);
                bool brake=GameKeys.Held(KeyCode.Space)||GameKeys.Held(KeyCode.S)||GameKeys.Held(KeyCode.DownArrow);
                if(motor.RunIn(dt,Car.ForwardSpeed,Car.EngineRpm,gas,brake)){
                    SaveProgress(false);
                    UI.ShowToast(motor.runInStage==0?"Break-in complete. Full torque restored.":motor.RunInHint,3);
                }
            }
            autosaveTimer -= dt;
            if (autosaveTimer <= 0f)
            {
                autosaveTimer = AutosaveInterval;
                SaveProgress(false);
            }

            Sky.Apply(Data.hour);
            Car.SetHeadlights(Sky.IsLightsOn);
            UpdatePrompt();
            UpdateObjective();
            UI.RefreshHud();
        }

        // ---------- Game flow ----------

        public bool HasVehicle => Data?.yard?.Active!=null || (Data?.vehicles!=null && Data.vehicles[Data.vehicleIndex].owned);
        public void StartNewGame() => StartCareer(1,20000);

        public void StartCareer(int difficulty,int target)
        {
            Data = SaveData.CreateNew();
            Spec = VehicleCatalog.Get(Data.vehicleIndex);
            SpawnCar();
            builtDay=-1;
            Data.yard=YardEconomy.Start(Data,difficulty,target);
            EnterGameplay(false);
            SaveProgress(false);
            UI.ShowToast("On foot. Press B to buy a wreck or take a customer job.", 4.5f);
        }

        public void ContinueGame()
        {
            SaveData loaded = SaveSystem.Load();
            if (loaded == null)
            {
                StartNewGame();
                return;
            }
            builtDay=-1;
            Data = loaded;
            if(Data.yard==null || Data.yard.slots<1)Data.yard=new YardEconomy{day=Data.day,slots=1,covered=true,message="Welcome back. Press B to manage your garage."};
            if(Data.yard.serial==0)Data.yard.Refresh();
            if(Data.yard.cores==null||Data.yard.cores.Length!=14)System.Array.Resize(ref Data.yard.cores,14);
            if(Data.yard.spares==null||Data.yard.spares.Length!=14)System.Array.Resize(ref Data.yard.spares,14);
            Spec = VehicleCatalog.Get(Data.vehicleIndex);
            SpawnCar();
            EnterGameplay(Data.wasDriving);
            UI.ShowToast("Save loaded.", 2.5f);
        }

        /// <summary>Replaces the vehicle in the bay with the one in Spec.</summary>
        private void SpawnCar()
        {
            if(haul>=0){
                if(parkedMachine)Destroy(parkedMachine.gameObject);
                haul=-1;parkedMachine=null;bedAngle=0;
            }
            StoreTrailer();
            if (Car != null)
            {
                Destroy(Car.gameObject);
                Car = null;
            }
            GameObject carGo = new GameObject(Spec.displayName);
            carGo.transform.SetParent(transform, false);
            Car = carGo.AddComponent<VehicleController>();
            if(Data.yard?.Active!=null) PrepareProject(Data.yard.Active);
            else Car.Build(Spec, Data.car);
            // Keep the inactive controller for camera and save references.
            carGo.SetActive(HasVehicle);
            if (Cam != null)
            {
                Cam.SetVehicle(Car, Spec);
            }
        }

        private void EnterGameplay(bool startInCar)
        {
            Time.timeScale = 1f;
            Mode = GameMode.Playing;

            Car.ApplyState(Data.car);
            Sky.Apply(Data.hour);
            Car.Teleport(new Vector3(Data.carX, 0.06f, Data.carZ), Data.carYaw);

            EnsureDriveBays();
            Physics.SyncTransforms();
            RestoreDoor(townBay,Y.bayOpen);
            if(Y.heavyYard)RestoreDoor(worksBay,Y.worksOpen);
            if (HasVehicle && startInCar && Y.Active?.Incomplete != true)
            {
                driving = true;
                Data.wasDriving = true;
                Car.IsDriven = true;
                Car.SetControlEnabled(true);
                Player.gameObject.SetActive(false);
                Player.SetControlEnabled(false);
                Cam.SetMode(CameraMode.CarThird);
            }
            else
            {
                driving = false;
                Data.wasDriving = false;
                Car.IsDriven = false;
                Car.SetControlEnabled(false);
                Vector3 playerPos = GroundPoint(Data.playerX, Data.playerZ);
                Player.gameObject.SetActive(true);
                Player.Teleport(playerPos, Data.playerYaw);
                Player.SetControlEnabled(true);
                Cam.SetFootYaw(Data.playerYaw);
                Cam.SetMode(CameraMode.Foot);
            }

            SetCursorLocked(true);
            RefreshJobMarker();
            Car.SetHeadlights(Sky.IsLightsOn);
            UpdatePrompt();
            UpdateObjective();
            UI.ShowMode(GameMode.Playing);
            UI.RefreshHud();
            autosaveTimer = AutosaveInterval;
        }

        private void PauseForPanel()
        {
            Time.timeScale = 0f;
            SetCursorLocked(false);
            Player.SetControlEnabled(false);
            Car.SetControlEnabled(false);
        }

        private void ResumeGameplay()
        {
            Time.timeScale = 1f;
            Mode = GameMode.Playing;
            SetCursorLocked(true);
            if (driving)
            {
                Car.SetControlEnabled(true);
                Player.SetControlEnabled(false);
            }
            else
            {
                Car.SetControlEnabled(false);
                Player.SetControlEnabled(true);
            }
            Sky.Apply(Data.hour);
            Car.SetHeadlights(Sky.IsLightsOn);
            UpdatePrompt();
            UpdateObjective();
            UI.ShowMode(GameMode.Playing);
            UI.RefreshHud();
        }

        public void OpenGarage()
        {
            Mode = GameMode.Garage;
            PauseForPanel();
            UI.ShowMode(GameMode.Garage);
        }

        public void OpenJobs()
        {
            Mode = GameMode.Jobs;
            PauseForPanel();
            UI.ShowMode(GameMode.Jobs);
        }

        public void ClosePanel()
        {
            if (Mode != GameMode.Garage && Mode != GameMode.Jobs)
            {
                return;
            }
            SaveProgress(false);
            ResumeGameplay();
        }

        public void OpenPause()
        {
            SaveProgress(false);
            Mode = GameMode.Paused;
            PauseForPanel();
            UI.ShowMode(GameMode.Paused);
        }

        public void Resume()
        {
            if (Mode != GameMode.Paused)
            {
                return;
            }
            SaveProgress(false);
            ResumeGameplay();
        }

        public void ResetCarToBay()
        {
            if(!HasVehicle){ResumeGameplay();UI.ShowToast("No vehicle to reset. Press B to shop.",3);return;}
            if(entrant!=null)FinishStrip("Run cancelled");
            StoreTrailer();Car.Teleport(BaySpawn(), GameBalance.BayYaw);
            if (!driving)
            {
                Player.Teleport(GroundPoint(GameBalance.PlayerStart.x, GameBalance.PlayerStart.z), 0f);
                Cam.SetFootYaw(0f);
            }
            ResumeGameplay();
            Cam.SetMode(driving ? CameraMode.CarThird : CameraMode.Foot);
            SaveProgress(false);
            UI.ShowToast("Car reset to Bay 01.", 3f);
        }

        public void OpenHowToPlay()
        {
            howToReturn = Mode;
            Mode = GameMode.HowToPlay;
            Time.timeScale = 0f;
            SetCursorLocked(false);
            UI.ShowMode(GameMode.HowToPlay);
        }

        public void CloseHowToPlay()
        {
            if (Mode != GameMode.HowToPlay)
            {
                return;
            }

            if (howToReturn == GameMode.Playing)
            {
                ResumeGameplay();
                return;
            }
            if (howToReturn == GameMode.Paused)
            {
                Mode = GameMode.Paused;
                UI.ShowMode(GameMode.Paused);
            }
            else
            {
                Mode = GameMode.MainMenu;
                SetCursorLocked(false);
                Cam.SetMode(CameraMode.Menu);
                UI.ShowMode(GameMode.MainMenu);
            }
        }

        public void ReturnToTitle()
        {
            if(entrant!=null)FinishStrip("Run cancelled");
            SaveProgress(false);
            Mode = GameMode.MainMenu;
            Time.timeScale = 0f;
            driving = false;
            Car.IsDriven = false;
            Car.SetControlEnabled(false);
            Player.SetControlEnabled(false);
            SetCursorLocked(false);
            Cam.SetMode(CameraMode.Menu);
            UI.ShowMode(GameMode.MainMenu);
        }

        public void QuitGame()
        {
            if (Mode != GameMode.MainMenu)
            {
                SaveProgress(false);
            }
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Vehicles ----------

        public void BuyVehicle(int index)
        {
            if (Mode != GameMode.Garage || Data == null || Data.vehicles == null)
            {
                return;
            }
            index = Mathf.Clamp(index, 0, VehicleCatalog.Count - 1);
            VehicleSlot slot = Data.vehicles[index];
            if (slot.owned)
            {
                return;
            }

            VehicleSpec spec = VehicleCatalog.Get(index);
            if (Data.money < spec.price)
            {
                UI.ShowToast("Not enough cash for " + spec.displayName + ".", 2f);
                return;
            }

            Data.money -= spec.price;
            slot.owned = true;
            SelectVehicle(index);
            UI.ShowToast(spec.displayName + " bought for " + GameBalance.FormatMoney(spec.price) + " and parked in Bay 01.", 3.8f);
        }

        /// <summary>Moves an owned vehicle into Bay 01. Each vehicle keeps its own state.</summary>
        public void SelectVehicle(int index)
        {
            if (Mode != GameMode.Garage || Data == null || Data.vehicles == null)
            {
                return;
            }
            index = Mathf.Clamp(index, 0, VehicleCatalog.Count - 1);
            VehicleSlot slot = Data.vehicles[index];
            if (!slot.owned || (index == Data.vehicleIndex && Car.gameObject.activeSelf))
            {
                return;
            }

            // Store the current vehicle before the swap.
            Data.vehicles[Data.vehicleIndex].state = Data.car;
            Data.vehicleIndex = index;
            Data.car = slot.state;
            Spec = VehicleCatalog.Get(index);

            // The player always ends up on foot beside the bay after a swap.
            driving = false;
            Data.wasDriving = false;
            Player.gameObject.SetActive(true);
            Player.SetControlEnabled(false);

            SpawnCar();
            Car.ApplyState(Data.car);
            if(entrant!=null)FinishStrip("Run cancelled");
            StoreTrailer();Car.Teleport(BaySpawn(), GameBalance.BayYaw);
            Car.SetHeadlights(Sky.IsLightsOn);
            Player.Teleport(GroundPoint(GameBalance.PlayerStart.x, GameBalance.PlayerStart.z), 0f);
            Cam.SetFootYaw(0f);
            Cam.SetMode(CameraMode.Foot);

            UpdatePrompt();
            UpdateObjective();
            SaveProgress(false);
            UI.RefreshGarage();
            UI.ShowToast(Spec.displayName + " is in Bay 01.", 2.6f);
        }

        // ---------- Garage actions ----------

        public void RepairPart(int part)
        {
            if (Mode != GameMode.Garage || part < 0 || part >= GameBalance.ConditionCount)
            {
                return;
            }
            int cost = GameBalance.RepairCost(Spec, Data.car, part);
            if (cost <= 0)
            {
                return;
            }
            if (Data.money < cost)
            {
                UI.ShowToast("Not enough cash for that repair.", 2f);
                return;
            }
            Data.money -= cost;
            Data.car.condition[part] = 1f;
            Car.ApplyState(Data.car);
            SaveProgress(false);
            UI.RefreshGarage();
        }

        public void RepairAll()
        {
            if (Mode != GameMode.Garage)
            {
                return;
            }
            int cost = GameBalance.RepairAllCost(Spec, Data.car);
            if (cost <= 0)
            {
                return;
            }
            if (Data.money < cost)
            {
                UI.ShowToast("Not enough cash to repair everything.", 2f);
                return;
            }
            Data.money -= cost;
            for (int i = 0; i < GameBalance.ConditionCount; i++)
            {
                Data.car.condition[i] = 1f;
            }
            Car.ApplyState(Data.car);
            SaveProgress(false);
            UI.RefreshGarage();
        }

        public void UpgradePart(int type)
        {
            if (Mode != GameMode.Garage)
            {
                return;
            }
            int cost = GameBalance.UpgradeCost(Spec, Data.car, type);
            if (cost < 0)
            {
                return;
            }
            if (Data.money < cost)
            {
                UI.ShowToast("Not enough cash for that upgrade.", 2f);
                return;
            }
            int level = GameBalance.GetUpgradeLevel(Data.car, type);
            Data.money -= cost;
            GameBalance.SetUpgradeLevel(Data.car, type, level + 1);
            Car.ApplyState(Data.car);
            SaveProgress(false);
            UI.RefreshGarage();
        }

        public void Repaint(int paintIndex)
        {
            if (Mode != GameMode.Garage || Spec == null)
            {
                return;
            }
            if (paintIndex < 0 || paintIndex >= Spec.paints.Length || paintIndex == Data.car.paintIndex)
            {
                return;
            }
            if (Data.money < GameBalance.PaintCost)
            {
                UI.ShowToast("A repaint costs $40.", 2f);
                return;
            }
            Data.money -= GameBalance.PaintCost;
            Data.car.paintIndex = paintIndex;
            Car.ApplyState(Data.car);
            SaveProgress(false);
            UI.RefreshGarage();
        }

        // ---------- Jobs ----------

        public void AcceptJob(int templateIndex)
        {
            if(!HasVehicle){UI.ShowToast("Get a vehicle before taking a delivery.",3);return;}
            if (Mode != GameMode.Jobs || Data.job.active)
            {
                return;
            }
            JobTemplate template = JobCatalog.Get(templateIndex);
            int index = Mathf.Clamp(templateIndex, 0, JobCatalog.Templates.Length - 1);
            Data.job.active = true;
            Data.job.templateIndex = index;
            Data.job.stage = 0;
            Data.job.timeLeft = template.timeLimit;
            RefreshJobMarker();
            ClosePanel();
            UI.ShowToast("Job accepted. Pick up " + template.cargo + " at " + template.pickupName + ".", 4f);
        }

        public void AbandonJob()
        {
            if (Mode != GameMode.Jobs || !Data.job.active)
            {
                return;
            }
            Data.job.active = false;
            Data.job.stage = 0;
            Data.job.timeLeft = 0f;
            RefreshJobMarker();
            ClosePanel();
            UI.ShowToast("Job abandoned. No pay.", 2.5f);
        }

        private void UpdateJob(float dt)
        {
            if (!Data.job.active)
            {
                return;
            }

            Data.job.timeLeft -= dt;
            if (Data.job.timeLeft <= 0f)
            {
                Data.job.active = false;
                Data.job.stage = 0;
                Data.job.timeLeft = 0f;
                Data.jobsFailed++;
                RefreshJobMarker();
                SaveProgress(false);
                UI.ShowToast("Out of time. The customer cancelled the job.", 3.5f);
                return;
            }

            if (!driving)
            {
                return;
            }

            JobTemplate template = JobCatalog.Get(Data.job.templateIndex);
            Vector3 carPosition = Car.transform.position;

            if (Data.job.stage == 0)
            {
                if (GameBalance.FlatDistance(carPosition, template.pickup) <= GameBalance.JobRadius)
                {
                    Data.job.stage = 1;
                    RefreshJobMarker();
                    SaveProgress(false);
                    UI.ShowToast("Picked up " + template.cargo + ". Deliver to " + template.dropoffName + ".", 3.2f);
                }
            }
            else
            {
                if (GameBalance.FlatDistance(carPosition, template.dropoff) <= GameBalance.JobRadius)
                {
                    int bonus = Mathf.Clamp(Mathf.RoundToInt(Data.job.timeLeft * 0.4f), 0, 45);
                    int total = template.pay + bonus;
                    Data.money += total;
                    if(Data.yard!=null)Data.yard.Check(Data);
                    Data.jobsDone++;
                    Data.reputation++;
                    Data.job.active = false;
                    Data.job.stage = 0;
                    Data.job.timeLeft = 0f;
                    RefreshJobMarker();
                    SaveProgress(false);
                    UI.ShowToast("Job done. " + GameBalance.FormatMoney(total) + " paid (" + GameBalance.FormatMoney(template.pay) + " + " + GameBalance.FormatMoney(bonus) + " tip).", 4.5f);
                }
            }
        }

        private void RefreshJobMarker()
        {
            if (Marker == null)
            {
                return;
            }
            if (!Data.job.active)
            {
                Marker.Hide();
                return;
            }
            JobTemplate template = JobCatalog.Get(Data.job.templateIndex);
            if (Data.job.stage == 0)
            {
                Marker.Show(template.pickup, new Color(0.24f, 0.84f, 1f, 1f));
            }
            else
            {
                Marker.Show(template.dropoff, new Color(1f, 0.64f, 0.16f, 1f));
            }
        }

        private void UpdateObjective()
        {
            if (!Data.job.active)
            {
                ObjectiveTitle = "NO JOB";
                ObjectiveText = "Press Tab to open the Job Board.";
                return;
            }

            JobTemplate template = JobCatalog.Get(Data.job.templateIndex);
            bool pickupStage = Data.job.stage == 0;
            Vector3 target = pickupStage ? template.pickup : template.dropoff;
            Vector3 position = (driving && Car != null) ? Car.transform.position : Player.transform.position;
            int distance = Mathf.RoundToInt(GameBalance.FlatDistance(position, target));

            ObjectiveTitle = template.customer + "  \u00B7  " + template.title;
            ObjectiveText = (pickupStage ? "Pick up " : "Deliver ") + template.cargo
                + (pickupStage ? " at " : " to ") + (pickupStage ? template.pickupName : template.dropoffName)
                + "\n" + distance + " m  \u00B7  Time " + GameBalance.FormatTime(Data.job.timeLeft);
        }

        // ---------- On foot and in the car ----------

        private void ToggleVehicle()
        {
            int truck=NearbyTruck();
            if(truck>=0){BoardTruck(truck);return;}
            if (driving)
            {
                if (Car.SpeedKmh > 10f)
                {
                    UI.ShowToast("Slow down before you get out.", 2.2f);
                    return;
                }
                ExitCar();
            }
            else
            {
                if (GameBalance.FlatDistance(Player.transform.position, Car.transform.position) > GameBalance.EnterCarRadius)
                {
                    UI.ShowToast("Walk closer to " + Spec.displayName + ".", 2f);
                    return;
                }
                EnterCar();
            }
        }

        /// <summary>Puts the player in the active vehicle. Used by the drive key and the preview tour.</summary>
        public void EnterCar()
        {
            // Site trucks belong to West Works and are independent of the active project.
            if(haul<0&&!HasVehicle){UI.ShowToast(Data.yard?.garage?.Count>0?"Press B and choose My bays to drive a vehicle.":"Press B to find your first vehicle.",3);return;}
            if(haul<0&&Data.yard?.Active?.EngineDead==true){UI.ShowToast("Engine failure. Return the vehicle to My bays.",3);return;}
            if(haul<0&&Data.yard?.Active?.Incomplete==true){UI.ShowToast("Finish reassembly in My bays first.",3);return;}
            driving = true;
            Data.wasDriving = true;
            Player.gameObject.SetActive(false);
            Player.SetControlEnabled(false);
            Car.IsDriven = true;
            Car.SetControlEnabled(true);
            Cam.SetMode(CameraMode.CarThird);
            UpdatePrompt();
        }

        private void ExitCar()
        {
            Vector3 exitPoint = FindExitPoint();
            float yaw = Car.transform.eulerAngles.y;

            driving = false;
            Data.wasDriving = false;
            Car.IsDriven = false;
            Car.SetControlEnabled(false);

            Player.gameObject.SetActive(true);
            Player.Teleport(exitPoint, yaw);
            Player.SetControlEnabled(true);
            ParkTruck();
            Cam.SetFootYaw(yaw);
            Cam.SetMode(CameraMode.Foot);
            UpdatePrompt();
            SaveProgress(false);
        }

        private Vector3 FindExitPoint()
        {
            float side = Spec.width * 0.5f + 0.72f;
            Vector3[] locals =
            {
                new Vector3(-side, 0f, 0.15f),
                new Vector3(side, 0f, 0.15f),
                new Vector3(0f, 0f, -(Spec.length * 0.5f + 0.9f))
            };

            for (int i = 0; i < locals.Length; i++)
            {
                Vector3 world = Car.transform.TransformPoint(locals[i]);
                Vector3 point = GroundPoint(world.x, world.z);
                if (!Physics.CheckSphere(point + Vector3.up * 0.85f, 0.30f, GameBalance.DriveMask, QueryTriggerInteraction.Ignore))
                {
                    return point;
                }
            }

            Vector3 fallback = Car.transform.TransformPoint(locals[0]);
            return GroundPoint(fallback.x, fallback.z);
        }

        private void TryInteract()
        {
            if (driving && Car.SpeedKmh > 8f)
            {
                UI.ShowToast("Stop the car before you use that.", 2.2f);
                return;
            }

            Vector3 position = driving ? Car.transform.position : Player.transform.position;
            float dBay = GameBalance.FlatDistance(position, GameBalance.BayZoneCenter);
            float dBoard = GameBalance.FlatDistance(position, GameBalance.BoardPosition);
            bool nearBay = dBay <= GameBalance.BayZoneRadius;
            bool nearBoard = dBoard <= GameBalance.BoardRadius;

            if (!nearBay && !nearBoard)
            {
                UI.ShowToast("Move closer to Bay 01 or the job board.", 2f);
                return;
            }

            if (nearBay && (!nearBoard || dBay <= dBoard))
            {
                if(Data.yard!=null)OpenBusiness(1);else OpenGarage();
            }
            else
            {
                OpenJobs();
            }
        }

        private void UpdatePrompt()
        {
            PromptText = "";
            if(Y!=null&&NearCall()){PromptText="Hold E   Jump start   /   $125";return;}
            var fuelHint=PumpHint();if(fuelHint!=null){PromptText=fuelHint;return;}
            var foundHint=FindPrompt();
            if(foundHint!=null){PromptText=foundHint;return;}
            if(InteriorAction(false))return;
            if(haul>=0){PromptText="Page Up / Page Down   Tip bed     F   Park";return;}
            int truck=NearbyTruck();
            if(truck>=0){PromptText="F   Drive "+TruckName(truck);return;}
            if(Mode==GameMode.Playing&&Y!=null&&Car&&Player){var hint=DriveHint();if(hint!=null){PromptText=hint;return;}}
            int place=Place();
            if(place>=0){
                PromptText=place>=20?"E   Fix leak   +$50":place>=10?"E   "+StopNames[place-10]:"G   Work   /   E   Service   /   F   Drive "+Y.garage[place].Name;
                return;
            }
            if (Mode != GameMode.Playing || Car == null || Player == null)
            {
                return;
            }

            Vector3 position = driving ? Car.transform.position : Player.transform.position;
            bool nearBay = GameBalance.FlatDistance(position, GameBalance.BayZoneCenter) <= GameBalance.BayZoneRadius;
            bool nearBoard = GameBalance.FlatDistance(position, GameBalance.BoardPosition) <= GameBalance.BoardRadius;
            bool nearCar = HasVehicle && !driving && GameBalance.FlatDistance(Player.transform.position, Car.transform.position) <= GameBalance.EnterCarRadius;

            if(!HasVehicle&&nearBay){PromptText="B   Buy a wreck or take a customer job";return;}
            if(driving&&haul<0&&Y?.Active?.EngineDead==true){
                PromptText="Engine failure   /   Coast to a stop. B   My bays > Return to bay";return;
            }
            if(driving&&Y?.Active!=null&&Y.Active.runInStage!=0){
                PromptText=Y.Active.RunInHint+"   /   "+Mathf.RoundToInt(Car.EngineRpm)+" rpm";
                return;
            }
            if (nearCar)
            {
                PromptText = "F  \u2014  Drive " + Spec.displayName;
                if (nearBay)
                {
                    PromptText += "    |    E  \u2014  Bay 01";
                }
                else if (nearBoard)
                {
                    PromptText += "    |    E  \u2014  Job board";
                }
                return;
            }
            if (nearBay)
            {
                PromptText = "E  \u2014  Open Bay 01    /    G   Work on vehicle";
                return;
            }
            if (nearBoard)
            {
                PromptText = "E  \u2014  Open the job board";
            }
        }

        // ---------- Time and saving ----------

        private void AdvanceClock(float dt)
        {
            Data.hour += dt * (24f / GameBalance.DayLengthSeconds);
            if (Data.hour >= 24f)
            {
                Data.hour -= 24f;
                if(Data.yard!=null){
                    bool hadProject=Data.yard.Active!=null;
                    Data.yard.Next(Data);
                    if(hadProject&&Data.yard.Active==null)Dispatch(null,false);
                }else Data.day++;
            }
        }

        private Vector3 BaySpawn()
        {
            return new Vector3(GameBalance.BayPosition.x, 0.06f, GameBalance.BayPosition.z);
        }

        private Vector3 GroundPoint(float x, float z)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(x, 2.5f, z), Vector3.down, out hit, 12f, GameBalance.DriveMask, QueryTriggerInteraction.Ignore))
            {
                return new Vector3(x, hit.point.y + 0.04f, z);
            }
            return new Vector3(x, 0.05f, z);
        }

        private void SyncPoseToData()
        {
            if(haul>=0){
                CaptureTruck();
                Data.wasDriving=false;
                Data.carX=parkedMachine.transform.position.x;Data.carZ=parkedMachine.transform.position.z;
                Data.carYaw=parkedMachine.transform.eulerAngles.y;
                var feet=FindExitPoint();Data.playerX=feet.x;Data.playerZ=feet.z;Data.playerYaw=Car.transform.eulerAngles.y;
                return;
            }
            Data.wasDriving = driving;
            Data.carX = Car.transform.position.x;
            Data.carZ = Car.transform.position.z;
            Data.carYaw = Car.transform.eulerAngles.y;
            if (!driving)
            {
                Data.playerX = Player.transform.position.x;
                Data.playerZ = Player.transform.position.z;
                Data.playerYaw = Player.transform.eulerAngles.y;
            }
        }

        public void SaveProgress(bool notify)
        {
            if(practicing)return;
            if (Data == null || Car == null || Player == null)
            {
                return;
            }
            SyncPoseToData();
            bool ok = SaveSystem.Save(Data);
            if (notify && UI != null)
            {
                UI.ShowToast(ok ? "Game saved." : "Save failed. Check the log for details.", 2.6f);
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}



