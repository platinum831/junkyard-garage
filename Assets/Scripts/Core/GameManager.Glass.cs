using UnityEngine;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    Assembly glazing;
    readonly V[] glassPoints=new V[10];
    int glassHover=-1;
    float leakUntil;
    static readonly string[] glassSteps={"Cut adhesive","Lift with suction grips","Apply urethane","Water test"};
    // Sample the actual panel collider. Bounds alone miss curved and tapered corners.
    V GlassPoint(Assembly pane,float x,float y){
        var t=pane.hit.transform;
        var b=pane.hit.sharedMesh.bounds;
        V axis=pane.id==26?V.forward:V.back;
        float reach=b.size.magnitude+.3f;
        for(int k=0;k<16;k++){
            float scale=1-k/16f;
            V local=b.center+new V(x*b.extents.x,y*b.extents.y,0)*scale;
            var ray=new Ray(t.TransformPoint(local+axis*reach),-t.TransformDirection(axis));
            if(pane.hit.Raycast(ray,out var hit,reach*2))
                return t.InverseTransformPoint(hit.point+hit.normal*.009f);
        }
        return b.center;
    }
    Transform fracture;
    void ShowGlassDamage(){
        fracture=null;
        if(!onLift.issues.Contains(5))return;
        var pane=assemblies.Find(a=>a.id==26);
        if(pane==null||(onLift.glassReplaced&1)!=0)return;
        Physics.SyncTransforms();
        fracture=Node(pane.hit.transform,"Windshield chip",V.zero);
        for(int i=0;i<7;i++){
            float a=i*.898f;
            var points=new V[6];
            for(int j=0;j<6;j++){
                float angle=a+.13f*Mathf.Sin(j*8+i);
                points[j]=GlassPoint(pane,.23f+j*.066f*Mathf.Cos(angle),.04f+j*.122f*Mathf.Sin(angle));
            }
            Lead(fracture,"Fracture",.004f,0xd8edf0,points);
        }
        fracture.gameObject.SetActive(onLift.glassStage<2||onLift.glassPart!=26);
    }
    void OpenGlass(Assembly pane){
        if(pane==null||pane.id<26||pane.id>27)return;
        if(onLift.glassPart!=0&&onLift.glassPart!=pane.id){ShopNotice("Finish the other window first.");return;}
        if(onLift.toolJob!=0||liftHeight!=liftGoal||rigged||onLift.coatStep>0||onLift.panelStep>0){
            ShopNotice("Finish the active work and stop the lift first.");return;
        }
        if(onLift.glassPart==0){
            var error=Blocked(pane.id,false);
            if(error!=null||onLift.Off(pane.id)){ShopNotice(error??"Refit the original pane first.");return;}
            onLift.glassPart=pane.id;
        }
        Highlight(null);ReturnGear();glazing=pane;leakUntil=0;notice=0;
        ghost=onLift.Off(pane.id)?pane.id:-1;RefreshParts();Physics.SyncTransforms();
        for(int i=0;i<8;i++){
            float a=i*Mathf.PI/4;
            glassPoints[i]=GlassPoint(pane,Mathf.Round(Mathf.Cos(a))*.87f,Mathf.Round(Mathf.Sin(a))*.86f);
        }
        glassPoints[8]=GlassPoint(pane,-.46f,0);
        glassPoints[9]=GlassPoint(pane,.46f,0);
    }
    void LeaveGlass(){
        if(glazing==null)return;
        if(onLift.glassStage==0&&onLift.glassBits==0)onLift.glassPart=0;
        glazing=null;glassHover=-1;ghost=-1;RefreshParts();SaveProgress(false);
    }
    int GlassTarget(Ray ray){
        int first=onLift.glassStage==1?8:0,last=first==8?10:8;
        float best=.125f;int chosen=-1;
        for(int i=first;i<last;i++){
            var p=glazing.hit.transform.TransformPoint(glassPoints[i]);
            V offset=p-ray.origin;
            if(offset.magnitude>3.2f||V.Dot(offset,ray.direction)<0)continue;
            float d=V.Cross(ray.direction,offset).magnitude;
            if(d<best){chosen=i;best=d;}
        }
        return chosen;
    }
    void GlassAction(int target,bool advance){
        var c=onLift;int id=glazing.id;
        if(advance){
            if(c.glassStage==2){
                if(c.glassBits==0){ShopNotice("Apply sealant first.");return;}
                c.removed&=~(1<<id);ghost=-1;c.glassStage=3;RefreshParts();
            }else if(c.glassStage==3){
                if(c.glassBits!=255){
                    c.glassStage=2;c.removed|=1<<id;ghost=id;RefreshParts();
                    leakUntil=Time.unscaledTime+6;ShopNotice("Water leak. Seal the blue gaps and refit.");
                }else{
                    c.glassReplaced|=1<<(id-26);c.glassPart=c.glassBits=c.glassStage=0;
                    LeaveGlass();ShopNotice("Water test passed. New glass sealed.");return;
                }
            }else return;
        }else{
            if(target<0||target>=10||c.glassStage==3||(target>=8)!=(c.glassStage==1))return;
            int bit=1<<target;
            if((c.glassBits&bit)!=0)return;
            c.glassBits|=bit;ClickPawl(.84f);
            if(c.glassStage==0&&c.glassBits==255){c.glassStage=1;c.glassBits=0;}
            else if(c.glassStage==1&&c.glassBits==768){
                c.glassStage=2;c.glassBits=0;
                if(id==26&&fracture)fracture.gameObject.SetActive(false);
                c.removed|=1<<id;ghost=id;RefreshParts();
            }
        }
        SaveProgress(false);
    }
    void GlassInput(){
        if(GameKeys.Down(KeyCode.Escape)){LeaveGlass();return;}
        bool look=FreeShopLook();SetCursorLocked(look);
        MoveInShop(look,Mathf.Min(Time.unscaledDeltaTime,.065f));
        var cursor=look?new Vector2(720,450):BayMouse();
        var ray=studio.ViewportPointToRay(BayViewport(cursor));
        glassHover=GlassTarget(ray);
        if(GameKeys.Down(KeyCode.E))GlassAction(-1,true);
        else if(Input.GetMouseButtonDown(0)||onLift.glassStage!=1&&Input.GetMouseButton(0))GlassAction(glassHover,false);
    }
    void DrawGlass(){
        int stage=onLift.glassStage;
        bool leak=Time.unscaledTime<leakUntil;
        for(int i=stage==1?8:0;i<(stage==1?10:8);i++){
            var uv=studio.WorldToViewportPoint(glazing.hit.transform.TransformPoint(glassPoints[i]));
            if(uv.z<=0||uv.x<0||uv.x>1||uv.y<0||uv.y>1)continue;
            var p=BayPoint(uv);
            bool done=(onLift.glassBits&(1<<i))!=0;
            Color color=done?Sea:leak?new Color(.23f,.74f,1):Orange;
            float size=i==glassHover?23:15;
            Block(p.x-size/2-2,p.y-size/2-2,size+4,size+4,Ink);
            Block(p.x-size/2,p.y-size/2,size,size,color);
            if(!done&&leak)Block(p.x-2,p.y+10,4,9+22*Mathf.Repeat(Time.unscaledTime+i*.32f,1),color);
        }
        Block(26,16,745,98,Ink);
        TextAt(40,19,717,PartLabel(glazing.id)+"    /    "+(stage+1)+" of 4    "+glassSteps[stage],22,Orange);
        string hint=stage==0?"Hold left click and trace all eight marks":stage==1?"Click both suction points":stage==2?"Trace the seal with left click. E seats the new pane":"E   Check all eight sections for leaks";
        TextAt(40,64,720,Time.unscaledTime<notice?instruction:hint+"    /    Esc   Pause",17,Sea);
    }
 }
}
