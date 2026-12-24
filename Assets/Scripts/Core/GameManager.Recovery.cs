using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    readonly Dictionary<Transform,ProjectCar> recoverable=new Dictionary<Transform,ProjectCar>();
    readonly Dictionary<ProjectCar,Transform> parked=new Dictionary<ProjectCar,Transform>();
    LineRenderer rope;
    Rigidbody towTarget;
    Transform stake;
    float paidOut;
    bool JeepReady=>Mode==GameMode.Playing&&driving&&haul<0&&Y?.Active?.model==34&&Car&&Car.Body;
    V Fairlead=>Car.transform.TransformPoint(0,.52f,2.31f);
    V Hook=>stake?stake.position:towTarget.worldCenterOfMass;
    void RecoverySites(Transform root){
        for(int side=-1;side<=1;side+=2){
            var c=new ProjectCar{model=side<0?5:0,paint=side<0?0x984530:0x37778a};
            var t=YardFleet.Create(c,root).transform;
            t.position=new V(side*75,.035f,15);
            recoverable[t]=c;
            Plaque(t,new V(0,2.2f,0),0,2,.45f,"RECOVERY");
        }
    }
    void Unhook(){
        if(rope){rope.enabled=false;rope.gameObject.SetActive(false);}
        if(stake)Destroy(stake.gameObject);
        if(towTarget){towTarget.velocity=V.zero;towTarget.isKinematic=true;}
        stake=null;towTarget=null;
    }
    void HookUp(bool self){
        if(rope&&rope.enabled){Unhook();return;}
        if(Car.SpeedKmh>5||trailerBody){UI.ShowToast("Stop and unhitch the trailer first.",3);return;}
        V origin=Fairlead,dir=V.ProjectOnPlane(Car.transform.forward,V.up).normalized;
        if(self){
            V at=origin+dir*16;
            if(!Physics.Raycast(at+V.up*6,V.down,out var hit,15,~(1<<GameBalance.CarLayer),QueryTriggerInteraction.Ignore)||hit.normal.y<.6f||hit.point.y>origin.y+2){
                UI.ShowToast("No firm ground ahead.",2);return;
            }
            stake=Piece(transform,V.zero,new V(.19f,1,.19f),0xffa428).transform;
            stake.position=hit.point+V.up*.45f;
        }else{
            Transform best=null;float distance=26;
            foreach(var pair in recoverable){
                if(!pair.Key||!pair.Key.gameObject.activeInHierarchy||pair.Value.Type.c)continue;
                V diff=pair.Key.position-origin;
                if(diff.magnitude<distance&&V.Dot(dir,diff.normalized)>.86f){best=pair.Key;distance=diff.magnitude;}
            }
            if(!best){UI.ShowToast("Face a parked car within 26 m. Recovery cars are north of the east and west roads at x ±75, z 15.",5);return;}
            towTarget=best.GetComponent<Rigidbody>();
            if(!towTarget){
                var spec=VehicleCatalog.Get(YardFleet.Class(recoverable[best]));
                var box=best.gameObject.AddComponent<BoxCollider>();
                box.size=new V(spec.width,.98f,spec.length);box.center=V.up*.49f;
                towTarget=best.gameObject.AddComponent<Rigidbody>();towTarget.mass=spec.mass;
                box.material.dynamicFriction=.19f;box.material.staticFriction=.18f;box.material.frictionCombine=PhysicMaterialCombine.Minimum;
                towTarget.drag=1.7f;towTarget.angularDrag=4;
                towTarget.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            }
            towTarget.isKinematic=false;
        }
        if(!rope){
            rope=new GameObject("Winch cable").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform,false);rope.positionCount=2;rope.widthMultiplier=.033f;
            rope.sharedMaterial=Mat.Unlit(YardFleet.Tint(0xf5bc52));
        }
        rope.gameObject.SetActive(true);rope.enabled=true;
        paidOut=V.Distance(origin,Hook);DrawCable();
    }
    void DrawCable(){rope.SetPosition(0,Fairlead);rope.SetPosition(1,Hook);}
    void WinchInput(){
        if(!JeepReady){if(rope&&rope.enabled)Unhook();return;}
        if(GameKeys.Down(KeyCode.V))HookUp(false);
        else if(GameKeys.Down(KeyCode.U))HookUp(true);
        if(rope&&rope.enabled&&(stake||towTarget))DrawCable();
    }
    void WinchStep(bool reel){
        if(!rope||!rope.enabled)return;
        if(!JeepReady||(!stake&&!towTarget)||trailerBody){Unhook();return;}
        V delta=Hook-Fairlead;
        float length=delta.magnitude;
        if(length>32||length<(stake?1.6f:2.8f)){Unhook();return;}
        if(!reel){paidOut=length;return;}
        paidOut=Max(1,Min(length,paidOut)-Time.fixedDeltaTime*2.6f);
        var body=towTarget?towTarget:Car.Body;
        V axis=delta.normalized*(towTarget?-1:1);
        float speed=V.Dot(body.velocity,axis);
        float pull=Clamp((length-paidOut)*17-speed*3,0,stake?20:13);
        pull=Min(pull,Max(0,4-speed)/Time.fixedDeltaTime);
        if(stake){
            // Limit the cable's radial speed while retaining lateral and vertical movement.
            float takeUp=Min(2.6f,Max(0,(length-paidOut)*6));
            body.velocity+=axis*Clamp(takeUp-speed,0,1.8f);
        }else body.AddForce(axis*pull,ForceMode.Acceleration);
        if(towTarget)Car.Body.AddForce(delta.normalized*pull*.24f,ForceMode.Acceleration);
    }
    void WinchHud(){
        if(!JeepReady)return;
        string msg=rope&&rope.enabled?(stake?"Self recovery":"Vehicle recovery")+"   "+paidOut.ToString("0.0")+" m   /   Hold H to pull   /   V release":"V   Winch vehicle     U   Ground anchor";
        GUI.Box(new Rect((Screen.width-400)/2,54,400,26),GameKeys.Hint(msg,1));
    }
 }
}
