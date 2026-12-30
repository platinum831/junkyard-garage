using UnityEngine;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    bool tutorialOffer,practicing;
    int practiceDifficulty,practiceTarget,lesson;
    Vector3 initialEye;
    Quaternion initialView;
    static readonly string[] Lessons={
        "Walk a few steps with W, A, S or D.",
        "Move the mouse to look around. Right-click toggles the cursor.",
        "Press Tab to open the tool belt, then click Ratchet.",
        "Press R to put the ratchet back on its hook.",
        "Click the green lift button to raise the car. Wait until the lift reaches the top.",
        "Click the red lift button to bring the car back down.",
        "Click the green button beside the door to open the garage door. Watch the shutters rise.",
        "Optional: try the ten stations at the back wall. Tab selects tools. Enter starts your game."
    };
    void OfferPractice(int difficulty,int target){
        practiceDifficulty=difficulty;
        practiceTarget=target;
        tutorialOffer=true;
    }
    void DrawOffer(){
        Block(191,174,1058,548,Slate);
        Block(191,174,8,548,Orange);
        TextAt(247,215,920,"NEW GAME    /    "+YardEconomy.Starts[practiceDifficulty]+"    /    "+(practiceTarget==0?"SANDBOX":"CAREER"),20,Sea);
        TextAt(244,269,950,"Try the garage tutorial first?",42,Ivory,72);
        TextAt(247,359,904,"Practice walking, picking up tools, using the lift and opening the door with a loaner car. Your starting cash stays untouched.",24,Ivory,96);
        TextAt(247,467,925,SaveSystem.HasSave?"Starting your game will replace the existing save. Practice does not save.":"Practice is optional. Both choices start you on foot without a car.",19,Fog,60);
        if(Btn(247,556,420,"Yes, show me how",true,true,62)){BeginPractice();GUIUtility.ExitGUI();}
        if(Btn(690,556,490,"No, start my game",false,true,62)){StartSelectedGame();GUIUtility.ExitGUI();}
        if(Btn(247,649,236,"Back to setup"))tutorialOffer=false;
    }
    void BeginPractice(){
        tutorialOffer=false;
        practicing=true;
        lesson=0;
        Data=SaveData.CreateNew();
        Data.yard=YardEconomy.Start(Data,practiceDifficulty,practiceTarget);
        var loaner=new ProjectCar{model=0,paint=0xc26227};
        Y.garage.Add(loaner);
        OpenBusiness(1);
        EnsureStudio();
        EnterShop(loaner);
        RestoreDoor(currentBay,false);
        initialEye=studio.transform.position;
        initialView=studio.transform.rotation;
    }
    void StartSelectedGame(){
        tutorialOffer=false;
        if(practicing){
            toolBelt=false;
            CloseShop();
            practicing=false;
        }
        StartCareer(practiceDifficulty,practiceTarget);
        if(startRental&&Y.Lease(Data,true)){
            Y.TextPhone("Welcome home! First day free. Transfer $35 to personal before midnight for the next day.");
            Y.message="First day free. P / Banking to fund tomorrow's $35 apartment rent.";
            Player.Teleport(Apartment+Vector3.up*.12f,180);
            RefreshTown();SaveProgress(false);
        }
        OpenBusiness();
    }
    void CheckLesson(){
        bool done=false;
        switch(lesson){
            case 0: done=Vector3.Distance(initialEye,studio.transform.position)>.7f;break;
            case 1: done=Quaternion.Angle(initialView,studio.transform.rotation)>8;break;
            case 2: done=equipped!=null&&equipped.id=="Ratchet";break;
            case 3: done=equipped==null;break;
            case 4: done=liftHeight>1.25f;break;
            case 5: done=liftHeight<.01f;break;
            case 6: done=openBay&&shutterTravel>=travelMax-.01f;break;
        }
        if(done){
            lesson++;
            if(lesson==1)initialView=studio.transform.rotation;
        }
    }
    void PracticeInput(){
        if(GameKeys.Down(KeyCode.Escape)){
            if(toolBelt){toolBelt=false;return;}
            StartSelectedGame();return;
        }
        if(lesson==Lessons.Length-1&&GameKeys.Down(KeyCode.Return)){StartSelectedGame();return;}
        if((lesson==2||lesson==Lessons.Length-1)&&GameKeys.Down(KeyCode.Tab)){
            toolBelt=!toolBelt;SetCursorLocked(false);return;
        }
        if(toolBelt)return;
        if(GameKeys.Down(KeyCode.R))ReturnGear();

        bool look=FreeShopLook();SetCursorLocked(look);
        MoveInShop(look,Mathf.Min(.065f,Time.unscaledDeltaTime));
        if(Input.GetMouseButtonDown(0)&&BayMouse().y>80&&BayMouse().y<807){
            var ray=studio.ViewportPointToRay(BayViewport(look?new Vector2(720,450):BayMouse()));
            if(lesson==4||lesson==5)LiftControl(ray,true);
            if(lesson==6)DoorControl(ray,true);
        }
        if(lesson==Lessons.Length-1){
            toolHint=null;
            {
                var ray=studio.ViewportPointToRay(BayViewport(look?new Vector2(720,450):BayMouse()));
                PracticeStation(ray,Input.GetMouseButtonDown(0)&&BayMouse().y>80&&BayMouse().y<807);
            }
        }
        PoseHand();
        CheckLesson();
    }
    void DrawPractice(){
        if(!toolBelt)DrawShopAim();

        bool done=lesson==Lessons.Length-1;
        TextAt(28,17,300,done?"TUTORIAL COMPLETE":"GARAGE  /  "+(lesson+1)+" OF "+(Lessons.Length-1),21,Sea);
        TextAt(308,5,858,Lessons[lesson],22,Ivory,64);
        if(Btn(1186,14,226,done?"Start my game":"Skip tutorial",done,true,48)){StartSelectedGame();GUIUtility.ExitGUI();}
        Block(0,75,1440f*lesson/(Lessons.Length-1),4,Sea);

        string tip=done?(toolHint??"Move close and click a test piece with the matching tool. R returns your tool."):
            lesson==2&&equipped!=null?"Holding "+equipped.Label+". Press Tab and choose Ratchet in the first slot.":
            lesson==4||lesson==5?"Lift height   "+liftHeight.ToString("0.00")+" m":
            "Practice car only    /    No money spent    /    Esc skips practice and starts your game";
        TextAt(30,830,1380,tip,21,Fog,54);
        if(toolBelt)ShowBelt();
    }
 }
}
