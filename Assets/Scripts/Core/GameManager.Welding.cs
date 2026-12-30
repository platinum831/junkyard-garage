using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    const int Steps=40;
    readonly bool[] filled=new bool[Steps];
    readonly V[] seam=new V[Steps+1];
    readonly Vector2[] guide=new Vector2[Steps+1];
    static readonly int[] SteelCost={120,90,180,150};
    static readonly string[] Sections={"Main hoop","Rear stays","Windshield hoop and roof rails","Cross brace and door bars"};
    ProjectCar work;
    GameObject booth,gun;
    Light flash;
    AudioSource arcAudio;
    AudioClip arcClip;
    Vector2 lastTip;
    int sideIndex,covered;
    float heat,restartAt;
    bool hot,wasPressed,waitRelease,inspect;
    string prompt;
    void ClearBooth(){
        if(!booth)return;
        booth.SetActive(false);
        Destroy(booth.GetComponent<MeshFilter>().sharedMesh);
        Destroy(gun.GetComponent<MeshFilter>().sharedMesh);
        Destroy(booth);booth=null;
    }
    bool chassisWeld;
    static readonly string[] FrameNames={"Lower frame rails","Crossmembers","X bracing"};
    static readonly int[] FramePrices={180,120,140};
    void StartWeld(ProjectCar c)=>BeginWeld(c,false);
    void StartFrameWeld(ProjectCar c){
        if(!c.FrameReady||c.tubeStage>=3||Data.money<FramePrices[c.tubeStage])return;
        BeginWeld(c,true);
    }
    void BeginWeld(ProjectCar c,bool chassis){
        EnsureDriveBays();currentBay=c.Type.c?worksBay:townBay;
        if(!MigLive){Y.message="Open first-person service and plug in the bench MIG first.";UI.ShowToast(Y.message,4);return;}
        ClearPreview();
        FullBayCamera(true);
        chassisWeld=chassis;work=c;sideIndex=0;NewJoint();
    }
    void NewJoint(){
        ClearBooth();
        System.Array.Clear(filled,0,Steps);
        waitRelease=true;wasPressed=hot=inspect=false;covered=0;heat=0;
        restartAt=Time.unscaledTime+.18f;
        booth=new GameObject("Fabrication bay");
        booth.transform.position=V.up*606;
        var builder=new Coachwork(work,VehicleCatalog.Get(YardFleet.Class(work)));
        YardFleet.WorkMesh(booth,chassisWeld?builder.FrameJig():builder.Cabin(true));
        gun=new GameObject("MIG torch");
        gun.transform.SetParent(booth.transform,false);
        YardFleet.WorkMesh(gun,builder.Gun());
        flash=gun.AddComponent<Light>();flash.color=new Color(.42f,.76f,1);flash.range=.48f;flash.intensity=0;
        arcAudio=booth.AddComponent<AudioSource>();
        if(!arcClip){
            arcClip=AudioClip.Create("Arc",22050,1,22050,false);
            var samples=new float[22050];var rng=new System.Random(55);
            for(int i=0;i<samples.Length;i++)samples[i]=(float)(rng.NextDouble()*2-1)*(.18f+.36f*Abs(Sin(i*.014f))+(i%167<6?.44f:0));
            arcClip.SetData(samples,0);
        }
        arcAudio.clip=arcClip;arcAudio.loop=true;arcAudio.volume=0;arcAudio.Play();
        int s=sideIndex==0?-1:1;
        V p,axis;
        if(chassisWeld)builder.FrameJoint(work.tubeStage,s,out p,out axis);
        else builder.Joint(work.cage,s,out p,out axis);
        var normal=chassisWeld?V.up:V.left*s;
        var tangent=V.Cross(axis,normal);
        studio.enabled=true;studio.fieldOfView=46;studio.nearClipPlane=.008f;
        studio.transform.position=booth.transform.position+p+normal*.258f;
        studio.transform.rotation=Quaternion.LookRotation(-normal,chassisWeld?V.forward:V.up);
        for(int i=0;i<=Steps;i++){
            float a=Lerp(-1.27f,1.27f,(float)i/Steps);
            seam[i]=booth.transform.position+p+.038f*(normal*Cos(a)+tangent*Sin(a))+axis*(.003f*Cos(2*a));
            var v=studio.WorldToViewportPoint(seam[i]);guide[i]=BayPoint(v);
        }
        gun.transform.rotation=studio.transform.rotation;
        lastTip=guide[0];
        prompt="Trace the dotted seam";
    }
    void EndWeld(bool finish){
        var c=work;work=null;FullBayCamera(false);
        ClearBooth();
        studio.nearClipPlane=.3f;
        ClearPreview();
        if(chassisWeld){
            chassisWeld=false;
            if(finish&&c.FrameReady&&Y.Pay(Data,FramePrices[c.tubeStage],c)){
                Y.message=FrameNames[c.tubeStage]+" installed.";c.tubeStage++;c.jointStress=0;Changed();
            }else Y.message="Chassis work cancelled. No charge.";
            return;
        }
        if(finish&&Y.Pay(Data,SteelCost[c.cage],c)){
            Y.message=Sections[c.cage]+" welded on both sides.";c.cage++;c.jointStress=0;Changed();
        }else Y.message="Welding cancelled. No charge.";
    }
    void WeldingInput(){
        if(GameKeys.Down(KeyCode.Escape)){EndWeld(false);return;}
        float scale=Min(Screen.width/1440f,Screen.height/900f);
        Vector2 m=new Vector2(720+(Input.mousePosition.x-Screen.width*.5f)/scale,450-(Input.mousePosition.y-Screen.height*.5f)/scale);
        WeldTick(m,Input.GetMouseButton(0),Input.GetMouseButton(1),Min(.06f,Time.unscaledDeltaTime));
    }
    void WeldTick(Vector2 m,bool pressed,bool look,float dt){
        if(!MigLive){EndWeld(false);return;}
        if(!pressed)waitRelease=false;
        inspect=look;
        var rot=gun.transform.rotation;
        studio.transform.rotation=rot*(look?Quaternion.Euler(Clamp((m.y-450)*.095f,-38,38),Clamp((m.x-720)*.15f,-104,104),0):Quaternion.identity);
        if(!look)for(int i=0;i<=Steps;i++)guide[i]=BayPoint(studio.WorldToViewportPoint(seam[i]));
        gun.SetActive(!look);
        var ray=studio.ViewportPointToRay(BayViewport(m));
        float distance=9999;int nearest=0;
        for(int i=0;i<Steps;i++){
            float d=Vector2.Distance(m,(guide[i]+guide[i+1])*.5f);
            if(d<distance){distance=d;nearest=i;}
        }
        float speed=wasPressed?Vector2.Distance(lastTip,m)/Max(.001f,dt):0;
        bool trigger=pressed&&!look&&!waitRelease&&Time.unscaledTime>=restartAt;
        bool contact=trigger&&distance<15&&!hot;
        heat=Clamp01(heat+dt*(contact?(speed<12?.87f:.24f):-.69f));
        if(heat>=1)hot=true;else if(heat<.26f)hot=false;
        bool arc=contact&&!hot;
        flash.intensity=arc?(Y.visor?.042f:.19f+.035f*Sin(Time.unscaledTime*67)):0;
        arcAudio.volume=arc?.24f*Mix[4]:0;
        gun.transform.position=distance<15?V.Lerp(seam[nearest],seam[nearest+1],.5f):ray.GetPoint(.21f/Max(.2f,V.Dot(ray.direction,studio.transform.forward)));
        prompt=look?"Release right mouse to weld":hot?"Overheated  /  Release to cool":distance>=15?"Aim at the dotted seam":!trigger?"Hold left mouse and trace":speed>235?"Too fast  /  Fill the gaps":speed<9?"Keep moving":"Good travel speed";
        if(arc&&wasPressed&&speed>=9&&speed<=235){
            var dir=m-lastTip;
            for(int i=0;i<Steps;i++){
                if(filled[i])continue;
                var q=(guide[i]+guide[i+1])*.5f;
                var closest=lastTip+dir*Clamp01(Vector2.Dot(q-lastTip,dir)/Max(.001f,dir.sqrMagnitude));
                if(Vector2.Distance(q,closest)>6.5f)continue;
                filled[i]=true;covered++;
                var spot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                spot.GetComponent<Collider>().enabled=false;
                spot.transform.SetParent(booth.transform,false);
                spot.transform.position=(seam[i]+seam[i+1])*.5f;
                spot.transform.localScale=V.one*.006f;
                spot.GetComponent<Renderer>().sharedMaterial=Mat.Lit(new Color(.58f,.48f,.38f));
            }
        }
        lastTip=m;wasPressed=trigger;
        if(covered==Steps){
            if(sideIndex==0){sideIndex=1;NewJoint();}
            else EndWeld(true);
        }
    }
    void DrawWeld(){

        TextAt(36,18,460,"FABRICATION    /    "+work.Name,21,Orange);
        TextAt(516,18,580,(chassisWeld?FrameNames[work.tubeStage]:Sections[work.cage])+"     /     "+(chassisWeld?"SEAM":sideIndex==0?"LEFT":"RIGHT")+"   "+(sideIndex+1)+" of 2",20);
        TextAt(1120,18,292,"$"+(chassisWeld?FramePrices[work.tubeStage]:SteelCost[work.cage])+" on completion",17,Sea);
        Block(0,80,1440,5,Slate);Block(0,80,1440*(sideIndex+covered/(float)Steps)*.5f,5,Sea);
        if(!inspect){
            for(int i=0;i<Steps;i++)if(!filled[i]){
                var p=(guide[i]+guide[i+1])*.5f;
                Block(p.x-2,p.y-2,4,4,Orange);
            }
            var pt=lastTip;
            if(flash.intensity>0){
                for(int k=1;k<=(Y.visor?2:6);k++)Block(pt.x-4*k,pt.y-4*k,8*k,8*k,new Color(.19f,.72f,1,.095f));
                Block(pt.x-5,pt.y-5,10,10,Color.white);
                for(int j=0;j<19;j++){
                    float t=Repeat(j*.317f+Time.unscaledTime*3,1);
                    Block(pt.x+Sin(j*3.5f)*83*t,pt.y+Cos(j*3.5f)*58*t+77*t*t,3,4,Orange);
                }
            }
            for(int s=-1;s<=1;s+=2){
                Block(pt.x-1,pt.y+12*s-3,2,6,Color.white);
                Block(pt.x+12*s-3,pt.y-1,6,2,Color.white);
            }
        }
        TextAt(38,821,530,prompt,21,hot?Orange:Sea);
        TextAt(38,856,840,"Left mouse   Trace the orange dots      /      Right mouse   Look around      /      Esc   Cancel",16,Fog);
        TextAt(890,836,175,RoundToInt(covered*100f/Steps)+"% filled",21);
        TextAt(1085,836,81,"HEAT",17,Fog);Block(1160,850,227,9,Slate);Block(1160,850,227*heat,9,heat>.72f?Color.red:Orange);
    }
 }
}


