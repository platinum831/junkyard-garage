using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    GameObject stand;
    Transform engineRoot;
    List<BenchPart> stages;
    Mesh casting;
    readonly List<GameObject> internals=new List<GameObject>();
    readonly Dictionary<int,GameObject> pistons=new Dictionary<int,GameObject>();
    bool building;
    float spin,elevationMotor;
    V shopEye;
    Quaternion shopLook;
    int CurrentStep=>onLift.motorDepth-(building?1:0);
    bool HasStep=>CurrentStep>=0&&CurrentStep<stages.Count;
    void OpenStand(){
        if(!onLift.Off(17)){ShopNotice("Remove the engine from the vehicle first.");return;}
        if(onLift.toolJob>0&&onLift.toolJob<=31){ShopNotice("Press F to finish the open assembly first.");return;}
        Highlight(null);ghost=-1;RefreshParts();SetCursorLocked(false);
        shopEye=studio.transform.position;shopLook=studio.transform.rotation;
        stand=new GameObject("Engine service stand");stand.transform.position=room.transform.position+new V(-4.8f,1.35f,3.3f);
        var builder=new Coachwork(onLift,VehicleCatalog.Get(YardFleet.Class(onLift)));
        stages=builder.Motor(out casting);
        engineRoot=ToolObject(stand.transform,casting);
        foreach(var part in stages){
            internals.Add(ToolObject(stand.transform,part.mesh).gameObject);
            if(part.piston)pistons[part.slot]=ToolObject(stand.transform,part.piston).gameObject;
        }
        for(int s=-1;s<=1;s+=2){
            Piece(stand.transform,new V(s*.32f,-1.256f,0),new V(.068f,.076f,1),0xb74223);
            Piece(stand.transform,new V(s*.32f,-1.315f,.412f),new V(.095f,.074f,.092f),0x17191c);
        }
        Piece(stand.transform,new V(0,-1.25f,-.42f),new V(.66f,.09f,.08f),0xbf4023);
        Piece(stand.transform,new V(0,-.625f,-.47f),new V(.087f,1.27f,.088f),0xbf4023);
        Piece(stand.transform,new V(0,0,-.398f),new V(.092f,.087f,.19f),0x393f42);
        building=onLift.toolJob>31?onLift.toolFit:onLift.motorDepth==stages.Count;
        PoseRig();RefreshStand();
    }
    void RefreshStand(){
        int step=CurrentStep;
        int slot=HasStep?stages[step].slot:0;
        engineRoot.gameObject.SetActive(slot==0);
        foreach(var p in pistons)p.Value.SetActive(p.Key==slot);
        for(int i=0;i<stages.Count;i++){
            var part=internals[i];var data=stages[i];
            part.SetActive(data.slot==slot&&(i>=onLift.motorDepth||i==step));
            if(!part.activeSelf)continue;
            var renderer=part.GetComponent<Renderer>();
            if(highlighter==null){highlighter=new MaterialPropertyBlock();highlighter.SetFloat("_Focus",1);}
            renderer.SetPropertyBlock(i==step?highlighter:null);
            renderer.sharedMaterial=building&&i==step?outline:engineRoot.GetComponent<Renderer>().sharedMaterial;
        }
        V normal=HasStep?stages[step].axis:V.up;
        spin=normal.z<-.5f?146:34;
        elevationMotor=normal.y<-.5f?-51:normal.y>.5f?48:17;
        PositionStand();
    }
    void PositionStand(){
        int slot=HasStep?stages[CurrentStep].slot:0;
        var center=stand.transform.position+V.up*(slot>0?-.113f:.084f);
        studio.fieldOfView=40;
        studio.transform.position=center+Quaternion.Euler(-elevationMotor,spin,0)*V.forward*(slot>0?.487f:1.44f);
        studio.transform.LookAt(center);
    }
    void DisposeMotor(){
        if(stages!=null)foreach(var p in stages){Destroy(p.mesh);if(p.piston)Destroy(p.piston);}
        if(casting)Destroy(casting);
        internals.Clear();pistons.Clear();stages=null;
    }
    void LeaveStand(){
        studio.transform.SetPositionAndRotation(shopEye,shopLook);studio.fieldOfView=65;
        stand.SetActive(false);Destroy(stand);stand=null;DisposeMotor();PoseRig();
        SetCursorLocked(false);ShopNotice("Engine stand saved. T returns to it.");
    }
    void StartMotorStep(){
        if(!HasStep)return;
        var p=stages[CurrentStep];
        StartTool(new Mount{mesh=p.mesh,axis=p.axis,pins=p.points,tool=p.tool,mm=p.size,name=p.mesh.name},32+CurrentStep,building,true);
    }
    void FinishMotorStep(){
        onLift.motorDepth+=building?-1:1;
        if(onLift.motorDepth==0)Y.message="Engine assembled. Return to the vehicle and fit it from the rack.";
        RefreshStand();SaveProgress(false);PlayShopSound();
    }
    void StandInput(){
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.T)){LeaveStand();return;}
        bool turn=Input.GetMouseButton(1);SetCursorLocked(turn);
        if(turn){
            spin+=Input.GetAxisRaw("Mouse X")*3;
            elevationMotor=Mathf.Clamp(elevationMotor-Input.GetAxisRaw("Mouse Y")*3,-76,76);
            PositionStand();return;
        }
        if(Input.GetKeyDown(KeyCode.Q)&&onLift.toolJob==0){building=!building;RefreshStand();}
        if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.F))StartMotorStep();
    }
    void DrawStand(){
        TextAt(32,17,460,HasStep&&stages[CurrentStep].slot>0?"PISTON VISE":"ENGINE STAND",22,Orange);
        TextAt(492,17,550,building?"REASSEMBLY":"TEARDOWN",21,Sea);
        TextAt(1070,17,335,onLift.motorDepth+" / "+stages.Count+" removed",20);
        Block(0,70,1440f*onLift.motorDepth/stages.Count,4,Sea);
        string current=HasStep?stages[CurrentStep].mesh.name:building?"Assembled   /   T to return and install":"Bare block and pistons   /   Q to rebuild";
        TextAt(28,819,866,current,21,Sea);
        TextAt(28,858,1040,"E   Work on part    /    Q   Reverse order    /    Right mouse   Rotate    /    T   Vehicle",17,Fog);
        if(HasStep&&Btn(1024,836,386,onLift.toolJob!=0?"Resume fasteners":building?"Fit next part":"Work on next part",true)){
            StartMotorStep();GUIUtility.ExitGUI();
        }
    }
    void ResumeTools(){
        if(onLift.toolJob>31){OpenStand();if(stand)StartMotorStep();return;}
        var a=assemblies.Find(x=>x.id==onLift.toolJob-1);
        if(a==null)return;
        ghost=onLift.toolFit?a.id:-1;RefreshParts();SelectAssembly(a);
    }
 }
}
