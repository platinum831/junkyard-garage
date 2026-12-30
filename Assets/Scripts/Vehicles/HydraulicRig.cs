using UnityEngine;
using System.IO;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    public readonly Dictionary<string,Mesh> links=new Dictionary<string,Mesh>();
    public float machineScale;
    bool Machine(){
        bool backhoe=car.model==21;
        if(backhoe&&Jcb())return true;
        string key=backhoe?"skid-steer":car.model==19?"tow-truck":car.model==11?"mini-excavator":car.model==16?"skid-steer":null;
        if(key==null)return false;
        var asset=Resources.Load<TextAsset>("LocalFleet/"+key);
        var rear=backhoe?Resources.Load<TextAsset>("LocalFleet/mini-excavator"):null;
        if(!asset||(backhoe&&!rear))return false;
        bool mini=car.model==11,tow=car.model==19;
        float s=machineScale=tow?r/.515478f:mini?r/.31f:r/.4f;
        var groups=new Dictionary<string,List<int>>();
        var replacement=backhoe?null:Resources.Load<TextAsset>("ScoutRig"+car.model);
        foreach(var src in backhoe?new[]{asset,rear}:replacement?new[]{asset,replacement}:new[]{asset})
        using(var rd=new BinaryReader(new MemoryStream(src.bytes))){
            bool dig=src==rear;
            while(rd.BaseStream.Position<rd.BaseStream.Length){
                string node=rd.ReadString(),mat=rd.ReadString();
                int color=rd.ReadByte()<<16|rd.ReadByte()<<8|rd.ReadByte();
                int count=rd.ReadInt32(),size=rd.ReadInt32();
                bool originalLink=mini?(node=="tracks"||node=="undercarriage"||node=="blade"||node=="boom"||node=="stick"||node=="bucket"||node=="boom_swing"):tow?(node=="boom"||node=="lift"):(node=="arms"||node=="tool");
                if((replacement&&src==asset&&!originalLink)||(dig&&node!="boom"&&node!="stick"&&node!="bucket"&&node!="boom_swing")||node.StartsWith("wheel")||node=="rams"||node.Contains("_ram")){
                    rd.BaseStream.Position+=24*count+4*size;continue;
                }
                bool paint=mat=="paint"||mat=="body";
                bool window=mat.StartsWith("glass");
                int start=vertices.Count;
                for(int i=0;i<count;i++){
                    var v=P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    if(tow)v.z-=.5f;
                    if(dig)v=P(-v.x,v.y+.14f,-v.z-.99f);
                    vertices.Add(v*s);
                    var normal=P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    normals.Add(dig?P(-normal.x,normal.y,-normal.z):normal);
                    int tint=window?Glass:paint?body:mat.StartsWith("paint")?Mix(body,color,.32f):color;
                    if(node=="cab"&&v.y>(tow?2.68f:1.96f)&&!window)tint=roof;
                    colors.Add(ColorOf(tint));
                }
                for(int i=0;i<size;i+=3){
                    int a=start+rd.ReadInt32(),b=start+rd.ReadInt32(),c=start+rd.ReadInt32();
                    V mid=(vertices[a]+vertices[b]+vertices[c])/(3*s);
                    string group="fixed";
                    if(src==replacement)group=node=="service-1"?"fixed":node.Substring(7);
                    else if(dig&&node!="boom_swing")group=node;
                    else if(tow&&(node=="boom"||node=="lift"))group=node;
                    else if(tow&&node=="cab"&&mid.z>2.01f&&mid.y<2.07f)group="16";
                    else if(tow&&node=="cab"&&mid.y<2.68f&&Mathf.Abs(mid.x)>.56f)
                        group=(window?(mid.x<0?26:27):(mid.x<0?22:23)).ToString();
                    else if(mini&&(node=="boom"||node=="stick"||node=="bucket"||node=="blade"))group=node;
                    else if(mini&&node=="house"&&mid.z<-.22f&&mid.y>.84f)group="16";
                    else if(node=="arms"||node=="tool")group=node;
                    else if(!tow&&node=="cab"&&mid.y<1.96f&&Mathf.Abs(mid.x)>.24f)
                        group=(window?(mid.x<0?26:27):(mid.x<0?22:23)).ToString();
                    else if(!tow&&node=="body"&&mid.z<-.61f&&mid.y>1.06f)group="16";
                    if(!groups.TryGetValue(group,out var g))groups[group]=g=new List<int>();
                    g.Add(a);g.Add(b);g.Add(c);
                }
            }
        }
        foreach(var pair in groups){
            int begin=indices.Count;
            if(pair.Key=="fixed")indices.AddRange(pair.Value);
            else if(int.TryParse(pair.Key,out int part)){
                indices.AddRange(pair.Value);Part(part,begin);
            }else{
                var mesh=new Mesh{name=pair.Key};
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetNormals(normals);
                mesh.SetTriangles(pair.Value,0);mesh.RecalculateBounds();links.Add(pair.Key,mesh);
            }
        }
        if(replacement){
            importedBody=true;
            if(tow)extraAxle=1.13f*s;
            if(mini){
                Box(P(0,2.28f,-.1f)*s,P(1.08f,.075f,.98f)*s,roof);
                foreach(int side in new[]{-1,1})foreach(float z in new[]{-.53f,.33f})
                    Box(P(side*.48f,1.72f,z)*s,P(.05f,1.11f,.05f)*s,Trim);
            }
        }
        if(mini){
            foreach(int side in new[]{-1,1}){
                int edge=indices.Count;
                Box(P(side*.49f,1.39f,-.1f)*s,P(.04f,.23f,.84f)*s,body);
                Part(side<0?22:23,edge);
                edge=indices.Count;
                Box(P(side*.49f,1.86f,-.1f)*s,P(.015f,.71f,.84f)*s,Glass);
                Part(side<0?26:27,edge);
            }
        }
        int mark=indices.Count;
        Box((tow?P(0,1.34f,2.49f):mini?P(0,.83f,-.45f):P(0,.88f,-1.02f))*s,P(.78f,.41f,mini?.34f:.59f)*s,Steel);
        for(int k=-3;k<=3;k++)Box(P(k*.09f,tow?1.56f:1.1f,tow?2.49f:mini?-.45f:-1.02f)*s,P(.056f,.08f,mini?.29f:.48f)*s,Black);
        Part(17,mark);
        return true;
    }
 }
 public sealed class HydraulicRig:MonoBehaviour {
    Transform arm,tool,stick,blade;
    bool recovery,jcb;
    Transform rearBoom,rearStick,rearTool;
    float rearLift,rearReach,rearCurl;
    float reach,grade;
    float lift,curl;
    public float stroke,rearStroke;
    float scale;
    public bool IsDigger=>!recovery;
    public Transform Rear=>rearTool;
    public float Angle(bool rear)=>rear?rearCurl:curl;
    public V Payload(bool rear){
        if(rear)return new V(0,-.34f,.36f);
        if(stick)return new V(0,-.115f,-.176f)*scale;
        return jcb?new V(0,.18f,.48f):new V(0,-.048f,.31f)*scale;
    }
    public V LoadSize(bool rear){
        if(rear)return new V(.55f,.46f,.72f);
        if(stick)return new V(.38f,.24f,.44f)*scale;
        return jcb?new V(2.05f,.63f,.94f):new V(1.47f,.4f,.54f)*scale;
    }
    public V Lip(bool rear){
        if(rear)return rearTool.TransformPoint(new V(0,-.66f,.88f));
        V edge=stick?new V(0,-.24f,-.53f)*scale:jcb?new V(0,-.31f,1.06f):new V(0,-.29f,.65f)*scale;
        return tool.TransformPoint(edge);
    }
    readonly List<System.Action> cylinders=new List<System.Action>();
    public Transform Tool=>tool;
    Transform Joint(Transform parent,Mesh mesh,V pivot){
        var t=new GameObject(mesh.name+" pin").transform;
        t.SetParent(parent,false);t.position=transform.TransformPoint(pivot);
        var skin=new GameObject(mesh.name);skin.transform.SetParent(t,false);
        skin.transform.position=transform.position;
        GetComponent<YardFleet>().AttachOwned(skin,mesh);return t;
    }
    void Ram(Transform from,Transform to,V start,V end,float radius){
        var a=from.InverseTransformPoint(transform.TransformPoint(start));
        var b=to.InverseTransformPoint(transform.TransformPoint(end));
        Transform Shaft(float width,Color color){
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.GetComponent<Collider>().enabled=false;
            obj.transform.SetParent(transform,false);
            var props=new MaterialPropertyBlock();props.SetColor("_Color",color);
            obj.GetComponent<Renderer>().SetPropertyBlock(props);
            return obj.transform;
        }
        var tube=Shaft(radius,Color.black);var rod=Shaft(radius*.57f,Color.gray);
        float barrel=(start-end).magnitude*.56f;
        cylinders.Add(()=>{
            V u=from.TransformPoint(a),v=to.TransformPoint(b),dir=(v-u).normalized;
            float len=V.Distance(u,v),outer=Mathf.Min(barrel,len*.94f);
            tube.up=rod.up=dir;tube.position=u+dir*outer*.5f;rod.position=(u+v)*.5f;
            tube.localScale=new V(radius,outer*.5f,radius);
            rod.localScale=new V(radius*.56f,len*.5f,radius*.56f);
        });
    }
    internal void Fit(Coachwork builder){
        var links=builder.links;float s=scale=builder.machineScale;
        if(builder.jcb){
            jcb=true;
            arm=Joint(transform,links["arms"],new V(0,1.93f,.35f));
            tool=Joint(arm,links["tool"],new V(0,.28f,2.79f));
            rearBoom=Joint(transform,links["boom"],new V(0,1.03f,-2.78f));
            rearStick=Joint(rearBoom,links["stick"],new V(0,3.02f,-3.85f));
            rearTool=Joint(rearStick,links["bucket"],new V(0,.71f,-4.26f));
            foreach(float x in new[]{-.74f,.74f}){
                Ram(transform,arm,new V(x,.82f,.28f),new V(x,1.53f,1.62f),.115f);
                Ram(arm,tool,new V(x,1.48f,1.71f),new V(x,.87f,2.86f),.09f);
            }
            Ram(transform,rearBoom,new V(0,1.32f,-2.41f),new V(0,1.58f,-3.07f),.145f);
            Ram(rearBoom,rearStick,new V(0,1.51f,-2.97f),new V(0,3.23f,-3.88f),.128f);
            Ram(rearStick,rearTool,new V(0,2.94f,-4.02f),new V(0,.78f,-4.42f),.12f);
            Move(0,0,0);return;
        }
        if(links.ContainsKey("lift")){
            recovery=true;
            arm=Joint(transform,links["boom"],new V(0,2.1655f,-3)*s);
            tool=Joint(transform,links["lift"],new V(0,.4355f,-4.28f)*s);
            Ram(transform,arm,new V(0,1.8355f,-3.46f)*s,new V(0,2.1f,-3.86f)*s,.14f*s);
            Move(0,0,0);return;
        }
        if(links.ContainsKey("stick")&&!links.ContainsKey("arms")){
            arm=Joint(transform,links["boom"],new V(0,.74f,.54f)*s);
            stick=Joint(arm,links["stick"],new V(0,1.54f,2.26f)*s);
            tool=Joint(stick,links["bucket"],new V(0,.56f,2.8f)*s);
            blade=Joint(transform,links["blade"],new V(0,.3f,.3f)*s);
            Ram(transform,arm,new V(0,.65f,.69f)*s,new V(0,1.15f,1.23f)*s,.108f*s);
            Ram(arm,stick,new V(0,1.48f,1.37f)*s,new V(0,1.77f,2.24f)*s,.096f*s);
            Ram(stick,tool,new V(0,1.4f,2.45f)*s,new V(0,.61f,2.93f)*s,.083f*s);
            Ram(transform,blade,new V(0,.37f,.34f)*s,new V(0,.2f,.87f)*s,.09f*s);
            Move(0,0,0);return;
        }
        if(links.ContainsKey("stick")){
            V Rear(float y,float z)=>new V(0,y+.14f,-z-.99f)*s;
            rearBoom=Joint(transform,links["boom"],Rear(.74f,.54f));
            rearStick=Joint(rearBoom,links["stick"],Rear(1.54f,2.26f));
            rearTool=Joint(rearStick,links["bucket"],Rear(.56f,2.8f));
            Ram(transform,rearBoom,Rear(.65f,.69f),Rear(1.15f,1.23f),.108f*s);
            Ram(rearBoom,rearStick,Rear(1.48f,1.37f),Rear(1.77f,2.24f),.096f*s);
            Ram(rearStick,rearTool,Rear(1.4f,2.45f),Rear(.61f,2.93f),.083f*s);
        }
        arm=Joint(transform,links["arms"],new V(0,1.62f,-.9f)*s);
        tool=Joint(arm,links["tool"],new V(0,.84f,1.4f)*s);
        foreach(float side in new[]{-.71f,.71f}){
            Ram(transform,arm,new V(side,.88f,-1.24f)*s,new V(side,1.43f,-.11f)*s,.105f*s);
            Ram(arm,tool,new V(side,1.3f,.66f)*s,new V(side,1.03f,1.44f)*s,.084f*s);
        }
        Move(0,0,0);
    }
    public void Move(float up,float tilt,float dt,float extend=0,float push=0,float scoop=0){
        float before=curl,back=rearCurl;
        if(rearBoom){
            rearLift=Mathf.Clamp(rearLift+extend*dt*32,jcb?-34:-32,jcb?26:58);
            rearReach=Mathf.Clamp(rearReach+push*dt*38,-56,42);
            rearCurl=Mathf.Clamp(rearCurl+scoop*dt*45,-60,65);
            rearBoom.localRotation=Quaternion.Euler(rearLift,0,0);
            rearStick.localRotation=Quaternion.Euler(rearReach,0,0);
            rearTool.localRotation=Quaternion.Euler(-rearCurl,0,0);
        }
        lift=Mathf.Clamp(lift+up*dt*32,jcb?-22:-27,58);
        curl=Mathf.Clamp(curl+tilt*dt*43,-46,31);
        stroke+=curl-before;rearStroke+=rearCurl-back;
        if(recovery){
            lift=Mathf.Clamp(lift,-8,41);
            curl=Mathf.Clamp(curl,-8,84);
            arm.localRotation=Quaternion.Euler(lift,0,0);
            tool.localRotation=Quaternion.Euler(-curl,0,0);
            foreach(var redraw in cylinders)redraw();
            return;
        }
        if(stick){
            lift=Mathf.Clamp(lift,-42,49);
            reach=Mathf.Clamp(reach+extend*dt*38,-53,41);
            grade=Mathf.Clamp(grade+push*dt*24,0,28);
            blade.localRotation=Quaternion.Euler(-grade,0,0);
            stick.localRotation=Quaternion.Euler(-reach,0,0);
        }
        arm.localRotation=Quaternion.Euler(-lift,0,0);
        tool.localRotation=Quaternion.Euler(stick?lift+reach+curl:lift-curl,0,0);
        foreach(var update in cylinders)update();
    }
    internal Transform implementLoad;
    internal ProjectCar machine;
    public void Drive(){
        if(machine!=null&&IsDigger){
            if(!machine.HydraulicsLive)return;
            for(int n=0;n<=9;n++)if(GameKeys.Held((KeyCode)((int)KeyCode.Keypad0+n))){
                machine.PumpHours(Time.fixedDeltaTime);break;
            }
        }
        float Axis(KeyCode p,KeyCode n)=>(GameKeys.Held(p)?1:0)-(GameKeys.Held(n)?1:0);
        Move(Axis(KeyCode.Keypad8,KeyCode.Keypad2),Axis(KeyCode.Keypad6,KeyCode.Keypad4),Time.fixedDeltaTime,Axis(KeyCode.Keypad9,KeyCode.Keypad7),Axis(KeyCode.Keypad3,KeyCode.Keypad1),Axis(KeyCode.Keypad5,KeyCode.Keypad0));
    }
 }
}
