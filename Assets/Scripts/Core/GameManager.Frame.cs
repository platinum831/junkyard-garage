using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    bool frameMode;
    int datum;
    string rackNote;
    static readonly string[] DatumNames={"Front left","Front right","Rear left","Rear right"};
    const int FrameTolerance=2;
    bool RackReady=>!jacking&&!rigged&&liftHeight>=1.2f&&liftHeight==liftGoal&&onLift.toolJob==0;
    void OpenRack(){
        if(onLift.Type.c||onLift.Type.m){ShopNotice("Frame rack fits cars and trucks only.");return;}
        if(!RackReady){ShopNotice("Finish tool work, stow jack and hoist, then raise fully using the post.");return;}
        ReturnGear();Highlight(null);SetCursorLocked(false);
        frameMode=true;
        GuideRack();
    }
    void GuideRack(){
        datum=ResumePoint(onLift);
        rackNote=RackPass?"":Surveyed(datum)?"Largest correction selected.":"Next measurement selected.";
    }
    static int ResumePoint(ProjectCar car){
        int point=0,largest=FrameTolerance;
        for(int i=0;i<4;i++){
            if((car.frameChecks&(1<<i))==0)return i;
            int offset=Abs(car.railMm[i]);
            if(offset>largest){largest=offset;point=i;}
        }
        return point;
    }
    bool Surveyed(int i)=>(onLift.frameChecks&(1<<i))!=0;
    bool RackPass{
        get{
            if(onLift.frameChecks!=15)return false;
            foreach(int d in onLift.railMm)if(Abs(d)>FrameTolerance)return false;
            return true;
        }
    }
    void ProbeRail(){
        if(!frameMode||!RackReady)return;
        onLift.frameChecks|=1<<datum;
        rackNote=DatumNames[datum]+" measured.";
        SaveProgress(false);
    }
    void PullRail(int direction){
        if(!frameMode||!RackReady)return;
        int d=onLift.railMm[datum];
        if(!Surveyed(datum)){rackNote="Measure this point first.";return;}
        if(Abs(d)<=FrameTolerance){rackNote="Already within tolerance.";return;}
        if(d*direction>=0){rackNote="Wrong direction. Pull toward the center mark.";return;}
        int stroke=Min(5,Abs(d));
        onLift.railMm[datum]+=direction*stroke;
        onLift.frameChecks&=~(1<<datum);
        rackNote=stroke+" mm pull. Measure again to verify.";
        if(hydraulic){shopAudio.pitch=.88f;shopAudio.PlayOneShot(hydraulic,.3f);}
        SaveProgress(false);
    }
    void RackInput(){
        if(GameKeys.Down(KeyCode.F8)||GameKeys.Down(KeyCode.Escape)){frameMode=false;return;}
        for(int i=0;i<4;i++)if(GameKeys.Down(KeyCode.Alpha1+i)){datum=i;rackNote="";}
        if(GameKeys.Down(KeyCode.M))ProbeRail();
        else if(GameKeys.Down(KeyCode.LeftArrow))PullRail(-1);
        else if(GameKeys.Down(KeyCode.RightArrow))PullRail(1);
    }
    string ExportAlignment(){
        if(onLift.frameChecks!=15)return null;
        var spec=VehicleCatalog.Get(YardFleet.Class(onLift));
        float w=1000*spec.track,l=1000*spec.wheelBase;
        var d=onLift.railMm;
        float Diag(float width)=>Sqrt(width*width+l*l);
        var now=System.DateTime.Now;
        string folder=Path.Combine(Path.GetDirectoryName(SaveSystem.SavePath),"Alignment");
        Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,$"Frame-{onLift.uid}-{now:yyyyMMdd-HHmmss-fffffff}.html");
        using(var output=new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write))){
            output.WriteLine("<!doctype html><meta charset=utf-8><title>Frame alignment</title>"+
                "<style>body{font:16px/1.6 Arial;margin:5% auto;width:88%;max-width:720px}"+
                "table{width:100%;border-collapse:collapse}th,td{text-align:left;padding:8px;border-bottom:1px solid #aaa}</style>");
            output.WriteLine($"JUNKYARD GARAGE &nbsp; / &nbsp; {now:yyyy-MM-dd HH:mm:ss}<h1>Frame alignment</h1>"+
                $"<h2>{System.Net.WebUtility.HtmlEncode(onLift.Name)} &middot; #{onLift.uid}</h2>"+
                $"<p>Negative offsets point left. Positive offsets point right. Tolerance &plusmn;{FrameTolerance} mm.</p>"+
                "<table><tr><th>Point<th>Offset<th>Result");
            for(int i=0;i<4;i++)
                output.WriteLine($"<tr><td>{i+1} · {DatumNames[i]}<td>{d[i]:+0;-0;0} mm<td>{(Abs(d[i])<=FrameTolerance?"OK":d[i]>0?"Pull left":"Pull right")}");
            output.WriteLine($"</table><p>Width (mm) &mdash; Target {w:F0} / Front {w+d[1]-d[0]:F0} / Rear {w+d[3]-d[2]:F0}<br>"+
                $"Diagonal (mm) &mdash; Target {Diag(w):F1} / 1 to 4 {Diag(w+d[3]-d[0]):F1} / 2 to 3 {Diag(w+d[1]-d[2]):F1}</p>"+
                $"<h2>{(RackPass?"PASS":"CORRECTION REQUIRED")}</h2>");
        }
        return path;
    }
    void DrawRack(){
        var spec=VehicleCatalog.Get(YardFleet.Class(onLift));
        float w=1000*spec.track,l=1000*spec.wheelBase;
        var d=onLift.railMm;
        Block(179,107,1082,682,Ink);
        TextAt(223,137,720,"FRAME RACK     /     Lateral alignment",29);
        if(Btn(1050,135,166,"F8    Close")){frameMode=false;return;}
        TextAt(224,190,920,"1 - 4    Select point      /      M    Measure      /      Left or right arrow    Pull up to 5 mm",18,Sea);
        Block(225,242,424,433,Slate);
        TextAt(405,245,100,"FRONT",16);
        for(int i=0;i<4;i++){
            float x=335+204*(i%2),y=316+246*(i/2);
            if(i<2)Block(x-3,y,6,246,Fog);
            if(i%2==0)Block(x,y,204,5,Fog);
        }
        for(int i=0;i<4;i++){
            float x=335+204*(i%2),y=316+246*(i/2);
            bool seen=Surveyed(i),ok=Abs(d[i])<=FrameTolerance;
            Block(x-85,y-7,170,17,Ink);Block(x-1,y-14,2,30,Ivory);
            if(seen)Block(x+Clamp(d[i]*3,-78,78)-6,y-5,12,13,ok?Sea:Orange);
            string reading=seen?d[i].ToString("+0;-0;0")+" mm":"?";
            if(Btn(x-90,y+28,180,(i+1)+"   "+DatumNames[i]+"   "+reading,datum==i)){datum=i;rackNote="";}
        }
        TextAt(315,448,280,"Offset markers enlarged",16);
        TextAt(690,243,520,DatumNames[datum]+"    /    tolerance +/- 2 mm",23);
        bool measured=Surveyed(datum);
        TextAt(690,291,530,!measured?"Waiting for measurement":Abs(d[datum])<=FrameTolerance?"Within tolerance":d[datum]>0?"Shifted right. Pull left.":"Shifted left. Pull right.",20,Sea);
        if(Btn(690,350,150,"Measure",true))ProbeRail();
        if(Btn(850,350,165,"Pull left",false,measured))PullRail(-1);
        if(Btn(1025,350,165,"Pull right",false,measured))PullRail(1);
        TextAt(690,408,540,rackNote,18,Orange);
        float Diag(float width)=>Sqrt(width*width+l*l);
        TextAt(690,469,530,$"Target width {w:F0} mm     /     Diagonal {Diag(w):F1} mm",18);
        if(onLift.frameChecks==15){
            TextAt(690,521,530,$"Front {w+d[1]-d[0]:F0} mm      Rear {w+d[3]-d[2]:F0} mm",19);
            TextAt(690,570,530,$"1 to 4   {Diag(w+d[3]-d[0]):F1} mm      2 to 3   {Diag(w+d[1]-d[2]):F1} mm",18);
        }else TextAt(690,521,530,"Measure all points to compare diagonals.",18,Fog);
        if(Btn(990,625,210,onLift.frameChecks!=15?"Next reading":"Find correction",false,!RackPass))GuideRack();
        if(Btn(690,625,290,"Open printable report",false,onLift.frameChecks==15)){
            try{
                var path=ExportAlignment();
                if(path!=null){
                    Application.OpenURL(new System.Uri(path).AbsoluteUri);
                    rackNote="Report saved. Press Ctrl+P in your browser.";
                }
            }catch(System.Exception ex){
                Debug.LogWarning(ex);
                rackNote="Could not open report. Check the player log.";
            }
        }
        TextAt(225,707,980,RackPass?"PASS    /    All four points within tolerance":onLift.frameChecks==15?"CORRECTION REQUIRED":"SURVEY INCOMPLETE",24,RackPass?Sea:Orange);
    }
 }
}
