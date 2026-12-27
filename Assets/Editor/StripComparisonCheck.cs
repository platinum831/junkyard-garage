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
    static void Check(PlayModeStateChange state){
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
        SessionState.SetBool(Key,false);
        try{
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
