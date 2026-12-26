using System.Collections.Generic;
using UnityEngine;

namespace JunkyardGarage
{
    public static partial class WorldBuilder
    {
        private static void BuildOuterBuildings()
        {
            Building("Diner", 48f, -16f, 16f, 22f, 5.9f, Face.West, "#b54a3c", "#f2e3c8", "DINER", "#ffe7b0", 1, 1.15f);
            Building("Motel", -48f, -18f, 16f, 22f, 5.6f, Face.East, "#b0663a", "#f0d8b0", "MOTEL", "#ffe7b0", 1, 1.15f);
            Building("Library", 20f, 49f, 22f, 15f, 7.9f, Face.South, "#b7a88d", "#5a5148", "LIBRARY", "#fff1d6", 2, 1.05f);
            Building("Warehouse", -48f, 23f, 16f, 22f, 6.6f, Face.East, "#62707a", "#39434b", "WAREHOUSE", "#ffd9a0", 1, 1.0f);
            Building("Hardware", 48f, 21f, 16f, 22f, 5.9f, Face.West, "#7a5a3e", "#f0c070", "HARDWARE", "#ffe7b0", 1, 1.0f);
            Building("Apartments", 48f, 52f, 20f, 16f, 9.6f, Face.West, "#8b8175", "#4b4640", "APARTMENTS", "#fff1d6", 2, 1.0f);
            Building("HillsideHomes", -48f, 53f, 20f, 16f, 6.5f, Face.East, "#9a7c62", "#4a3e33", "HILLSIDE HOMES", "#ffe7b0", 1, 0.86f);
            Building("AutoParts", 48f, -52f, 20f, 16f, 7.0f, Face.West, "#4f6b80", "#d8d2c4", "AUTO PARTS", "#ffe7b0", 2, 1.0f);
            Building("SouthsideHomes", -48f, -53f, 20f, 16f, 6.5f, Face.East, "#8f6f55", "#40352b", "SOUTHSIDE HOMES", "#ffe7b0", 1, 0.82f);
        }

        private static void Building(string name, float x, float z, float width, float depth, float height, Face front,
            string wallHex, string trimHex, string sign, string signHex, int windowRows, float signScale)
        {
            var exterior=CountyBuilding(name,root,new Vector3(x,0,z),FaceRot(front));
            if(exterior){
                Sign(exterior.transform,name+"_Sign",sign,new Vector3(0,height-1,-(front==Face.South?depth:width)*.5f-.24f),
                    Quaternion.identity,Mathf.Min((front==Face.South?width:depth)-1,sign.Length*.51f+1.52f),.98f,.12f*signScale,Mat.Hex(signHex),Lit("#263139",.2f));
                return;
            }
            Transform g = new GameObject(name).transform;
            g.SetParent(root, false);

            Material wall = Lit(wallHex, 0.12f);
            Material trim = Lit(trimHex, 0.18f);
            Material dark = Lit("#24282d", 0.20f);
            Vector3 center = new Vector3(x, height * 0.5f, z);
            Vector3 size = new Vector3(width, height, depth);

            Box(g, "Walls", center, size, wall, true);
            Box(g, "Roof", new Vector3(x, height + 0.20f, z), new Vector3(width + 0.9f, 0.36f, depth + 0.9f), dark);
            Box(g, "Cornice", new Vector3(x, height - 0.16f, z), new Vector3(width + 0.3f, 0.26f, depth + 0.3f), trim);
            Box(g, "RoofUnit", new Vector3(x + width * 0.22f, height + 0.95f, z + depth * 0.10f), new Vector3(2.2f, 1.1f, 1.6f), dark);

            float along = (front == Face.South) ? width : depth;
            int cols = Mathf.Max(4, Mathf.RoundToInt(along / 3.0f));
            float winW = 1.45f;
            float winH = 1.5f;
            float groundY = 2.10f;
            float upperY = height - 2.75f;
            Quaternion faceRotation = FaceRot(front);
            Vector3 faceEuler = faceRotation.eulerAngles;

            for (int row = 0; row < windowRows; row++)
            {
                float y = (row == 0) ? groundY : upperY;
                if (row == 1 && upperY < groundY + 2.0f)
                {
                    continue;
                }
                for (int c = 0; c < cols; c++)
                {
                    float u = -along * 0.5f + along * ((c + 0.5f) / cols);
                    if (row == 0 && Mathf.Abs(u) < 1.35f)
                    {
                        continue;
                    }
                    BoxRot(g, "WindowFrame", FacePos(front, center, size, u, y, 0.04f), FaceSize(front, winW + 0.24f, winH + 0.24f, 0.08f), faceEuler, dark, false, false);
                    BoxRot(g, "Window", FacePos(front, center, size, u, y, 0.085f), FaceSize(front, winW, winH, 0.04f), faceEuler, windowMat, false, false);
                }
            }

            // Front door, centered on the facade.
            float doorW = 1.9f;
            float doorH = 2.7f;
            BoxRot(g, "DoorFrame", FacePos(front, center, size, 0f, doorH * 0.5f, 0.05f), FaceSize(front, doorW + 0.3f, doorH + 0.2f, 0.08f), faceEuler, dark, false);
            BoxRot(g, "Door", FacePos(front, center, size, 0f, doorH * 0.5f, 0.095f), FaceSize(front, doorW, doorH, 0.06f), faceEuler, trim, false);
            BoxRot(g, "DoorGlass", FacePos(front, center, size, 0f, 2.0f, 0.135f), FaceSize(front, doorW * 0.55f, 0.8f, 0.03f), faceEuler, windowMat, false, false);

            // Sign board near the top of the facade.
            float charSize = 0.12f * signScale;
            float signWidth = Mathf.Min(along - 1.4f, sign.Length * 0.42f * signScale + 1.2f);
            float signY = height - 1.03f;
            Sign(g, name + "_Sign", sign, FacePos(front, center, size, 0f, signY, 0.06f), faceRotation, signWidth, 0.9f, charSize, Mat.Hex(signHex), dark);
        }

        private static Vector3 FacePos(Face front, Vector3 center, Vector3 size, float u, float y, float outOffset)
        {
            switch (front)
            {
                default:
                case Face.South:
                    return new Vector3(center.x + u, y, center.z - size.z * 0.5f - outOffset);
                case Face.West:
                    return new Vector3(center.x - size.x * 0.5f - outOffset, y, center.z + u);
                case Face.East:
                    return new Vector3(center.x + size.x * 0.5f + outOffset, y, center.z + u);
            }
        }

        private static Vector3 FaceSize(Face front, float uSize, float height, float thickness)
        {
            // Width runs along local X. FaceRot turns that axis to follow the wall.
            return new Vector3(uSize, height, thickness);
        }

        private static Quaternion FaceRot(Face front)
        {
            switch (front)
            {
                default:
                case Face.South:
                    return Quaternion.identity;
                case Face.West:
                    return Quaternion.Euler(0f, 90f, 0f);
                case Face.East:
                    return Quaternion.Euler(0f, -90f, 0f);
            }
        }

        private static void BuildStreetLights(List<Light> streetLights)
        {
            float[] sideEastWest = { -20f, 0f, 20f };
            float[] sideNorthSouth = { -24f, 0f, 24f };
            for (int i = 0; i < 3; i++)
            {
                AddStreetLight(new Vector3(35.2f, 0.035f, sideEastWest[i]), new Vector3(-1f, 0f, 0f), sideEastWest[i] == 0f, streetLights);
                AddStreetLight(new Vector3(-35.2f, 0.035f, sideEastWest[i]), new Vector3(1f, 0f, 0f), sideEastWest[i] == 0f, streetLights);
                AddStreetLight(new Vector3(sideNorthSouth[i], 0.035f, 35.2f), new Vector3(0f, 0f, -1f), sideNorthSouth[i] == 0f, streetLights);
                AddStreetLight(new Vector3(sideNorthSouth[i], 0.035f, -35.2f), new Vector3(0f, 0f, 1f), sideNorthSouth[i] == 0f, streetLights);
            }
        }

        private static void AddStreetLight(Vector3 basePos, Vector3 armDirection, bool realLight, List<Light> streetLights)
        {
            Material pole = Lit("#363b41", 0.35f, 0.5f);
            var lamp=YardProp(146,basePos+armDirection*.504f,Quaternion.FromToRotation(Vector3.left,armDirection).eulerAngles.y);
            if(lamp){
                var poleHit=lamp.gameObject.AddComponent<BoxCollider>();
                poleHit.center=new Vector3(.504f,0,0);poleHit.size=new Vector3(.24f,5.5f,.24f);
            }else Cyl(root, "StreetPole", basePos + Vector3.up * 2.75f, 0.11f, 5.5f, pole, true);

            bool alongX = Mathf.Abs(armDirection.x) > 0.5f;
            Vector3 armCenter = basePos + Vector3.up * 5.48f + armDirection * 1.2f;
            Vector3 armSize = alongX ? new Vector3(2.4f, 0.12f, 0.14f) : new Vector3(0.14f, 0.12f, 2.4f);
            if(!lamp)Box(root, "StreetArm", armCenter, armSize, pole);

            Vector3 lampCenter = basePos + Vector3.up * 5.34f + armDirection * 2.3f;
            if(lamp)lampCenter=basePos+Vector3.up*5.35f+armDirection*.99f;
            Box(root, "StreetLamp", lampCenter, new Vector3(0.55f, 0.16f, 0.55f), lampMat, false, false);

            if (realLight)
            {
                GameObject lightGo = new GameObject("StreetLight");
                lightGo.transform.SetParent(root, false);
                lightGo.transform.localPosition = basePos + Vector3.up * 5.15f + armDirection * 2.3f;
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 20f;
                light.intensity = 1.6f;
                light.color = new Color(1f, 0.84f, 0.62f, 1f);
                light.shadows = LightShadows.None;
                light.enabled = false;
                streetLights.Add(light);
            }
        }

        private static void BuildTrees()
        {
            Material trunk = Lit("#5a4330", 0.08f);
            Material[] leaves =
            {
                Lit("#3f6b3a", 0.05f),
                Lit("#4c7a40", 0.05f),
                Lit("#37603d", 0.05f)
            };

            Vector3[] parkTrees =
            {
                new Vector3(4.6f, 0f, -15.5f), new Vector3(17.0f, 0f, -15.0f), new Vector3(18.0f, 0f, -4.5f),
                new Vector3(4.8f, 0f, 12.5f), new Vector3(16.6f, 0f, 11.0f), new Vector3(17.5f, 0f, 17.5f),
                new Vector3(5.0f, 0f, 18.3f)
            };
            for (int i = 0; i < parkTrees.Length; i++)
            {
                Tree("ParkTree", parkTrees[i], 0.92f + (i % 3) * 0.08f, true, trunk, leaves[i % leaves.Length]);
            }

            Vector3[] sideTrees =
            {
                new Vector3(-12f, 0f, 39.5f), new Vector3(48f, 0f, 39.5f),
                new Vector3(59.5f, 0f, 12f), new Vector3(-59.5f, 0f, 12f),
                new Vector3(59.5f, 0f, -38f), new Vector3(-59.5f, 0f, -38f)
            };
            for (int i = 0; i < sideTrees.Length; i++)
            {
                Tree("SideTree", sideTrees[i], 1.05f, true, trunk, leaves[(i + 1) % leaves.Length]);
            }

            // Tree line near the town boundary.
            int index = 0;
            for (float p = -63f; p <= 63.01f; p += 10.5f)
            {
                if(Mathf.Abs(p)<10||Mathf.Abs(p+28)<8)continue;
                float scale = 0.95f + (index % 4) * 0.10f;
                Tree("TreeLine", new Vector3(p, 0f, 63.5f), scale, true, trunk, leaves[index % leaves.Length]);
                Tree("TreeLine", new Vector3(p, 0f, -63.5f), scale, true, trunk, leaves[(index + 1) % leaves.Length]);
                index++;
            }
            for (float p = -63f; p <= 63.01f; p += 10.5f)
            {
                if(Mathf.Abs(p)<10||Mathf.Abs(p+28)<8)continue;
                float scale = 0.95f + (index % 4) * 0.10f;
                Tree("TreeLine", new Vector3(63.5f, 0f, p), scale, true, trunk, leaves[(index + 2) % leaves.Length]);
                Tree("TreeLine", new Vector3(-63.5f, 0f, p), scale, true, trunk, leaves[index % leaves.Length]);
                index++;
            }
        }

        static Mesh pineCrown;
        static Mesh PineCrown(){
            if(pineCrown)return pineCrown;
            var verts=new System.Collections.Generic.List<Vector3>();
            var faces=new System.Collections.Generic.List<int>();
            for(int tier=0;tier<9;tier++){
                float baseY=1.06f+tier*.475f;
                float reach=1.61f-tier*.136f;
                Vector3 Tip(int j,float depth){
                    float a=j*Mathf.PI/17+tier*1.63f;
                    float d=depth*reach*(j%2==0?1:.57f)*(.96f+.11f*Mathf.Cos(a*7));
                    return new Vector3(d*Mathf.Cos(a),baseY+(.22f+.15f*Mathf.Sin(a*4))*(j%2)-depth*.17f,d*Mathf.Sin(a));
                }
                for(int j=0;j<34;j++){
                    int v=verts.Count;
                    verts.Add(Tip(j,1));verts.Add(new Vector3(0,baseY+1.24f,0));verts.Add(Tip(j+1,1));
                    verts.Add(new Vector3(0,baseY+.03f,0));
                    faces.AddRange(new[]{v,v+1,v+2,v,v+2,v+3});
                }
            }
            pineCrown=new Mesh{name="County pine canopy"};
            pineCrown.SetVertices(verts);pineCrown.SetTriangles(faces,0);pineCrown.RecalculateNormals();return pineCrown;
        }
        private static void Tree(string name, Vector3 pos, float scale, bool collider, Material trunkMaterial, Material leafMaterial)
        {
            Transform g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.localPosition = pos;

            // Keep the anchor on the parent. The crown must never catch a winch ray.
            int seed=Mathf.Abs(Mathf.RoundToInt(pos.x*113+pos.z*47));
            bool wild=name=="Valley pine"||name=="Riverside";
            string kind=wild?(seed%5==0?"Birch":seed%2==0?"Fir":"Spruce"):
                (seed%9==0?"Maple":seed%3==0?"Birch":"Oak");
            var crown=CountyBuilding(kind,g,Vector3.zero,Quaternion.Euler(0,seed%360,0),true);
            if(crown){
                float s=scale*(wild?.76f:.91f);
                crown.transform.localScale=new Vector3(s,s*(.94f+.025f*(seed%7)),s);
                if(collider){
                    var bark=g.gameObject.AddComponent<CapsuleCollider>();
                    bark.height=3.2f*s;bark.center=Vector3.up*bark.height*.5f;
                    bark.radius=(kind=="Birch"?.17f:.225f)*s;
                }
                return;
            }
            if(name=="ParkTree"||name=="SideTree"||name=="TreeLine"){
                var tree=NatureModel(Mathf.Sin(pos.x*5+pos.z)>0?"Tree Type1 04":"Tree Type3 04");
                if(tree){
                    var plant=UnityEngine.Object.Instantiate(tree,g,false);
                    plant.transform.localPosition=Vector3.zero;
                    plant.transform.localScale*=scale*.77f;
                    plant.transform.Rotate(Vector3.up,pos.x*41+pos.z*23,Space.World);
                    if(collider&&!plant.GetComponentInChildren<Collider>()){
                        var trunk=g.gameObject.AddComponent<CapsuleCollider>();
                        trunk.height=3*scale;trunk.center=Vector3.up*1.5f*scale;trunk.radius=.22f*scale;
                    }
                    return;
                }
            }
            float trunkHeight = 2.6f * scale;
            Cyl(g, "Trunk", new Vector3(0f, trunkHeight * 0.5f, 0f), 0.22f * scale, trunkHeight, trunkMaterial, collider);
            if(name.Contains("pine")||name.Contains("Riverside")){
                var bough=new GameObject("Needle clusters");
                bough.transform.SetParent(g,false);
                bough.transform.localScale=new Vector3(1,1+.18f*Mathf.Sin(pos.x),1)*scale;
                bough.transform.localRotation=Quaternion.Euler(0,pos.z*17,0);
                bough.AddComponent<MeshFilter>().sharedMesh=PineCrown();
                bough.AddComponent<MeshRenderer>().sharedMaterial=leafMaterial;
                return;
            }
            float phase=pos.x+pos.z*2;
            Sphere(g,"Branch canopy",new Vector3(Mathf.Cos(phase)*1.08f,3.76f,Mathf.Sin(phase)*1.08f)*scale,new Vector3(1.86f,1.83f,1.89f)*scale,leafMaterial);
            Sphere(g, "LeavesLow", new Vector3(0f, trunkHeight + 0.85f * scale, 0f), new Vector3(3.1f, 2.6f, 3.1f) * scale, leafMaterial);
            Sphere(g, "LeavesHigh", new Vector3(0.5f * scale, trunkHeight + 1.85f * scale, 0.1f * scale), new Vector3(2.2f, 1.9f, 2.2f) * scale, leafMaterial);
        }

        private static void AddBoundary(string name, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }
    }
}


