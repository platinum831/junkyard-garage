using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using JunkyardGarage;

[InitializeOnLoad]
public static class StripComparisonCheck {
    const string Key="JG.StripCheck";
    static StripComparisonCheck(){EditorApplication.playModeStateChanged+=Check;}
    public static void Run(){
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Require(bool ok,string name){if(!ok)throw new System.Exception(name);}
    static void TestClutch(){
        var v=new GameObject("Clutch test").AddComponent<VehicleController>();
        var spec=VehicleCatalog.Get(0);
        var state=new CarState{condition=new[]{1f,1f,1f,1f}};
        v.Build(spec,state);
        var c=new ProjectCar{model=0};
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var type=typeof(VehicleController);
        type.GetField("tuning",flags).SetValue(v,c);
        var wheels=(WheelCollider[])type.GetField("wheels",flags).GetValue(v);
        var step=type.GetMethod("DriveStep",flags);
        float Drive(float throttle){
            step.Invoke(v,new object[]{true,throttle,0f,false,false,.02f});
            return wheels[2].motorTorque/spec.torque;
        }
        Require(Mathf.Abs(Drive(1)-1)<.001f&&v.ClutchSlip==0,"Stock torque");
        state.engineLevel=3;
        Require(Mathf.Abs(Drive(1)-1.05f)<.001f&&v.EngineRpm>850,"Factory limit and flare");
        Require(Mathf.Abs(Drive(-1)+.75f*1.05f)<.001f,"Reverse cap");
        Require(Drive(0)==0&&v.ClutchSlip==0,"Coast");
        Require(Mathf.Abs(Drive(.5f)-.77f)<.001f,"Light throttle");
        c.clutch=1;
        Require(Mathf.Abs(Drive(1)-1.35f)<.001f,"Sport");
        c.clutch=2;c.ownedClutches=6;
        Require(Mathf.Abs(Drive(1)-1.54f)<.001f&&v.ClutchSlip==0,"Race");
        c.issues.Add(13);
        Require(Drive(1)<1&&v.ClutchSlip>0,"Fault");
        c.done.Add(13);
        Require(Drive(1)>1.5f&&v.ClutchSlip==0,"Repair");
        var saved=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(c));
        Require(saved.clutch==2&&saved.ownedClutches==6,"Clutch save");
        Debug.Log("PASS clutch wheel torque, RPM, release, repair and save");
    }
    static void Check(PlayModeStateChange state){
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
        SessionState.SetBool(Key,false);
        try{
            {
                var yard=new YardEconomy();
                var panel=new ProjectCar{paint=0,roof=-1,rims=0xabcdef};
                Require(yard.SampleFinish(panel,0)&&yard.paintSample==1&&!yard.SampleFinish(panel,1)&&yard.paintSample==1,"Black and bare finishes");
                Require(yard.SampleFinish(panel,3)&&JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(yard)).paintSample==0xabcdf0,"Swatch reload");
                Debug.Log("PASS phase 1");
            }
            {
                var order=new ProjectCar{fee=1000};
                Require(order.BreakEvenStep(900)==-2&&order.BreakEvenStep(1001)==1&&order.BreakEvenStep(1201)==5,"Quote boundaries");
                order.quoteStep=order.BreakEvenStep(1101);
                Require(order.ProposedFee==1150&&order.AgreedFee==1000,"Approval unchanged");
                Debug.Log("PASS phase 2");
            }
            {
                var rig=new GameObject("Spring test").AddComponent<VehicleController>();
                var cfg=new CarState{condition=new[]{1f,1f,1f,1f}};
                var chassis=VehicleCatalog.Get(0);
                rig.Build(chassis,cfg);
                rig.FitProject(new ProjectCar{model=0,springTune=1,damperTune=-1});
                var spring=rig.GetComponentInChildren<WheelCollider>().suspensionSpring;
                Require(Mathf.Abs(spring.spring/GameBalance.Spring(chassis,cfg)-1.15f)<.001f&&Mathf.Abs(spring.damper/GameBalance.Damper(chassis,cfg)-.85f)<.001f,"Spring tuning");
                Debug.Log("PASS phase 3");
            }
            {
                var winch=new YardEconomy();
                winch.WinchDuty(9,1);
                Require(winch.winchCutout&&winch.winchHeat==1,"Thermal trip");
                winch.WinchDuty(5,1);
                Require(winch.winchCutout,"Trip latch");
                winch.WinchDuty(4,0);
                Require(!winch.winchCutout,"Restart after cooling");
                Debug.Log("PASS phase 4");
            }
            {
                var sky=new YardEconomy{fogLevel=2,rain=true};
                sky=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(sky));
                sky.ApplyVisibility();
                Require(RenderSettings.fogEndDistance==75&&sky.rain,"Dense fog reload");
                sky.fogLevel=1;sky.ApplyVisibility();
                Require(RenderSettings.fogEndDistance==175,"Mist");
                sky.fogLevel=0;sky.ApplyVisibility();
                Require(RenderSettings.fogStartDistance==70&&RenderSettings.fogEndDistance==385,"Visibility reset");
                Debug.Log("PASS phase 5");
            }
            {
                var yard=new YardEconomy{heavyYard=true,day=3};
                var funds=new SaveData{money=10};
                Require(!yard.CreditFill(funds,3,49)&&yard.contractSoil==0,"Too close");
                yard.CreditFill(funds,1,55);
                yard=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(yard));
                Require(yard.CreditFill(funds,2,50)&&funds.money==360&&!yard.CreditFill(funds,3,80),"Partial loads and payout");
                yard.day++;
                Require(yard.CreditFill(funds,3,60)&&funds.money==710,"Next contract");
                Debug.Log("PASS phase 6");
            }
            {
                var accounts=new YardEconomy{day=1};
                accounts.RecordClose(new ProjectCar{buy=500,spent=100},900);
                accounts.RecordClose(new ProjectCar{fee=400,spent=200},400);
                accounts.RecordClose(new ProjectCar{warrantyOf=1,spent=90},0);
                var row=accounts.ledger[0];
                Require(row.Net==410&&row.sales==1&&row.jobs==1&&row.returns==1,"Ledger net");
                for(int day=2;day<=8;day++){accounts.day=day;accounts.RecordClose(new ProjectCar{spent=10},0);}
                var savedLedger=JsonUtility.FromJson<YardEconomy>(JsonUtility.ToJson(accounts)).ledger;
                Require(savedLedger.Count==7&&savedLedger[6].day==2&&savedLedger[0].Net==-10,"Ledger retention");
                Debug.Log("PASS phase 7");
            }
            TestClutch();
            var car=JsonUtility.FromJson<ProjectCar>("{\"bestET\":14.5}");
            car.RecordStrip(0,0);car.RecordStrip(61,0);
            car.RecordStrip(16,120);car.RecordStrip(17,150);
            Require(car.bestET==14.5f&&car.stripTimes.Count==1&&car.stripTimes[0].speed==120,"Legacy PB and slower pass");
            car.RecordStrip(15,124);
            car.gear=1;car.RecordStrip(14.25f,130);
            car.stripReference=1;
            var saved=JsonUtility.FromJson<ProjectCar>(JsonUtility.ToJson(car));
            Require(saved.stripTimes.Count==2&&saved.stripReference==1&&saved.bestET==14.25f,"Save reload");
            var a=saved.stripTimes[0];var b=saved.stripTimes[1];
            Require(a.speed==124&&a.Difference(b).EndsWith("slower")&&b.Difference(a).EndsWith("faster")&&a.Difference(a)=="Tied","Comparison");
            for(int i=0;i<VehicleController.Boxes.Length;i++)for(int j=0;j<3;j++){
                saved.transmission=i;saved.gear=j;saved.RecordStrip(18,100);
            }
            Require(saved.stripTimes.Count==12&&car.stripTimes.Count==2,"All combinations and isolation");
            foreach(var run in saved.stripTimes)Require(run.Setup.Length>0,"Label");
            Debug.Log("PASS strip comparisons in Play Mode");
            EditorApplication.Exit(0);
        }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
    }
}
