using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JunkyardGarage
{
    /// <summary>Builds and updates the HUD, the title screen, pause menu, and guide.</summary>
    public sealed partial class UIManager : MonoBehaviour
    {
        private static readonly Color Ink = Mat.Hex("#101318");
        private static readonly Color Panel = Mat.Hex("#1b2026");
        private static readonly Color Card = Mat.Hex("#252b33");
        private static readonly Color CardLight = Mat.Hex("#333c47");
        private static readonly Color Accent = Mat.Hex("#f28c28");
        private static readonly Color AccentText = Mat.Hex("#1a130b");
        private static readonly Color Cream = Mat.Hex("#f3ead8");
        private static readonly Color Muted = Mat.Hex("#9da8b6");
        private static readonly Color Good = Mat.Hex("#4cc38a");
        private static readonly Color Warn = Mat.Hex("#ffcc4d");
        private static readonly Color Danger = Mat.Hex("#e35b4f");
        private static readonly Color Divider = Mat.Hex("#323a44");
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.68f);

        private const float ToastFade = 0.35f;

        private GameManager game;
        private Transform canvasTransform;

        private GameObject mainMenuRoot;
        private GameObject hudRoot;
        private GameObject garageRoot;
        private GameObject jobsRoot;
        private GameObject pauseRoot;
        private GameObject howToRoot;

        private GameObject toastPanel;
        private CanvasGroup toastGroup;
        private Text toastText;
        private float toastTimer;

        private Text hudMoney;
        private Text hudClock;
        private Text hudObjectiveTitle;
        private Text hudObjectiveText;
        private Text hudCarName;
        private Text hudCarCond;
        private Image hudCarBar;
        private Image hudPromptPanel;
        private RectTransform hudPromptRect;
        private Text hudPromptText;
        private GameObject hudSpeedCard;
        private Text hudSpeedText;
        private Text hudCamText;
        private Text gearReadout, rpmReadout, navTitle, navHint;
        private readonly Image[] tach = new Image[16];
        private static readonly string[] Bearings={"N","NE","E","SE","S","SW","W","NW"};

        private const int GarageTabTune = 0;
        private const int GarageTabVehicles = 1;
        private int garageTab = GarageTabTune;

        public void Initialize(GameManager manager)
        {
            game = manager;
            if (UIFactory.Font == null || UIFactory.RoundedSprite == null)
            {
                UIFactory.Init();
            }

            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasTransform = canvasGo.transform;

            mainMenuRoot = UIFactory.StretchNode(canvasTransform, "MainMenu").gameObject;
            hudRoot = UIFactory.StretchNode(canvasTransform, "HUD").gameObject;
            garageRoot = UIFactory.StretchNode(canvasTransform, "GaragePanel").gameObject;
            jobsRoot = UIFactory.StretchNode(canvasTransform, "JobsPanel").gameObject;
            pauseRoot = UIFactory.StretchNode(canvasTransform, "PausePanel").gameObject;
            howToRoot = UIFactory.StretchNode(canvasTransform, "HowToPanel").gameObject;

            BuildHud();
            BuildToast();

            mainMenuRoot.SetActive(false);
            hudRoot.SetActive(false);
            garageRoot.SetActive(false);
            jobsRoot.SetActive(false);
            pauseRoot.SetActive(false);
            howToRoot.SetActive(false);

            EnsureEventSystem();
        }

        public void ShowMode(GameMode mode)
        {
            bool wasGarage = garageRoot.activeSelf;
            mainMenuRoot.SetActive(mode == GameMode.MainMenu);
            hudRoot.SetActive(mode == GameMode.Playing);
            garageRoot.SetActive(mode == GameMode.Garage);
            jobsRoot.SetActive(mode == GameMode.Jobs);
            pauseRoot.SetActive(mode == GameMode.Paused);
            howToRoot.SetActive(mode == GameMode.HowToPlay);

            if (mode == GameMode.MainMenu)
            {
                BuildMainMenu();
            }
            else if (mode == GameMode.Garage)
            {
                if (!wasGarage)
                {
                    garageTab = GarageTabTune;
                }
                BuildGarage();
            }
            else if (mode == GameMode.Jobs)
            {
                BuildJobs();
            }
            else if (mode == GameMode.Paused)
            {
                BuildPause();
            }
            else if (mode == GameMode.HowToPlay)
            {
                BuildHowTo();
            }
            else if (mode == GameMode.Playing)
            {
                RefreshHud();
            }
        }

        public void RefreshHud()
        {
            if (game == null || game.Data == null)
            {
                return;
            }

            hudMoney.text = GameBalance.FormatMoney(game.Data.money);
            hudClock.text = GameBalance.FormatClock(game.Data.hour, game.Data.day);
            hudObjectiveTitle.text = game.ObjectiveTitle;
            hudObjectiveText.text = game.Data.job.active ? game.ObjectiveText : "B   Garage business     /     Tab   Delivery jobs";

            var bays=game.Data.yard?.garage;
            bool parked=!game.HasVehicle&&bays!=null&&bays.Count>0;
            hudCarName.text = game.HasVehicle?game.Spec.displayName.ToUpperInvariant():parked?bays[0].Name.ToUpperInvariant():"EMPTY BAY";
            var project=game.Data.yard?.Active;
            float condition = project==null?GameBalance.OverallCondition(game.Data.car):project.Full?1:(float)project.done.Count/Mathf.Max(1,project.issues.Count);
            hudCarCond.text = (project==null?"Condition ":"Repairs complete ") + Mathf.RoundToInt(condition * 100f) + "%";
            if(!game.HasVehicle){hudCarCond.text=parked?"B   My bays / Select vehicle":"B   Find your first vehicle";condition=0;}
            hudCarBar.fillAmount = condition;
            hudCarBar.color = condition < 0.40f ? Danger : (condition < 0.75f ? Warn : Good);

            bool driving = game.IsDriving;
            hudSpeedCard.SetActive(driving);
            var actor=driving?game.Car.transform:game.Player.transform;
            int heading=Mathf.RoundToInt(actor.eulerAngles.y/45f)%8;
            var delta=game.Car.transform.position-actor.position;
            delta.y=0;
            navTitle.text=Bearings[heading]+"   /   "+(driving?"DRIVING":"ON FOOT");
            navTitle.color=Accent;
            if(driving&&game.Car.CoolantC>0){
                navTitle.text=Bearings[heading]+"   /   "+Mathf.RoundToInt(game.Car.CoolantC)+"°C"+(game.Car.CoolantC>108?" HOT":"")+" / "+Mathf.CeilToInt(game.Car.FuelRemaining)+"L / "+game.Car.RailPressure.ToString("F1")+" bar";
                if(game.Car.CoolantC>108)navTitle.color=Danger;
            }
            if(!game.HasVehicle)navHint.text="B   Business   /   Mouse   Look";
            else if(driving)
                navHint.text="Hold RMB   Orbit   /   C   Camera   /   M   Map";
            else{
                float angle=Vector3.SignedAngle(actor.forward,delta,Vector3.up);
                string side=Mathf.Abs(angle)<24?"ahead":Mathf.Abs(angle)>150?"behind":angle>0?"right":"left";
                navHint.text="Vehicle   "+Mathf.RoundToInt(delta.magnitude)+" m "+side+"   /   Mouse   Look";
            }
            if (driving)
            {
                var car=game.Car;
                if(car.BottleSeconds>=0){
                    navHint.text=(car.Injecting?"BOOST":"N   Nitrous")+"   "+car.BottleSeconds.ToString("F1")+"s   /   "+
                        (car.CoolantC>=108?"Too hot":car.BottleSeconds<=0?"Refill in Lab":"1800–6100 rpm");
                }
                if(project?.engineBuild!=null){
                    var motor=project.Build;
                    if(!motor.Ready){navTitle.text="ENGINE STOPPED";navHint.text=motor.Status+" / B   My bays";}
                    else if(motor.damage[motor.Weakest]>=.5f)navHint.text=motor.Status+" / Lift off";
                    else if(project.coolantC>110)navHint.text="Overheating / "+Mathf.RoundToInt(project.coolantC)+" C / Lift off";
                }
                int rpm=Mathf.RoundToInt(car.EngineRpm);
                gearReadout.text=car.ForwardSpeed<-.2f?"R":car.ChangingGear?"-":car.BoxIndex==0?"D":car.DriveGear.ToString();
                rpmReadout.text=rpm+" RPM";
                for(int i=0;i<tach.Length;i++)
                    tach[i].color=rpm*16>i*6500?(i>=14?Danger:i>=11?Accent:Good):CardLight;
                hudSpeedText.text = Mathf.RoundToInt(game.Car.SpeedKmh).ToString();
                hudCamText.text = game.Cam.Mode == CameraMode.CarFirst ? "FIRST PERSON  \u00B7  C to change" : "THIRD PERSON  \u00B7  C to change";
            }

            string prompt = game.PromptText;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            hudPromptPanel.gameObject.SetActive(hasPrompt);
            if (hasPrompt)
            {
                hudPromptText.text = GameKeys.Hint(prompt,game.KeyContext);
                hudPromptRect.anchoredPosition = new Vector2(0f, driving ? 146f : 62f);
            }
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            if (toastPanel == null)
            {
                return;
            }
            toastText.text = message;
            toastTimer = duration + ToastFade;
            toastGroup.alpha = 1f;
            toastPanel.SetActive(true);
        }

        public void RefreshGarage()
        {
            if (game != null && game.Mode == GameMode.Garage)
            {
                BuildGarage();
            }
        }

        public void RefreshJobs()
        {
            if (game != null && game.Mode == GameMode.Jobs)
            {
                BuildJobs();
            }
        }

        private void Update()
        {
            RefreshMixer();
            if (toastPanel == null || !toastPanel.activeSelf)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            toastTimer -= dt;
            if (toastTimer <= 0f)
            {
                toastPanel.SetActive(false);
                return;
            }
            if (toastTimer < ToastFade)
            {
                toastGroup.alpha = Mathf.Clamp01(toastTimer / ToastFade);
            }
            else
            {
                toastGroup.alpha = 1f;
            }
        }

        // ---------- HUD ----------

        private void BuildHud()
        {
            Transform root = hudRoot.transform;

            Image moneyCard = UIFactory.Image(root, "MoneyCard", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(360f, 132f), Panel);
            UIFactory.TopLeftText(moneyCard.transform, "CashLabel", 22f, 12f, 300f, 20f, "CASH", 15, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudMoney = UIFactory.TopLeftText(moneyCard.transform, "Money", 22f, 30f, 320f, 48f, "$0", 40, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudClock = UIFactory.TopLeftText(moneyCard.transform, "Clock", 22f, 86f, 320f, 28f, "Day 1", 19, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);

            Image jobCard = UIFactory.Image(root, "JobCard", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(480f, 140f), Panel);
            UIFactory.TopLeftText(jobCard.transform, "JobLabel", 22f, 12f, 300f, 20f, "JOB", 15, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudObjectiveTitle = UIFactory.TopLeftText(jobCard.transform, "ObjectiveTitle", 22f, 31f, 436f, 28f, "NO JOB", 21, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudObjectiveText = UIFactory.TopLeftText(jobCard.transform, "ObjectiveText", 22f, 64f, 436f, 66f, "", 20, Muted, TextAnchor.UpperLeft, FontStyle.Normal, true);

            Image carCard = UIFactory.Image(root, "CarCard", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 24f), new Vector2(390f, 124f), Panel);
            UIFactory.TopLeftText(carCard.transform, "CarLabel", 22f, 12f, 300f, 20f, "BAY 01", 15, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudCarName = UIFactory.TopLeftText(carCard.transform, "CarName", 22f, 27f, 348f, 36f, "DAISY", 23, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            hudCarCond = UIFactory.TopLeftText(carCard.transform, "CarCondition", 22f, 63f, 340f, 26f, "Condition 0%", 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            hudCarBar = UIFactory.TopLeftBar(carCard.transform, "CarBar", 22f, 96f, 346f, 12f, 0.5f, Card, Good);

            hudPromptPanel = UIFactory.Image(root, "Prompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(680f, 52f), new Color(0.07f, 0.085f, 0.10f, 0.95f), true, false);
            hudPromptRect = hudPromptPanel.rectTransform;
            hudPromptText = UIFactory.StretchText(hudPromptPanel.transform, "PromptText", "", 22, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            hudPromptPanel.gameObject.SetActive(false);

            Image speedCard = UIFactory.Image(root, "SpeedCard", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(330f, 112f), Panel);
            hudSpeedCard = speedCard.gameObject;
            hudSpeedText = UIFactory.TopLeftText(speedCard.transform, "Speed", 24f, 10f, 160f, 54f, "0", 46, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(speedCard.transform, "SpeedUnit", 158f, 28f, 80f, 26f, "km/h", 19, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            hudCamText = UIFactory.TopLeftText(speedCard.transform, "CameraMode", 24f, 76f, 290f, 24f, "THIRD PERSON  \u00B7  C to change", 16, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            gearReadout=UIFactory.TopLeftText(speedCard.transform,"DriveGear",244,8,62,44,"D",34,Accent,TextAnchor.MiddleRight,FontStyle.Bold,false);
            rpmReadout=UIFactory.TopLeftText(speedCard.transform,"EngineSpeed",158,5,95,22,"",15,Cream,TextAnchor.MiddleLeft,FontStyle.Bold,false);
            for(int i=0;i<tach.Length;i++)
                tach[i]=UIFactory.Image(speedCard.transform,"Rev "+i,new Vector2(0,1),new Vector2(0,1),new Vector2(24+i*17.7f,-63),new Vector2(15,8),CardLight,false,false);
            Image nav=UIFactory.Image(root,"Navigation",new Vector2(1,0),new Vector2(1,0),new Vector2(-28,32),new Vector2(386,92),Panel);
            navTitle=UIFactory.TopLeftText(nav.transform,"Heading",22,10,340,30,"",21,Accent,TextAnchor.MiddleLeft,FontStyle.Bold,false);
            navHint=UIFactory.TopLeftText(nav.transform,"Context",22,46,348,26,"",17,Cream,TextAnchor.MiddleLeft,FontStyle.Normal,false);
            hudSpeedCard.SetActive(false);

            UIFactory.Text(root, "ControlsHint", GameKeys.Hint("WASD move  |  Mouse look  |  F car  |  E use  |  Tab jobs  |  Esc menu",0),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 4f), new Vector2(620f, 24f), 16, Muted, TextAnchor.LowerRight, FontStyle.Normal, false);
        }

        private void BuildToast()
        {
            Image panel = UIFactory.Image(canvasTransform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(820f, 58f), new Color(0.06f, 0.075f, 0.09f, 0.97f));
            toastPanel = panel.gameObject;
            toastGroup = toastPanel.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;
            toastText = UIFactory.StretchText(panel.transform, "ToastText", "", 22, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastPanel.SetActive(false);
            toastPanel.transform.SetAsLastSibling();
        }

        // ---------- Title ----------

        private void BuildMainMenu()
        {
            UIFactory.Clear(mainMenuRoot.transform);
            Transform root = mainMenuRoot.transform;

            Image dim = UIFactory.StretchImage(root, "Dim", new Color(0f, 0f, 0f, 0.22f), false, false);
            dim.raycastTarget = false;
            UIFactory.RegionImage(root, "Side", new Vector2(0f, 0f), new Vector2(0.44f, 1f), new Color(0.055f, 0.068f, 0.085f, 0.88f));
            Image stripe = UIFactory.Image(root, "SideStripe", new Vector2(0.44f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 1080f), Accent, false, false);
            stripe.rectTransform.anchorMin = new Vector2(0.44f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(0.44f, 1f);
            stripe.rectTransform.sizeDelta = new Vector2(6f, 0f);
            stripe.rectTransform.anchoredPosition = Vector2.zero;

            UIFactory.TopLeftImage(root, "LogoBar", 84f, 104f, 72f, 8f, Accent);
            UIFactory.TopLeftText(root, "TitleTop", 80f, 128f, 720f, 118f, "JUNKYARD", 104, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(root, "TitleBottom", 80f, 232f, 720f, 118f, "GARAGE", 104, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(root, "Tagline", 86f, 372f, 650f, 80f, "Repair it. Drive it. Make it pay.\nBuy wrecks, build your crew and grow a dealership.", 24, Muted, TextAnchor.UpperLeft, FontStyle.Normal, true);

            float y = 506f;
            float step = 82f;
            if (SaveSystem.HasSave)
            {
                UIFactory.TopLeftButton(root, "ContinueButton", 84f, y, 480f, 66f, "Continue", Accent, AccentText, () => game.ContinueGame(), 28);
                y += step;
                UIFactory.TopLeftButton(root, "NewButton", 84f, y, 480f, 66f, "New game", CardLight, Cream, () => game.OpenSetup(), 28);
                y += step;
            }
            else
            {
                UIFactory.TopLeftButton(root, "NewButton", 84f, y, 480f, 66f, "New game", Accent, AccentText, () => game.OpenSetup(), 28);
                y += step;
            }
            UIFactory.TopLeftButton(root, "Showroom", 84f, y, 480f, 66f, "Vehicle showroom", CardLight, Cream, () => game.ShowFleet(), 28);
            y += step;
            UIFactory.TopLeftButton(root, "HowButton", 84f, y, 480f, 66f, "Controls & how to play", CardLight, Cream, () => game.OpenHowToPlay(), 28);
            y += step;
            UIFactory.TopLeftButton(root, "QuitButton", 84f, y, 480f, 66f, "Quit game", Card, Cream, () => game.QuitGame(), 28);

            UIFactory.Text(root, "FinePrint", "B   Business      /      E   Interact      /      F   Drive      /      Tab   Deliveries",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(84f, 40f), new Vector2(760f, 24f), 17, Muted, TextAnchor.LowerLeft, FontStyle.Normal, false);
        }

        // ---------- Pause ----------

        readonly Slider[] levels=new Slider[5];
        readonly Text[] values=new Text[5];
        Text displayText;
        void RefreshMixer(){
            if(!pauseRoot||!pauseRoot.activeSelf||!displayText)return;
            displayText.text=game.DisplayName;
            for(int i=0;i<levels.Length;i++){
                levels[i].SetValueWithoutNotify(game.Mix[i]);
                values[i].text=Mathf.RoundToInt(game.Mix[i]*100)+"%";
            }
        }
        private void BuildPause()
        {
            Image window = PrepareModal(pauseRoot, new Vector2(560f, 864f));
            RectTransform w = window.rectTransform;

            UIFactory.TopLeftText(w, "PauseLabel", 48f, 30f, 300f, 22f, "PAUSED", 16, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "PauseTitle", 48f, 52f, 460f, 54f, "Settings", 46, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "PauseSub", 48f, 110f, 460f, 26f, "Click display mode or press F11 to cycle.", 19, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);

            float x = 48f;
            float btnW = 464f;
            float btnH = 51f;
            float y = 151f;
            float step = 64f;

            for(int i=0;i<levels.Length;i++){
                int n=i;
                UIFactory.TopLeftText(w,"Channel",x,y,160,34,GameManager.MixNames[i],19,Cream,TextAnchor.MiddleLeft);
                var bar=UIFactory.TopLeftImage(w,"Mix "+i,x+161,y,232,34,Color.clear,false,true);
                UIFactory.TopLeftImage(bar.transform,"Rail",0,13,232,8,CardLight);
                var fill=UIFactory.TopLeftImage(bar.transform,"Level",0,13,0,8,Accent);
                var knob=UIFactory.TopLeftImage(bar.transform,"Grip",0,5,15,24,Cream);
                fill.rectTransform.pivot=new Vector2(0,.5f);
                fill.rectTransform.sizeDelta=new Vector2(0,-26);
                fill.rectTransform.anchoredPosition=Vector2.zero;
                knob.rectTransform.pivot=new Vector2(.5f,.5f);
                knob.rectTransform.sizeDelta=new Vector2(15,-10);
                knob.rectTransform.anchoredPosition=Vector2.zero;
                var slider=levels[i]=bar.gameObject.AddComponent<Slider>();
                slider.fillRect=fill.rectTransform;slider.handleRect=knob.rectTransform;slider.targetGraphic=knob;
                slider.SetValueWithoutNotify(game.Mix[i]);
                slider.onValueChanged.AddListener(v=>game.AdjustMix(n,v));
                values[i]=UIFactory.TopLeftText(w,"Value",x+396,y,68,34,"",18,Cream,TextAnchor.MiddleRight);
                y+=40;
            }
            string LookLabel()=>"Look "+PlayerPrefs.GetFloat("JG.look",1f).ToString("0.##")+"x";
            Button look=null;
            displayText=UIFactory.TopLeftButton(w,"Display",x,y,224f,btnH,"Fullscreen",CardLight,Cream,game.ToggleDisplay,17).GetComponentInChildren<Text>();
            look=UIFactory.TopLeftButton(w,"Look",x+240f,y,224f,btnH,LookLabel(),CardLight,Cream,()=>{
                float v=PlayerPrefs.GetFloat("JG.look",1);
                PlayerPrefs.SetFloat("JG.look",v>=2?.5f:v+.25f);
                PlayerPrefs.Save();
                look.GetComponentInChildren<UnityEngine.UI.Text>().text=LookLabel();
            },22);
            y+=step;
            UIFactory.TopLeftButton(w, "ResumeButton", x, y, btnW, btnH, "Resume", Accent, AccentText, () => game.Resume(), 26);
            y += step;
            UIFactory.TopLeftButton(w, "SaveButton", x, y, btnW, btnH, "Save game", CardLight, Cream, () => game.SaveProgress(true), 25);
            y += step;
            UIFactory.TopLeftButton(w, "ResetButton", x, y, btnW, btnH, "Reset car to Bay 01", Card, Cream, () => game.ResetCarToBay(), 25);
            y += step;
            UIFactory.TopLeftButton(w, "GuideButton", x, y, btnW, btnH, "Controls & how to play", Card, Cream, () => game.OpenHowToPlay(), 25);
            y += step;
            UIFactory.TopLeftButton(w, "TitleButton", x, y, btnW, btnH, "Save and return to title", Card, Cream, () => game.ReturnToTitle(), 25);
            y += step;
            UIFactory.TopLeftButton(w, "QuitButton", x, y, btnW, btnH, "Save and quit", Card, Danger, () => game.QuitGame(), 25);

            UIFactory.TopLeftText(w, "PauseFoot", 48f, 813f, 464f, 24f, GameKeys.Hint("Autosave is on. F5 quick-saves while you play.",0), 17, Muted, TextAnchor.MiddleCenter, FontStyle.Normal, false);
        }

        // ---------- How to play ----------

        public void HideGuide(){howToRoot.SetActive(false);}

        private void BuildHowTo()
        {
            Image window = PrepareModal(howToRoot, new Vector2(980f, 760f));
            RectTransform w = window.rectTransform;

            UIFactory.TopLeftText(w, "GuideLabel", 56f, 32f, 300f, 20f, "GUIDE", 16, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "GuideTitle", 56f, 52f, 760f, 52f, "How to play", 46, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftButton(w,"Keyboard",473f,45f,398f,56f,"Keyboard controls",Accent,AccentText,game.OpenKeys,23);
            UIFactory.TopLeftButton(w, "CloseX", 900f, 32f, 48f, 48f, "X", Card, Cream, () => game.CloseHowToPlay(), 22);

            float x = 56f;
            float wd = 868f;

            UIFactory.TopLeftText(w, "H1", x, 126f, wd, 24f, "THE LOOP", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "B1", x, 152f, wd, 92f, GameKeys.Hint("Repair and upgrade your ride in Bay 01. Use the Vehicles tab to buy a tow truck or a motorcycle. Take a job with Tab, drive to the pickup, then to the drop-off before time runs out. Get paid.",0), 21, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);

            UIFactory.TopLeftText(w, "H2", x, 250f, wd, 24f, "ON FOOT", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "B2", x, 278f, wd, 52f, GameKeys.Hint("WASD move  \u00B7  Move mouse to look  \u00B7  Shift run  \u00B7  Space jump\nF enter or leave the car  \u00B7  E open the garage or job board",0), 21, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);

            UIFactory.TopLeftText(w, "H3", x, 356f, wd, 24f, "DRIVING", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "B3", x, 384f, wd, 80f, GameKeys.Hint("W / S accelerate, brake, and reverse  \u00B7  A / D steer  \u00B7  Space handbrake\nC change camera (third person or first person)  \u00B7  F leave the car (slow down first)\nE open the garage or job board when the car is stopped",1), 21, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);

            UIFactory.TopLeftText(w, "H4", x, 486f, wd, 24f, "CASH AND SAVING", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "B4", x, 514f, wd, 80f, GameKeys.Hint("Repairs, upgrades, and paint cost cash and apply at once. If you crash or get stuck, press Esc and choose Reset car to Bay 01. The game saves after every job, repair, and upgrade, and every 20 seconds while you play. Press Esc and Save game at any time.",0), 21, Cream, TextAnchor.UpperLeft, FontStyle.Normal, true);

            UIFactory.TopLeftButton(w, "BackButton", 764f, 684f, 160f, 50f, "Back", Accent, AccentText, () => game.CloseHowToPlay(), 24);
        }

        // ---------- Shared modal helpers ----------

        private Image PrepareModal(GameObject root, Vector2 windowSize)
        {
            UIFactory.Clear(root.transform);
            Image dim = UIFactory.StretchImage(root.transform, "Dim", DimColor, true, false);
            dim.raycastTarget = true;
            Image window = UIFactory.Image(root.transform, "Window", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, windowSize, Panel, true, true);
            window.raycastTarget = true;
            return window;
        }

        private void EnsureEventSystem()
        {
            EventSystem existing = FindObjectOfType<EventSystem>();
            if (existing != null)
            {
                return;
            }
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
    }
}

