using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JunkyardGarage
{
    /// <summary>Builds the town block from primitives. Layout matches the positions in GameBalance and JobCatalog.</summary>
    public static partial class WorldBuilder
    {
        private enum Face
        {
            South,
            West,
            East
        }

        private static Transform root;
        private static Material windowMat;
        private static Material lampMat;

        public static void Build(Transform townRoot, Material windows, Material lamps, out List<Light> streetLights)
        {
            root = townRoot;
            windowMat = windows;
            lampMat = lamps;
            streetLights = new List<Light>();

            Valley();
            BuildRoads();
            BuildYard();
            BuildPark();
            // GameManager creates the drive-through workshop and its lift.
            BuildJobBoard();
            BuildOuterBuildings();
            BuildStreetLights(streetLights);
            BuildTrees();

        }

        private static void BuildRoads()
        {
            Material asphalt = Lit("#353940", 0.12f);asphalt.SetFloat("_Surface",2);
            Material concrete = Lit("#98958d", 0.10f);concrete.SetFloat("_Surface",3);
            Material line = Lit("#d8b24a", 0.05f);

            // Ring road. The surface sits 2 cm above the physics ground.
            Box(root, "Road_South", new Vector3(0f, 0.009f, -28f), new Vector3(68f, 0.018f, 12f), asphalt, false, false);
            Box(root, "Road_North", new Vector3(0f, 0.009f, 28f), new Vector3(68f, 0.018f, 12f), asphalt, false, false);
            Box(root, "Road_West", new Vector3(-28f, 0.009f, 0f), new Vector3(12f, 0.018f, 44f), asphalt, false, false);
            Box(root, "Road_East", new Vector3(28f, 0.009f, 0f), new Vector3(12f, 0.018f, 44f), asphalt, false, false);

            // Dashed center lines.
            for (float x = -30f; x <= 30.01f; x += 5f)
            {
                Box(root, "Dash", new Vector3(x, 0.021f, -28f), new Vector3(2.6f, 0.006f, 0.18f), line, false, false);
                Box(root, "Dash", new Vector3(x, 0.021f, 28f), new Vector3(2.6f, 0.006f, 0.18f), line, false, false);
            }
            for (float z = -18f; z <= 18.01f; z += 5f)
            {
                Box(root, "Dash", new Vector3(-28f, 0.021f, z), new Vector3(0.18f, 0.006f, 2.6f), line, false, false);
                Box(root, "Dash", new Vector3(28f, 0.021f, z), new Vector3(0.18f, 0.006f, 2.6f), line, false, false);
            }

            // Outer sidewalks: a thin frame around the outside of the loop.
            Box(root, "Sidewalk_North", new Vector3(0f, 0.017f, 35.5f), new Vector3(116f, 0.036f, 2.6f), concrete, false, false);
            Box(root, "Sidewalk_South", new Vector3(0f, 0.017f, -35.5f), new Vector3(116f, 0.036f, 2.6f), concrete, false, false);
            Box(root, "Sidewalk_East", new Vector3(35.5f, 0.017f, 0f), new Vector3(2.6f, 0.036f, 68.4f), concrete, false, false);
            Box(root, "Sidewalk_West", new Vector3(-35.5f, 0.017f, 0f), new Vector3(2.6f, 0.036f, 68.4f), concrete, false, false);

            // Inner block edge strips, with a gap for the garage driveway.
            Material border = Lit("#7f7c75", 0.10f);
            Box(root, "InnerEdge_SouthA", new Vector3(-17.75f, 0.006f, -21.75f), new Vector3(8.5f, 0.024f, 0.5f), border, false, false);
            Box(root, "InnerEdge_SouthB", new Vector3(8.75f, 0.006f, -21.75f), new Vector3(26.5f, 0.024f, 0.5f), border, false, false);
            Box(root, "InnerEdge_North", new Vector3(0f, 0.006f, 21.75f), new Vector3(44f, 0.024f, 0.5f), border, false, false);
            Box(root, "InnerEdge_West", new Vector3(-21.75f, 0.006f, 0f), new Vector3(0.5f, 0.024f, 43.5f), border, false, false);
            Box(root, "InnerEdge_East", new Vector3(21.75f, 0.006f, 0f), new Vector3(0.5f, 0.024f, 43.5f), border, false, false);
        }

        static Transform YardProp(int id,Vector3 ground,float yaw=0,bool solid=false)
        {
            var item=GameManager.Fixture(root,"ScoutProp"+id,ground,yaw);
            if(item && solid){
                var bounds=item.GetComponent<MeshFilter>().sharedMesh.bounds;
                var hit=item.gameObject.AddComponent<BoxCollider>();
                hit.center=bounds.center;hit.size=bounds.size;
            }
            return item;
        }

        private static void BuildYard()
        {
            Material yard = Lit("#85827b", 0.08f);
            Material pad = Lit("#63625f", 0.10f);
            Material yellow = Lit("#e2b33c", 0.08f);
            Material wood = Lit("#6b4a2f", 0.12f);

            // Concrete yard from the garage to the south road.
            Box(root, "YardSlab", new Vector3(-11f, 0.008f, -5.75f), new Vector3(22f, 0.028f, 32.5f), yard, false, false);

            // Bay 01 pad and yellow outline.
            Vector3 bay = GameBalance.BayPosition;
            Box(root, "BayPad", new Vector3(bay.x, 0.020f, bay.z), new Vector3(8.2f, 0.012f, 8.8f), pad, false, false);
            Box(root, "BayLineLeft", new Vector3(bay.x - 3.95f, 0.031f, bay.z), new Vector3(0.12f, 0.008f, 8.7f), yellow, false, false);
            Box(root, "BayLineRight", new Vector3(bay.x + 3.95f, 0.031f, bay.z), new Vector3(0.12f, 0.008f, 8.7f), yellow, false, false);
            Box(root, "BayLineFront", new Vector3(bay.x, 0.031f, bay.z - 4.32f), new Vector3(7.7f, 0.008f, 0.12f), yellow, false, false);

            YardProp(126,new Vector3(-19.1f,.025f,-7.2f),8,true);
            YardProp(133,new Vector3(-20.72f,.025f,-17.35f),90,true);
            YardProp(145,new Vector3(-20.42f,.025f,-20.18f),170,true);
            // Scrap piles on the west side of the yard.
            ScrapPile("ScrapPile_A", new Vector3(-18.6f, 0f, -11.5f));
            ScrapPile("ScrapPile_B", new Vector3(-18.8f, 0f, -1.5f));

            TireStack("TireStack_A", new Vector3(-16.4f, 0f, -7.4f), 4);
            TireStack("TireStack_B", new Vector3(-17.9f, 0f, -7.8f), 3);

            // Crates beside the job board, clear of the pad.
            Material crate = Lit("#8a6a43", 0.10f);
            Material crateDark = Lit("#5f4a31", 0.10f);
            Box(root, "Crate_A", new Vector3(-2.4f, 0.45f, 8.7f), new Vector3(0.9f, 0.9f, 0.9f), crate, true);
            Box(root, "Crate_B", new Vector3(-1.45f, 0.35f, 8.85f), new Vector3(0.7f, 0.7f, 0.7f), crateDark, true);
            Box(root, "Crate_C", new Vector3(-2.45f, 1.15f, 8.72f), new Vector3(0.72f, 0.5f, 0.72f), crateDark, true);

            // Fence around the west and back of the yard.
            Fence(new Vector3(-21.8f, 0f, -21.5f), new Vector3(-21.8f, 0f, 24f), wood);
            Fence(new Vector3(-21.8f, 0f, 24f), new Vector3(-0.8f, 0f, 24f), wood);
        }

        private static void BuildPark()
        {
            Material path = Lit("#b4ad9f", 0.08f);
            Box(root, "ParkPath_EastWest", new Vector3(10.8f, 0.011f, 3.2f), new Vector3(21.6f, 0.022f, 2.2f), path, false, false);
            Box(root, "ParkPath_NorthSouth", new Vector3(10.4f, 0.016f, 0f), new Vector3(2.2f, 0.020f, 41f), path, false, false);

            Bench(new Vector3(13.6f, 0f, 1.15f), 0f);
            Bench(new Vector3(8.3f, 0f, -6.4f), 180f);
            Bench(new Vector3(12.5f, 0f, 15.5f), 0f);
        }

        private static void BuildJobBoard()
        {
            Transform g = new GameObject("JobBoard").transform;
            g.SetParent(root, false);
            g.localPosition = GameBalance.BoardPosition;

            Material wood = Lit("#6b4a2f", 0.12f);
            Material dark = Lit("#2b3036", 0.15f);
            Material paperA = Lit("#efe5cc", 0.05f);
            Material paperB = Lit("#e6cf8d", 0.05f);
            Material paperC = Lit("#b7c9d6", 0.05f);

            Box(g, "PostL", new Vector3(-1.3f, 1.4f, 0.10f), new Vector3(0.16f, 2.8f, 0.16f), wood, true);
            Box(g, "PostR", new Vector3(1.3f, 1.4f, 0.10f), new Vector3(0.16f, 2.8f, 0.16f), wood, true);
            Box(g, "Board", new Vector3(0f, 2.0f, 0f), new Vector3(2.9f, 1.7f, 0.14f), wood, true);
            Box(g, "BoardLip", new Vector3(0f, 2.74f, 0f), new Vector3(3.25f, 0.12f, 0.5f), dark, false);
            Box(g, "PaperA", new Vector3(-0.95f, 2.24f, -0.085f), new Vector3(0.55f, 0.62f, 0.02f), paperA, false, false);
            Box(g, "PaperB", new Vector3(-0.20f, 2.06f, -0.085f), new Vector3(0.60f, 0.74f, 0.02f), paperB, false, false);
            Box(g, "PaperC", new Vector3(0.55f, 2.20f, -0.085f), new Vector3(0.55f, 0.52f, 0.02f), paperC, false, false);

            Vector3 signCenter = g.TransformPoint(new Vector3(0f, 3.06f, -0.02f));
            Sign(root, "JobBoardSign", "JOB BOARD", signCenter, Quaternion.identity, 2.6f, 0.46f, 0.07f, Mat.Hex("#f3ead8"), dark);
        }

        // ---------- Shared helpers ----------

        private static Material Lit(string hex, float smoothness = 0.15f, float metallic = 0f)
        {
            return Mat.Lit(Mat.Hex(hex), smoothness, metallic);
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material material, bool collider = false, bool shadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            FinishPrimitive(go, material, collider, shadows);
            if(parent==root&&!collider&&size.y<.12f&&Mathf.Abs(pos.y)<.08f){
                var surface=new MaterialPropertyBlock();
                surface.SetFloat("_GroundOverlay",1);
                go.GetComponent<Renderer>().SetPropertyBlock(surface);
            }
            return go;
        }

        private static GameObject BoxRot(Transform parent, string name, Vector3 pos, Vector3 size, Vector3 euler, Material material, bool collider = false, bool shadows = true)
        {
            GameObject go = Box(parent, name, pos, size, material, collider, shadows);
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material material, bool collider = false, bool shadows = true)
        {
            return CylRot(parent, name, pos, radius, height, Vector3.zero, material, collider, shadows);
        }

        private static GameObject CylRot(Transform parent, string name, Vector3 pos, float radius, float height, Vector3 euler, Material material, bool collider = false, bool shadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            FinishPrimitive(go, material, collider, shadows);
            return go;
        }

        private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material material, bool shadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            FinishPrimitive(go, material, false, shadows);
            return go;
        }

        private static void FinishPrimitive(GameObject go, Material material, bool keepCollider, bool shadows)
        {
            if (!keepCollider)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.Destroy(collider);
                }
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                // Flat surfaces skip shadow casting but still receive the sun's shadows.
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
        }

        private static void Text3D(Transform parent, string name, string text, Vector3 pos, Quaternion rotation, float charSize, Color color, float width, float height)
        {
            if (UIFactory.Font == null)
            {
                return;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rotation;

            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.font = UIFactory.Font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = charSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.lineSpacing = 1f;
            mesh.color = color;

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                WallText.Fit(mesh,width*.9f,height*.75f);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static void Sign(Transform parent, string name, string text, Vector3 boardCenter, Quaternion rotation, float boardWidth, float boardHeight, float charSize, Color textColor, Material boardMaterial)
        {
            BoxRot(parent, name + "_Board", boardCenter, new Vector3(boardWidth, boardHeight, 0.12f), rotation.eulerAngles, boardMaterial, false, false);
            Vector3 textPos = boardCenter + rotation * new Vector3(0f, 0f, -0.085f);
            Text3D(parent, name + "_Text", text, textPos, rotation, charSize, textColor, boardWidth, boardHeight);
        }

        private static void TireStack(string name, Vector3 pos, int count)
        {
            Transform g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.localPosition = pos;
            Material tire = Lit("#1b1c1e", 0.08f);
            for (int i = 0; i < count; i++)
            {
                Cyl(g, "Tire", new Vector3((i % 2) * 0.04f, 0.11f + i * 0.22f, 0f), 0.38f, 0.22f, tire, true);
            }
        }

        private static void ScrapPile(string name, Vector3 pos)
        {
            Transform g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.localPosition = pos;
            Material rustA = Lit("#6f3b24", 0.10f);
            Material rustB = Lit("#8a4b2b", 0.10f);
            Material blue = Lit("#3e5c70", 0.12f);
            Material tire = Lit("#1b1c1e", 0.08f);

            Box(g, "PileBase", new Vector3(0f, 0.36f, 0f), new Vector3(2.8f, 0.9f, 2.2f), rustA, true);
            BoxRot(g, "PileTop", new Vector3(0.2f, 0.95f, 0.1f), new Vector3(1.9f, 0.8f, 1.5f), new Vector3(7f, 22f, 5f), rustB, true);
            BoxRot(g, "PilePanel", new Vector3(-0.4f, 1.42f, -0.1f), new Vector3(1.5f, 0.12f, 1.0f), new Vector3(10f, -18f, 16f), blue);
            Cyl(g, "PileTireA", new Vector3(1.45f, 0.35f, -0.7f), 0.38f, 0.22f, tire);
            Cyl(g, "PileTireB", new Vector3(1.45f, 0.56f, -0.7f), 0.38f, 0.22f, tire);
        }

        private static GameObject NatureModel(string id)
        {
            return Resources.Load<GameObject>("LocalFleet/BrokenVector/FreeLowPolyPack/Prefabs/" + id);
        }

        private static void Fence(Vector3 from, Vector3 to, Material wood)
        {
            Vector3 flat = to - from;
            flat.y = 0f;
            float length = flat.magnitude;
            if (length < 0.1f)
            {
                return;
            }
            Vector3 dir = flat / length;
            int posts = Mathf.Max(2, Mathf.CeilToInt(length / 2.8f) + 1);
            var panel=NatureModel("Fence Type2 03");
            bool chain=Resources.Load<TextAsset>("ScoutProp124")!=null;
            if(panel||chain){
                var angle=Quaternion.FromToRotation(Vector3.right,dir);
                float span=length/(posts-1);
                for(int i=0;i<posts-1;i++){
                    if(chain){
                        var link=YardProp(124,from+dir*((i+.5f)*span));
                        link.localRotation=angle;
                        link.localScale=new Vector3(span/2.08f,1,1);
                        continue;
                    }
                    var piece=UnityEngine.Object.Instantiate(panel,root,false);
                    piece.transform.localRotation=angle*piece.transform.localRotation;
                    piece.transform.localScale*=span/2.66f;
                    var bounds=piece.GetComponent<Renderer>().bounds;
                    piece.transform.position+=root.TransformPoint(from+dir*((i+.5f)*span))-bounds.center+Vector3.up*bounds.extents.y;
                }
                var rail=new GameObject("Yard fence collision");
                rail.transform.SetParent(root,false);
                rail.transform.localRotation=angle;
                rail.transform.localPosition=(from+to)*.5f+Vector3.up*.75f;
                rail.AddComponent<BoxCollider>().size=new Vector3(length,1.5f,.16f);
                return;
            }
            for (int i = 0; i < posts; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)(posts - 1));
                Box(root, "FencePost", new Vector3(p.x, 0.9f, p.z), new Vector3(0.16f, 1.8f, 0.16f), wood, true);
            }
            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 mid = (from + to) * 0.5f;
            BoxRot(root, "FenceRailLow", new Vector3(mid.x, 0.62f, mid.z), new Vector3(0.09f, 0.18f, length), rotation.eulerAngles, wood, true);
            BoxRot(root, "FenceRailHigh", new Vector3(mid.x, 1.36f, mid.z), new Vector3(0.09f, 0.18f, length), rotation.eulerAngles, wood, true);
        }

        private static void Bench(Vector3 pos, float yaw)
        {
            Transform g = new GameObject("Bench").transform;
            g.SetParent(root, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material wood = Lit("#7a5636", 0.12f);
            Material dark = Lit("#2b2d30", 0.20f, 0.2f);
            Box(g, "Seat", new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 0.12f, 0.55f), wood, true);
            Box(g, "Back", new Vector3(0f, 0.93f, 0.25f), new Vector3(1.8f, 0.55f, 0.12f), wood, true);
            Box(g, "LegL", new Vector3(-0.72f, 0.26f, 0f), new Vector3(0.10f, 0.52f, 0.50f), dark);
            Box(g, "LegR", new Vector3(0.72f, 0.26f, 0f), new Vector3(0.10f, 0.52f, 0.50f), dark);
        }
    }
}


