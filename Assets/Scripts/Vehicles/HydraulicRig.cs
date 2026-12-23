using UnityEngine;
using System.IO;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    public readonly Dictionary<string,Mesh> links=new Dictionary<string,Mesh>();
    public float machineScale;
    bool Machine(){
        string key=car.model==16?"skid-steer":null;
        if(key==null)return false;
        var asset=Resources.Load<TextAsset>("LocalFleet/"+key);
        if(!asset)return false;
        float s=machineScale=r/.4f;
        var groups=new Dictionary<string,List<int>>();
        using(var rd=new BinaryReader(new MemoryStream(asset.bytes))){
            while(rd.BaseStream.Position<rd.BaseStream.Length){
                string node=rd.ReadString(),mat=rd.ReadString();
                int color=rd.ReadByte()<<16|rd.ReadByte()<<8|rd.ReadByte();
                int count=rd.ReadInt32(),size=rd.ReadInt32();
                if(node.StartsWith("wheel")||node=="rams"){
                    rd.BaseStream.Position+=24*count+4*size;continue;
                }
                bool paint=mat=="paint"||mat=="body";
                bool window=mat.StartsWith("glass");
                int start=vertices.Count;
                for(int i=0;i<count;i++){
                    var v=P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                    vertices.Add(v*s);
                    normals.Add(P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle()));
                    int tint=window?Glass:paint?body:mat.StartsWith("paint")?Mix(body,color,.32f):color;
                    if(node=="cab"&&v.y>1.96f&&!window)tint=roof;
                    colors.Add(ColorOf(tint));
                }
                for(int i=0;i<size;i+=3){
                    int a=start+rd.ReadInt32(),b=start+rd.ReadInt32(),c=start+rd.ReadInt32();
                    V mid=(vertices[a]+vertices[b]+vertices[c])/(3*s);
                    string group="fixed";
                    if(node=="arms"||node=="tool")group=node;
                    else if(node=="cab"&&mid.y<1.96f&&Mathf.Abs(mid.x)>.24f)
                        group=(window?(mid.x<0?26:27):(mid.x<0?22:23)).ToString();
                    else if(node=="body"&&mid.z<-.61f&&mid.y>1.06f)group="16";
                    if(!groups.TryGetValue(group,out var g))groups[group]=g=new List<int>();
                    g.Add(a);g.Add(c);g.Add(b);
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
        int mark=indices.Count;
        Box(P(0,.88f,-1.02f)*s,P(.78f,.41f,.59f)*s,Steel);
        for(int k=-3;k<=3;k++)Box(P(k*.09f,1.1f,-1.02f)*s,P(.056f,.08f,.48f)*s,Black);
        Part(17,mark);
        return true;
    }
 }
 public sealed class HydraulicRig:MonoBehaviour {
    Transform arm,tool;
    float lift,curl;
    readonly List<System.Action> cylinders=new List<System.Action>();
    public Transform Tool=>tool;
    Transform Joint(Transform parent,Mesh mesh,V pivot){
        var t=new GameObject(mesh.name+" pin").transform;
        t.SetParent(parent,false);t.position=transform.TransformPoint(pivot);
        var skin=new GameObject(mesh.name);skin.transform.SetParent(t,false);
        skin.transform.position=transform.position;
        YardFleet.Attach(skin,mesh);return t;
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
            obj.GetComponent<MeshFilter>().sharedMesh=Instantiate(obj.GetComponent<MeshFilter>().sharedMesh);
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
        var links=builder.links;float s=builder.machineScale;
        arm=Joint(transform,links["arms"],new V(0,1.62f,-.9f)*s);
        tool=Joint(arm,links["tool"],new V(0,.84f,1.4f)*s);
        foreach(float side in new[]{-.71f,.71f}){
            Ram(transform,arm,new V(side,.88f,-1.24f)*s,new V(side,1.43f,-.11f)*s,.105f*s);
            Ram(arm,tool,new V(side,1.3f,.66f)*s,new V(side,1.03f,1.44f)*s,.084f*s);
        }
        Move(0,0,0);
    }
    public void Move(float up,float tilt,float dt){
        lift=Mathf.Clamp(lift+up*dt*32,-9,58);
        curl=Mathf.Clamp(curl+tilt*dt*43,-46,31);
        arm.localRotation=Quaternion.Euler(-lift,0,0);
        tool.localRotation=Quaternion.Euler(lift-curl,0,0);
        foreach(var update in cylinders)update();
    }
    public void Drive(){
        float Axis(KeyCode p,KeyCode n)=>(Input.GetKey(p)?1:0)-(Input.GetKey(n)?1:0);
        Move(Axis(KeyCode.Keypad8,KeyCode.Keypad2),Axis(KeyCode.Keypad6,KeyCode.Keypad4),Time.fixedDeltaTime);
    }
 }
}
