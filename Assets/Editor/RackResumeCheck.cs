using System;
using System.Reflection;
using UnityEngine;
using JunkyardGarage;

public static class RackResumeCheck {
    public static void Run(){
        var method=typeof(GameManager).GetMethod("ResumePoint",BindingFlags.NonPublic|BindingFlags.Static);
        void Verify(int mask,int expected,params int[] offsets){
            var json=JsonUtility.ToJson(new ProjectCar{frameChecks=mask,railMm=offsets});
            var car=JsonUtility.FromJson<ProjectCar>(json);
            if((int)method.Invoke(null,new object[]{car})!=expected||JsonUtility.ToJson(car)!=json)
                throw new Exception("Rack resume failed for mask "+mask);
        }
        for(int mask=0;mask<15;mask++){
            int next=0;
            while((mask&(1<<next))!=0)next++;
            Verify(mask,next,12,0,-7,2);
        }
        Verify(15,2,3,2,-9,9);
        Verify(15,3,-3,2,0,8);
        Verify(15,0,0,-2,1,2);
        Debug.Log("Rack resume passed all 18 cases");
    }
}
