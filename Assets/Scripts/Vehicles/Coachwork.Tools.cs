using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace JunkyardGarage {
 internal sealed partial class Coachwork {
    // Local +Z points away from the mounting surface. Tool units are socket radii.
    public Mesh Hardware(bool bolt){
        V Z(float t)=>V.forward*t;
        if(bolt){
            Tube(Z(-2.62f),Z(.13f),.49f,Steel,20);
            for(int j=0;j<14;j++)Tube(Z(-2.61f+.188f*j),Z(-2.524f+.188f*j),.552f,Chrome,16);
            Tube(Z(0),Z(.13f),1.29f,Steel,36);
            Tube(Z(.13f),Z(.88f),1,Chrome,6);
            Tube(Z(.88f),Z(.895f),.49f,Trim,6);
            Tube(Z(.895f),Z(.906f),.37f,Steel,6);
        }else{
            Tube(Z(-.08f),Z(.14f),1.44f,Rubber,24);
            Tube(Z(.14f),Z(.36f),.88f,0xe08a21,20);
            Tube(Z(.36f),Z(.53f),.44f,Chrome,12);
        }
        return Finish(bolt?"Thread and hex head":"Grip pad");
    }
    public Mesh SocketTool(bool ratchet){
        V Z(float t)=>V.forward*t;
        if(ratchet){
            Tube(Z(.24f),Z(2.24f),1.18f,Chrome,32,1.015f);
            Tube(Z(1.86f),Z(2.44f),1.18f,Steel,28);
            Tube(Z(2.44f),Z(4.47f),.59f,Chrome);
            Tube(Z(4.14f),Z(4.5f),.88f,Black);
            Tube(Z(4.48f),Z(5.82f),1.72f,Chrome,32);
            Tube(Z(5.82f),Z(5.94f),1.35f,Trim,28);
            Tube(Z(5.94f),Z(6.1f),.65f,Steel,28);
            Box(P(0,-1,6),P(.42f,.68f,.25f),0xd44420);
            Tube(P(0,-1.28f,5.17f),P(0,-10,5.17f),.635f,Steel);
            Tube(P(0,-8,5.17f),P(0,-17,5.17f),.977f,Rubber,20);
            for(int i=0;i<6;i++)Tube(P(0,-9-i*1.16f,5.17f),P(0,-9.28f-i*1.16f,5.17f),1.014f,0xc54822,20);
            Tube(P(0,-17,5.17f),P(0,-17.3f,5.17f),1.03f,Chrome);
        }else{
            Tube(Z(.49f),Z(6.6f),.49f,Chrome,16);
            Tube(Z(1),Z(2.5f),.86f,Steel);
            Tube(P(-4,0,6.6f),P(4,0,6.6f),.72f,0xd85427);
            for(int j=-1;j<=1;j+=2){
                Line(P(j*1.56f,0,.13f),P(j*1.56f,0,2),.48f,Steel);
                Line(P(j*1.56f,0,2),P(0,0,2.35f),.48f,Steel);
            }
        }
        return Finish(ratchet?"Socket and reversible ratchet":"T-handle puller");
    }
 }
}
