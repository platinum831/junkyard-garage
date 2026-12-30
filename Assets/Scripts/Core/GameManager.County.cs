using UnityEngine;
namespace JunkyardGarage {
 public sealed partial class GameManager {
    void CountyMap(){
        if(label==null)label=new GUIStyle(GUI.skin.label){wordWrap=true,padding=new RectOffset()};
        var before=GUI.matrix;
        float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*scale)*.5f,(Screen.height-900*scale)*.5f),Quaternion.identity,Vector3.one*scale);
        float X(float x)=>660+1.44f*x;
        float Z(float z)=>439-1.44f*z;
        Block(190,28,1060,844,Ink);Block(190,28,1060,5,Orange);
        TextAt(228,44,800,"MILL RIVER   /   COUNTY ROAD MAP",23,Orange);
        TextAt(805,44,224,Y.SeasonName+"   "+Mathf.RoundToInt(Y.snow*30)+" cm",18,Sea);TextAt(1042,44,195,"NORTH   ↑",18);
        Block(X(-300),Z(245),864,706,new Color(.16f,.25f,.22f));
        Block(X(108),Z(245),36*1.44f,706,new Color(.11f,.44f,.56f));
        void Street(float x,float z,float width,float length)=>Block(X(x-width/2),Z(z+length/2),1.44f*width,1.44f*length,new Color(.63f,.68f,.65f));
        foreach(int s in new[]{-1,1}){
            Street(0,s*180,486,6);Street(s*240,0,6,360);Street(s*96,0,6,360);
            Street(0,s*28,62,6);Street(s*28,0,6,56);Street(s*134,2,212,6);
        }
        Street(162,0,6,360);Street(-28,104,6,152);Street(0,-104,6,152);
        if(Y.FloodDepth>0){
            float bank=18+65*Y.FloodDepth;
            Block(X(126-bank),Z(245),bank*2.88f,706,new Color(.15f,.56f,.74f,.64f));
        }
        foreach(float z in new[]{-180,2,180})Block(X(108),Z(z)-5,52,10,Orange);
        void Place(float x,float z,string caption){
            Block(X(x)-4,Z(z)-4,8,8,Orange);
            TextAt(X(x)+9,Z(z)-18,236,caption,17);
        }
        if(payload!=null&&FreightOpen)Place(FreightGate.x,FreightGate.z+17,"L  +$"+FreightPay+" delivery");
        Place(-149,32,Y.heavyYard?"Heavy yard":"Heavy yard  $3,500");Place(-187,116,"Freight depot");Place(-164,-107,"Race shop");Place(-178,-54,"Slalom");
        Place(52,135,"River Inn");Place(194,53,"Marina");Place(205,-99,"Sawmill");
        Place(-8,-12,"Garage");Place(48,-52,"Parts");Place(48,-16,"Diner");
        TextAt(X(108)+6,Z(102),240,Y.FloodDepth>0?"FLOOD   "+Mathf.RoundToInt(100*Y.FloodDepth)+" cm":"Mill River   +"+Y.riverRise.ToString("F1")+" m",16);
        int recovered=0;
        for(int i=0;i<FindSpots.Length;i++)if((Y.collectedSites&(1<<i))!=0)recovered++;
        TextAt(228,777,953,"Salvage   "+recovered+" / "+FindSpots.Length+"   ·   Search off road. Walk up and press E to recover.",17,Sea);
        foreach(var lake in Lakes)Block(X(lake.x)-20,Z(lake.z)-20,40,40,Y.Season==3?Ivory:new Color(.15f,.45f,.63f));
        if(terrainOwner==Y)foreach(var spot in BadPavement){
            float d=Depth(Mathf.RoundToInt((spot.x+300)/Cell),Mathf.RoundToInt((spot.z+260)/Cell));
            if(d>.055f)Block(X(spot.x)-3,Z(spot.z)-3,7,7,new Color(1,.24f,.1f));
        }
        foreach(var pump in Pumps)Place(pump.x,pump.z,"Fuel");
        if(Y.RoadCall)Place(CallSite.x,CallSite.z,"Jump start   $125");
        foreach(var gate in CrawlGates)Block(X(gate.x)-3,Z(gate.z)-3,6,6,Sea);
        Place(CrawlGates[0].x,CrawlGates[0].z,"Rock trail");
        Place(-196,-144,"Meet");Place(-158,-29,"Derby");
        if(Y.heavyYard){Place(-178,-18,"Road");Place(-178,56,"Foundation");}
        if(Y.heavyYard)Place(-116,74,"Timber");
        if(Y.heavyYard&&Y.Season==3)Place(-210,2,"Plow");
        for(int id=0;id<3;id++)Place(YardEconomy.Sites[id].x,158,(Y.Lots[id].Trading?"Open ":Y.Lots[id].owned?"* ":"")+YardEconomy.Zones[id]);
        for(int id=0;id<2;id++)Place(YardEconomy.Vendors[id].x,11,YardEconomy.Shops[id]);
        Place(-47,-13,"Parts dock");
        foreach(var lostBox in Y.Freight)if(lostBox.lost)Place(lostBox.ground.x,lostBox.ground.z,"Lost #"+lostBox.id);
        var tracked=Y.Freight.Find(p=>p.id==locatePart);
        if(tracked!=null&&!tracked.lost){
            var markerPos=tracked.visual?tracked.visual.position:tracked.Position;
            Place(markerPos.x,markerPos.z,"Order #"+tracked.id);
        }
        Place(-74,46,Y.homeowner?"Home":"For sale");
        Place(-55,72,Y.tenant?"Apartment":"Rental");
        if(Y.gps>0){var target9=PhonePoint(Y.gps);Block(X(target9.x)-8,Z(target9.z)-8,16,16,Sea);}
        Vector3 p=driving?Car.transform.position:Player.transform.position;
        Block(X(p.x)-9,Z(p.z)-9,18,18,Ink);Block(X(p.x)-6,Z(p.z)-6,12,12,Sea);
        TextAt(230,813,880,"Green   You     /     Orange   Bridges     /     Red   Potholes     /     Release M to close",18,Sea);
        GUI.matrix=before;
    }
 }
}
