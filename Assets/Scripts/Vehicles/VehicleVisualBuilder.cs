using System.Collections.Generic;
using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>Handles to the parts of a code-built vehicle that change with repairs and upgrades.</summary>
    public sealed class CarVisual
    {
        public Transform Root;
        public Transform BodyGroup;
        public Material BodyMaterial;
        public readonly List<GameObject> RustPatches = new List<GameObject>();
        public readonly List<GameObject> CabinParts = new List<GameObject>();
        public readonly List<Transform> WheelRoots = new List<Transform>();
        public GameObject EngineScoop;
        public GameObject Wing;
    }

    /// <summary>Builds a low-poly vehicle from cubes and cylinders. No imported models are used.</summary>
    public static class VehicleVisualBuilder
    {
        private sealed class Palette
        {
            public readonly Material Body;
            public readonly Material Dark;
            public readonly Material Trim;
            public readonly Material Glass;
            public readonly Material Rust;
            public readonly Material Head;
            public readonly Material Tail;
            public readonly Material Plate;
            public readonly Material Tire;
            public readonly Material Amber;

            public Palette(VehicleSpec spec)
            {
                Body = Mat.Instance(Mat.Lit(spec.paints[0], 0.34f, 0.22f));
                Dark = Mat.Lit(Mat.Hex("#23262a"), 0.22f, 0.15f);
                Trim = Mat.Lit(Mat.Hex("#aab0b5"), 0.55f, 0.65f);
                Glass = Mat.Lit(Mat.Hex("#172633"), 0.88f, 0.35f);
                Rust = Mat.Lit(Mat.Hex("#7b3e22"), 0.08f, 0f);
                Head = Mat.Unlit(Mat.Hex("#ffe9b5"));
                Tail = Mat.Unlit(Mat.Hex("#ff3b2e"));
                Plate = Mat.Lit(Mat.Hex("#ddd3b8"), 0.2f, 0f);
                Tire = Mat.Lit(Mat.Hex("#1a1b1d"), 0.10f, 0f);
                Amber = Mat.Unlit(Mat.Hex("#ffb020"));
            }
        }

        public static CarVisual Build(Transform carRoot, VehicleSpec spec)
        {
            CarVisual result = new CarVisual();

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(carRoot, false);
            result.Root = visual;

            Transform body = new GameObject("Body").transform;
            body.SetParent(visual, false);
            result.BodyGroup = body;

            Palette m = new Palette(spec);
            result.BodyMaterial = m.Body;

            if (spec.id == "bruno")
            {
                BuildTowTruck(result, body, spec, m);
            }
            else if (spec.id == "wasp")
            {
                BuildMotorcycle(result, body, spec, m);
            }
            else
            {
                BuildHatchback(result, body, spec, m);
            }

            BuildWheels(result, visual, spec, m);
            return result;
        }

        // ---------- Daisy: compact hatchback ----------

        private static void BuildHatchback(CarVisual result, Transform body, VehicleSpec spec, Palette m)
        {
            float w = spec.width;
            float l = spec.length;
            Material bodyMaterial = m.Body;

            // Main body.
            Part(body, PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.60f, 0f), new Vector3(w * 0.96f, 0.42f, l * 0.92f), m.Dark);
            Part(body, PrimitiveType.Cube, "BodyLower", new Vector3(0f, 0.80f, 0f), new Vector3(w, 0.36f, l), bodyMaterial);
            Part(body, PrimitiveType.Cube, "Hood", new Vector3(0f, 0.995f, l * 0.31f), new Vector3(w * 0.92f, 0.11f, l * 0.27f), bodyMaterial, new Vector3(5f, 0f, 0f));
            Part(body, PrimitiveType.Cube, "Trunk", new Vector3(0f, 1.005f, -l * 0.40f), new Vector3(w * 0.90f, 0.10f, l * 0.18f), bodyMaterial);

            // Side sill strips and door handles.
            Part(body, PrimitiveType.Cube, "SillL", new Vector3(-w * 0.5f - 0.01f, 0.63f, 0f), new Vector3(0.03f, 0.10f, l * 0.62f), m.Dark);
            Part(body, PrimitiveType.Cube, "SillR", new Vector3(w * 0.5f + 0.01f, 0.63f, 0f), new Vector3(0.03f, 0.10f, l * 0.62f), m.Dark);
            Part(body, PrimitiveType.Cube, "HandleL", new Vector3(-w * 0.5f - 0.025f, 0.91f, -0.10f), new Vector3(0.035f, 0.04f, 0.16f), m.Trim);
            Part(body, PrimitiveType.Cube, "HandleR", new Vector3(w * 0.5f + 0.025f, 0.91f, -0.10f), new Vector3(0.035f, 0.04f, 0.16f), m.Trim);

            // Cabin and glass. These parts are hidden in first-person view.
            GameObject cabin = Part(body, PrimitiveType.Cube, "Cabin", new Vector3(0f, 1.29f, -l * 0.08f), new Vector3(w * 0.82f, 0.58f, l * 0.40f), bodyMaterial);
            GameObject roof = Part(body, PrimitiveType.Cube, "Roof", new Vector3(0f, 1.60f, -l * 0.09f), new Vector3(w * 0.78f, 0.08f, l * 0.36f), bodyMaterial);
            GameObject windshield = Part(body, PrimitiveType.Cube, "Windshield", new Vector3(0f, 1.31f, l * 0.12f), new Vector3(w * 0.76f, 0.50f, 0.05f), m.Glass, new Vector3(-30f, 0f, 0f));
            GameObject rearGlass = Part(body, PrimitiveType.Cube, "RearGlass", new Vector3(0f, 1.31f, -l * 0.29f), new Vector3(w * 0.74f, 0.46f, 0.05f), m.Glass, new Vector3(12f, 0f, 0f));
            GameObject sideGlassL = Part(body, PrimitiveType.Cube, "SideGlassL", new Vector3(-w * 0.41f - 0.015f, 1.34f, -l * 0.09f), new Vector3(0.035f, 0.38f, l * 0.30f), m.Glass);
            GameObject sideGlassR = Part(body, PrimitiveType.Cube, "SideGlassR", new Vector3(w * 0.41f + 0.015f, 1.34f, -l * 0.09f), new Vector3(0.035f, 0.38f, l * 0.30f), m.Glass);
            GameObject mirrorL = Part(body, PrimitiveType.Cube, "MirrorL", new Vector3(-w * 0.5f - 0.06f, 1.13f, l * 0.12f), new Vector3(0.15f, 0.09f, 0.10f), m.Dark);
            GameObject mirrorR = Part(body, PrimitiveType.Cube, "MirrorR", new Vector3(w * 0.5f + 0.06f, 1.13f, l * 0.12f), new Vector3(0.15f, 0.09f, 0.10f), m.Dark);
            result.CabinParts.Add(cabin);
            result.CabinParts.Add(roof);
            result.CabinParts.Add(windshield);
            result.CabinParts.Add(rearGlass);
            result.CabinParts.Add(sideGlassL);
            result.CabinParts.Add(sideGlassR);
            result.CabinParts.Add(mirrorL);
            result.CabinParts.Add(mirrorR);

            // Bumpers, grille, lights, plate, exhaust.
            Part(body, PrimitiveType.Cube, "BumperFront", new Vector3(0f, 0.56f, l * 0.5f + 0.04f), new Vector3(w * 1.02f, 0.16f, 0.16f), m.Trim);
            Part(body, PrimitiveType.Cube, "BumperRear", new Vector3(0f, 0.56f, -l * 0.5f - 0.04f), new Vector3(w * 1.02f, 0.16f, 0.16f), m.Trim);
            Part(body, PrimitiveType.Cube, "Grille", new Vector3(0f, 0.82f, l * 0.5f + 0.015f), new Vector3(0.62f, 0.14f, 0.05f), m.Dark);
            Part(body, PrimitiveType.Cube, "HeadlightL", new Vector3(-w * 0.34f, 0.83f, l * 0.5f + 0.025f), new Vector3(0.26f, 0.15f, 0.05f), m.Head);
            Part(body, PrimitiveType.Cube, "HeadlightR", new Vector3(w * 0.34f, 0.83f, l * 0.5f + 0.025f), new Vector3(0.26f, 0.15f, 0.05f), m.Head);
            Part(body, PrimitiveType.Cube, "TaillightL", new Vector3(-w * 0.34f, 0.84f, -l * 0.5f - 0.025f), new Vector3(0.24f, 0.14f, 0.05f), m.Tail);
            Part(body, PrimitiveType.Cube, "TaillightR", new Vector3(w * 0.34f, 0.84f, -l * 0.5f - 0.025f), new Vector3(0.24f, 0.14f, 0.05f), m.Tail);
            Part(body, PrimitiveType.Cube, "PlateRear", new Vector3(0f, 0.69f, -l * 0.5f - 0.126f), new Vector3(0.42f, 0.14f, 0.03f), m.Plate);
            Part(body, PrimitiveType.Cylinder, "Exhaust", new Vector3(-w * 0.28f, 0.42f, -l * 0.5f - 0.05f), new Vector3(0.09f, 0.15f, 0.09f), m.Trim, new Vector3(90f, 0f, 0f));

            // Rust patches. Repairing the body hides them.
            AddRust(result, body, new Vector3(-w * 0.5f - 0.012f, 0.75f, -l * 0.27f), new Vector3(0.02f, 0.18f, 0.52f), m.Rust);
            AddRust(result, body, new Vector3(w * 0.5f + 0.012f, 0.74f, l * 0.30f), new Vector3(0.02f, 0.16f, 0.46f), m.Rust);
            AddRust(result, body, new Vector3(0.22f, 1.062f, l * 0.30f), new Vector3(0.55f, 0.018f, 0.34f), m.Rust, new Vector3(5f, 0f, 0f));
            AddRust(result, body, new Vector3(-w * 0.5f - 0.012f, 0.74f, l * 0.26f), new Vector3(0.02f, 0.15f, 0.42f), m.Rust);
            AddRust(result, body, new Vector3(w * 0.5f + 0.012f, 0.76f, -l * 0.30f), new Vector3(0.02f, 0.16f, 0.44f), m.Rust);
            AddRust(result, body, new Vector3(-0.28f, 1.062f, -l * 0.40f), new Vector3(0.48f, 0.018f, 0.28f), m.Rust);

            // Engine upgrade visual: hood scoop.
            GameObject scoop = Part(body, PrimitiveType.Cube, "EngineScoop", new Vector3(0f, 1.09f, l * 0.31f), new Vector3(0.52f, 0.15f, 0.62f), m.Dark, new Vector3(5f, 0f, 0f));
            Part(scoop.transform, PrimitiveType.Cube, "ScoopLip", new Vector3(0f, 0.20f, 0.32f), new Vector3(0.69f, 0.30f, 0.16f), m.Trim);
            scoop.SetActive(false);
            result.EngineScoop = scoop;

            // Suspension upgrade visual: small rear wing.
            GameObject wing = new GameObject("Wing");
            wing.transform.SetParent(body, false);
            Part(wing.transform, PrimitiveType.Cube, "WingBar", new Vector3(0f, 1.16f, -l * 0.44f), new Vector3(w * 0.84f, 0.06f, 0.28f), m.Dark);
            Part(wing.transform, PrimitiveType.Cube, "WingPostL", new Vector3(-w * 0.32f, 1.05f, -l * 0.44f), new Vector3(0.07f, 0.17f, 0.14f), m.Dark);
            Part(wing.transform, PrimitiveType.Cube, "WingPostR", new Vector3(w * 0.32f, 1.05f, -l * 0.44f), new Vector3(0.07f, 0.17f, 0.14f), m.Dark);
            wing.SetActive(false);
            result.Wing = wing;
        }

        // ---------- Bruno: tow truck ----------

        private static void BuildTowTruck(CarVisual result, Transform body, VehicleSpec spec, Palette m)
        {
            float w = spec.width;
            float l = spec.length;
            float halfL = l * 0.5f;

            // Frame.
            Part(body, PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.78f, 0f), new Vector3(w * 0.86f, 0.28f, l * 0.94f), m.Dark);

            // Cab. The upper cab, glass, and mirrors hide in first-person view.
            Part(body, PrimitiveType.Cube, "CabLower", new Vector3(0f, 1.28f, halfL - 1.12f), new Vector3(w * 0.96f, 1.0f, 2.16f), m.Body);
            GameObject cabUpper = Part(body, PrimitiveType.Cube, "CabUpper", new Vector3(0f, 2.05f, halfL - 1.25f), new Vector3(w * 0.90f, 0.62f, 1.86f), m.Body);
            GameObject roof = Part(body, PrimitiveType.Cube, "Roof", new Vector3(0f, 2.39f, halfL - 1.25f), new Vector3(w * 0.94f, 0.08f, 1.96f), m.Body);
            GameObject windshield = Part(body, PrimitiveType.Cube, "Windshield", new Vector3(0f, 2.06f, halfL - 0.28f), new Vector3(w * 0.80f, 0.52f, 0.06f), m.Glass, new Vector3(-8f, 0f, 0f));
            GameObject sideGlassL = Part(body, PrimitiveType.Cube, "SideGlassL", new Vector3(-w * 0.45f - 0.015f, 2.05f, halfL - 1.25f), new Vector3(0.04f, 0.44f, 1.05f), m.Glass);
            GameObject sideGlassR = Part(body, PrimitiveType.Cube, "SideGlassR", new Vector3(w * 0.45f + 0.015f, 2.05f, halfL - 1.25f), new Vector3(0.04f, 0.44f, 1.05f), m.Glass);
            GameObject mirrorL = Part(body, PrimitiveType.Cube, "MirrorL", new Vector3(-w * 0.5f - 0.14f, 2.0f, halfL - 0.42f), new Vector3(0.14f, 0.42f, 0.08f), m.Dark);
            GameObject mirrorR = Part(body, PrimitiveType.Cube, "MirrorR", new Vector3(w * 0.5f + 0.14f, 2.0f, halfL - 0.42f), new Vector3(0.14f, 0.42f, 0.08f), m.Dark);
            result.CabinParts.Add(cabUpper);
            result.CabinParts.Add(roof);
            result.CabinParts.Add(windshield);
            result.CabinParts.Add(sideGlassL);
            result.CabinParts.Add(sideGlassR);
            result.CabinParts.Add(mirrorL);
            result.CabinParts.Add(mirrorR);

            // Nose: grille, headlights, bumper, plate.
            Part(body, PrimitiveType.Cube, "Grille", new Vector3(0f, 1.35f, halfL - 0.03f), new Vector3(w * 0.5f, 0.28f, 0.06f), m.Dark);
            Part(body, PrimitiveType.Cube, "HeadlightL", new Vector3(-w * 0.34f, 1.32f, halfL - 0.02f), new Vector3(0.32f, 0.18f, 0.05f), m.Head);
            Part(body, PrimitiveType.Cube, "HeadlightR", new Vector3(w * 0.34f, 1.32f, halfL - 0.02f), new Vector3(0.32f, 0.18f, 0.05f), m.Head);
            Part(body, PrimitiveType.Cube, "BumperFront", new Vector3(0f, 0.92f, halfL + 0.02f), new Vector3(w * 1.02f, 0.24f, 0.18f), m.Trim);
            Part(body, PrimitiveType.Cube, "PlateFront", new Vector3(0f, 0.92f, halfL + 0.115f), new Vector3(0.44f, 0.16f, 0.03f), m.Plate);

            // Roof beacon bar.
            Part(body, PrimitiveType.Cube, "BeaconBase", new Vector3(0f, 2.455f, halfL - 0.72f), new Vector3(1.3f, 0.05f, 0.22f), m.Dark);
            for (int i = 0; i < 4; i++)
            {
                Part(body, PrimitiveType.Cube, "Beacon" + i, new Vector3(-0.45f + i * 0.3f, 2.51f, halfL - 0.72f), new Vector3(0.2f, 0.09f, 0.16f), m.Amber);
            }

            // Flatbed deck and side rails.
            Part(body, PrimitiveType.Cube, "Deck", new Vector3(0f, 0.98f, -1.25f), new Vector3(w * 0.96f, 0.18f, 3.8f), m.Dark);
            Part(body, PrimitiveType.Cube, "RailL", new Vector3(-w * 0.46f, 1.12f, -1.25f), new Vector3(0.07f, 0.14f, 3.8f), m.Body);
            Part(body, PrimitiveType.Cube, "RailR", new Vector3(w * 0.46f, 1.12f, -1.25f), new Vector3(0.07f, 0.14f, 3.8f), m.Body);

            // Headache rack behind the cab.
            Part(body, PrimitiveType.Cube, "RackPostL", new Vector3(-w * 0.42f, 1.75f, 0.72f), new Vector3(0.10f, 1.30f, 0.10f), m.Dark);
            Part(body, PrimitiveType.Cube, "RackPostR", new Vector3(w * 0.42f, 1.75f, 0.72f), new Vector3(0.10f, 1.30f, 0.10f), m.Dark);
            Part(body, PrimitiveType.Cube, "RackTop", new Vector3(0f, 2.42f, 0.72f), new Vector3(w * 0.9f, 0.10f, 0.10f), m.Dark);
            Part(body, PrimitiveType.Cube, "RackMid", new Vector3(0f, 2.0f, 0.72f), new Vector3(w * 0.86f, 0.06f, 0.06f), m.Dark);

            // Boom, winch, cable, hook.
            Part(body, PrimitiveType.Cube, "Boom", new Vector3(0f, 1.72f, -1.45f), new Vector3(0.20f, 0.20f, 3.4f), m.Dark, new Vector3(13f, 0f, 0f));
            Part(body, PrimitiveType.Cube, "BoomTip", new Vector3(0f, 2.12f, -3.08f), new Vector3(0.28f, 0.30f, 0.16f), m.Dark);
            Part(body, PrimitiveType.Cylinder, "Winch", new Vector3(0f, 1.34f, 0.25f), new Vector3(0.42f, 0.35f, 0.42f), m.Trim, new Vector3(0f, 0f, 90f));
            Part(body, PrimitiveType.Cube, "Cable", new Vector3(0f, 1.5f, -3.2f), new Vector3(0.04f, 1.25f, 0.04f), m.Dark);
            Part(body, PrimitiveType.Cube, "Hook", new Vector3(0f, 0.82f, -3.2f), new Vector3(0.20f, 0.26f, 0.10f), m.Trim);
            Part(body, PrimitiveType.Cube, "HookTip", new Vector3(0.09f, 0.72f, -3.2f), new Vector3(0.08f, 0.14f, 0.10f), m.Trim);

            // Rear lights, bumper, plate.
            Part(body, PrimitiveType.Cube, "BumperRear", new Vector3(0f, 0.70f, -3.28f), new Vector3(w * 0.96f, 0.14f, 0.12f), m.Trim);
            Part(body, PrimitiveType.Cube, "TaillightL", new Vector3(-w * 0.4f, 0.86f, -3.3f), new Vector3(0.26f, 0.14f, 0.05f), m.Tail);
            Part(body, PrimitiveType.Cube, "TaillightR", new Vector3(w * 0.4f, 0.86f, -3.3f), new Vector3(0.26f, 0.14f, 0.05f), m.Tail);
            Part(body, PrimitiveType.Cube, "PlateRear", new Vector3(0f, 0.86f, -3.36f), new Vector3(0.44f, 0.16f, 0.03f), m.Plate);

            // Exhaust stacks and fuel tanks.
            Part(body, PrimitiveType.Cylinder, "StackL", new Vector3(-w * 0.48f, 2.0f, 1.02f), new Vector3(0.13f, 0.75f, 0.13f), m.Trim);
            Part(body, PrimitiveType.Cylinder, "StackR", new Vector3(w * 0.48f, 2.0f, 1.02f), new Vector3(0.13f, 0.75f, 0.13f), m.Trim);
            Part(body, PrimitiveType.Cylinder, "FuelTankL", new Vector3(-(w * 0.5f + 0.02f), 0.62f, 0.35f), new Vector3(0.44f, 0.55f, 0.44f), m.Trim, new Vector3(90f, 0f, 0f));
            Part(body, PrimitiveType.Cylinder, "FuelTankR", new Vector3(w * 0.5f + 0.02f, 0.62f, 0.35f), new Vector3(0.44f, 0.55f, 0.44f), m.Trim, new Vector3(90f, 0f, 0f));

            // Rust patches.
            AddRust(result, body, new Vector3(-(w * 0.48f + 0.012f), 1.18f, 1.7f), new Vector3(0.02f, 0.32f, 0.7f), m.Rust);
            AddRust(result, body, new Vector3(w * 0.48f + 0.012f, 1.3f, 2.2f), new Vector3(0.02f, 0.3f, 0.6f), m.Rust);
            AddRust(result, body, new Vector3(-0.38f, 1.787f, 2.85f), new Vector3(0.62f, 0.018f, 0.34f), m.Rust);
            AddRust(result, body, new Vector3(-(w * 0.46f + 0.045f), 1.12f, -2.1f), new Vector3(0.02f, 0.14f, 0.9f), m.Rust);
            AddRust(result, body, new Vector3(w * 0.46f + 0.045f, 1.12f, -0.6f), new Vector3(0.02f, 0.14f, 0.8f), m.Rust);
            AddRust(result, body, new Vector3(0.3f, 1.075f, -2.9f), new Vector3(0.7f, 0.018f, 0.4f), m.Rust);

            // Engine upgrade visual: hood intake.
            GameObject scoop = Part(body, PrimitiveType.Cube, "EngineScoop", new Vector3(0f, 1.88f, 2.82f), new Vector3(0.66f, 0.2f, 0.56f), m.Dark);
            Part(scoop.transform, PrimitiveType.Cube, "ScoopLip", new Vector3(0f, 0.22f, 0.28f), new Vector3(0.88f, 0.36f, 0.16f), m.Trim);
            scoop.SetActive(false);
            result.EngineScoop = scoop;
        }

        // ---------- Wasp: motorcycle ----------

        private static void BuildMotorcycle(CarVisual result, Transform body, VehicleSpec spec, Palette m)
        {
            float halfL = spec.length * 0.5f;

            // Frame, swingarm, engine.
            Part(body, PrimitiveType.Cube, "Frame", new Vector3(0f, 0.66f, 0f), new Vector3(0.16f, 0.2f, 1.25f), m.Dark);
            Part(body, PrimitiveType.Cube, "SwingarmL", new Vector3(-0.11f, 0.44f, -0.42f), new Vector3(0.06f, 0.08f, 0.62f), m.Dark);
            Part(body, PrimitiveType.Cube, "SwingarmR", new Vector3(0.11f, 0.44f, -0.42f), new Vector3(0.06f, 0.08f, 0.62f), m.Dark);
            Part(body, PrimitiveType.Cube, "Engine", new Vector3(0f, 0.5f, 0.05f), new Vector3(0.34f, 0.34f, 0.5f), m.Dark);
            Part(body, PrimitiveType.Cube, "EngineHead", new Vector3(0f, 0.66f, 0.12f), new Vector3(0.4f, 0.2f, 0.34f), m.Trim);
            Part(body, PrimitiveType.Cylinder, "CrankCover", new Vector3(0.19f, 0.46f, -0.02f), new Vector3(0.26f, 0.04f, 0.26f), m.Trim, new Vector3(0f, 0f, 90f));

            // Tank, seat, tail.
            Part(body, PrimitiveType.Cube, "Tank", new Vector3(0f, 0.88f, 0.16f), new Vector3(0.36f, 0.26f, 0.64f), m.Body);
            Part(body, PrimitiveType.Cube, "Seat", new Vector3(0f, 0.85f, -0.3f), new Vector3(0.3f, 0.1f, 0.6f), m.Dark);
            Part(body, PrimitiveType.Cube, "TailCowl", new Vector3(0f, 0.9f, -0.66f), new Vector3(0.26f, 0.18f, 0.44f), m.Body, new Vector3(-8f, 0f, 0f));

            // Front end: forks, clamp, fender, headlight, handlebar, mirrors.
            Part(body, PrimitiveType.Cube, "ForkL", new Vector3(-0.1f, 0.68f, 0.63f), new Vector3(0.06f, 0.42f, 0.06f), m.Trim, new Vector3(-24f, 0f, 0f));
            Part(body, PrimitiveType.Cube, "ForkR", new Vector3(0.1f, 0.68f, 0.63f), new Vector3(0.06f, 0.42f, 0.06f), m.Trim, new Vector3(-24f, 0f, 0f));
            Part(body, PrimitiveType.Cube, "TripleClamp", new Vector3(0f, 1.02f, 0.48f), new Vector3(0.3f, 0.06f, 0.12f), m.Dark);
            Part(body, PrimitiveType.Cube, "FrontFender", new Vector3(0f, 0.65f, 0.74f), new Vector3(0.18f, 0.05f, 0.46f), m.Body);
            Part(body, PrimitiveType.Cylinder, "Headlight", new Vector3(0f, 0.98f, 0.66f), new Vector3(0.26f, 0.06f, 0.26f), m.Head, new Vector3(90f, 0f, 0f));
            Part(body, PrimitiveType.Cube, "HeadlightBracket", new Vector3(0f, 0.94f, 0.52f), new Vector3(0.08f, 0.1f, 0.14f), m.Dark);
            Part(body, PrimitiveType.Cube, "Handlebar", new Vector3(0f, 1.13f, 0.46f), new Vector3(0.7f, 0.05f, 0.05f), m.Dark);
            Part(body, PrimitiveType.Cube, "GripL", new Vector3(-0.33f, 1.13f, 0.46f), new Vector3(0.1f, 0.07f, 0.07f), m.Trim);
            Part(body, PrimitiveType.Cube, "GripR", new Vector3(0.33f, 1.13f, 0.46f), new Vector3(0.1f, 0.07f, 0.07f), m.Trim);
            Part(body, PrimitiveType.Cube, "MirrorStemL", new Vector3(-0.24f, 1.23f, 0.47f), new Vector3(0.02f, 0.18f, 0.02f), m.Dark, new Vector3(0f, 0f, 18f));
            Part(body, PrimitiveType.Cube, "MirrorStemR", new Vector3(0.24f, 1.23f, 0.47f), new Vector3(0.02f, 0.18f, 0.02f), m.Dark, new Vector3(0f, 0f, -18f));
            Part(body, PrimitiveType.Cube, "MirrorGlassL", new Vector3(-0.29f, 1.31f, 0.47f), new Vector3(0.12f, 0.08f, 0.03f), m.Dark);
            Part(body, PrimitiveType.Cube, "MirrorGlassR", new Vector3(0.29f, 1.31f, 0.47f), new Vector3(0.12f, 0.08f, 0.03f), m.Dark);

            // Rear end: fender, light, plate, exhaust.
            Part(body, PrimitiveType.Cube, "RearFender", new Vector3(0f, 0.62f, -0.72f), new Vector3(0.18f, 0.05f, 0.44f), m.Body);
            Part(body, PrimitiveType.Cube, "Taillight", new Vector3(0f, 0.88f, -0.9f), new Vector3(0.16f, 0.08f, 0.05f), m.Tail);
            Part(body, PrimitiveType.Cube, "PlateRear", new Vector3(0f, 0.68f, -0.9f), new Vector3(0.2f, 0.12f, 0.03f), m.Plate, new Vector3(-15f, 0f, 0f));
            Part(body, PrimitiveType.Cylinder, "Exhaust", new Vector3(0.17f, 0.4f, -0.38f), new Vector3(0.1f, 0.46f, 0.1f), m.Trim, new Vector3(90f, 0f, 0f));
            Part(body, PrimitiveType.Cylinder, "Muffler", new Vector3(0.17f, 0.44f, -0.62f), new Vector3(0.16f, 0.28f, 0.16f), m.Trim, new Vector3(90f, 0f, 0f));

            // Rider. Hidden in first-person view along with the helmet.
            GameObject torso = Part(body, PrimitiveType.Cube, "RiderTorso", new Vector3(0f, 1.2f, -0.14f), new Vector3(0.4f, 0.62f, 0.26f), m.Dark, new Vector3(16f, 0f, 0f));
            GameObject helmet = Part(body, PrimitiveType.Cube, "RiderHelmet", new Vector3(0f, 1.64f, 0.03f), new Vector3(0.3f, 0.3f, 0.34f), m.Body);
            GameObject visor = Part(body, PrimitiveType.Cube, "RiderVisor", new Vector3(0f, 1.64f, 0.19f), new Vector3(0.24f, 0.12f, 0.06f), m.Glass);
            GameObject armL = Part(body, PrimitiveType.Cube, "RiderArmL", new Vector3(-0.265f, 1.275f, 0.18f), new Vector3(0.1f, 0.1f, 0.62f), m.Dark, new Vector3(29f, -8f, 0f));
            GameObject armR = Part(body, PrimitiveType.Cube, "RiderArmR", new Vector3(0.265f, 1.275f, 0.18f), new Vector3(0.1f, 0.1f, 0.62f), m.Dark, new Vector3(29f, 8f, 0f));
            GameObject thighL = Part(body, PrimitiveType.Cube, "RiderThighL", new Vector3(-0.21f, 0.79f, -0.14f), new Vector3(0.13f, 0.16f, 0.46f), m.Dark, new Vector3(34f, 0f, 0f));
            GameObject thighR = Part(body, PrimitiveType.Cube, "RiderThighR", new Vector3(0.21f, 0.79f, -0.14f), new Vector3(0.13f, 0.16f, 0.46f), m.Dark, new Vector3(34f, 0f, 0f));
            GameObject shinL = Part(body, PrimitiveType.Cube, "RiderShinL", new Vector3(-0.22f, 0.54f, 0.05f), new Vector3(0.11f, 0.42f, 0.14f), m.Dark, new Vector3(-14f, 0f, 0f));
            GameObject shinR = Part(body, PrimitiveType.Cube, "RiderShinR", new Vector3(0.22f, 0.54f, 0.05f), new Vector3(0.11f, 0.42f, 0.14f), m.Dark, new Vector3(-14f, 0f, 0f));
            GameObject bootL = Part(body, PrimitiveType.Cube, "RiderBootL", new Vector3(-0.22f, 0.36f, 0.12f), new Vector3(0.13f, 0.1f, 0.3f), m.Dark);
            GameObject bootR = Part(body, PrimitiveType.Cube, "RiderBootR", new Vector3(0.22f, 0.36f, 0.12f), new Vector3(0.13f, 0.1f, 0.3f), m.Dark);
            result.CabinParts.Add(torso);
            result.CabinParts.Add(helmet);
            result.CabinParts.Add(visor);
            result.CabinParts.Add(armL);
            result.CabinParts.Add(armR);
            result.CabinParts.Add(thighL);
            result.CabinParts.Add(thighR);
            result.CabinParts.Add(shinL);
            result.CabinParts.Add(shinR);
            result.CabinParts.Add(bootL);
            result.CabinParts.Add(bootR);

            // Rust patches.
            AddRust(result, body, new Vector3(-0.185f, 0.88f, 0.2f), new Vector3(0.02f, 0.16f, 0.34f), m.Rust);
            AddRust(result, body, new Vector3(0.185f, 0.86f, 0.02f), new Vector3(0.02f, 0.14f, 0.3f), m.Rust);
            AddRust(result, body, new Vector3(-0.06f, 1.012f, 0.2f), new Vector3(0.22f, 0.016f, 0.3f), m.Rust);
            AddRust(result, body, new Vector3(-0.135f, 0.9f, -0.68f), new Vector3(0.02f, 0.12f, 0.28f), m.Rust);
            AddRust(result, body, new Vector3(0.135f, 0.9f, -0.68f), new Vector3(0.02f, 0.12f, 0.28f), m.Rust);
            AddRust(result, body, new Vector3(0f, 0.678f, 0.76f), new Vector3(0.14f, 0.014f, 0.3f), m.Rust);

            // Engine upgrade visual: ram intake on the tank.
            GameObject scoop = Part(body, PrimitiveType.Cube, "EngineScoop", new Vector3(0f, 0.985f, halfL - 0.65f), new Vector3(0.24f, 0.1f, 0.34f), m.Dark);
            Part(scoop.transform, PrimitiveType.Cube, "ScoopLip", new Vector3(0f, 0.04f, 0.2f), new Vector3(0.3f, 0.16f, 0.1f), m.Trim);
            scoop.SetActive(false);
            result.EngineScoop = scoop;
        }

        // ---------- Wheels ----------

        private static void BuildWheels(CarVisual result, Transform visual, VehicleSpec spec, Palette m)
        {
            Vector3[] positions;
            string[] names;
            if (spec.twoWheeler)
            {
                positions = new Vector3[]
                {
                    new Vector3(0f, spec.wheelRadius, spec.wheelBase * 0.5f),
                    new Vector3(0f, spec.wheelRadius, -spec.wheelBase * 0.5f)
                };
                names = new string[] { "Wheel_Front", "Wheel_Rear" };
            }
            else
            {
                // Order: front-left, front-right, rear-left, rear-right.
                positions = new Vector3[]
                {
                    new Vector3(-spec.track * 0.5f, spec.wheelRadius, spec.wheelBase * 0.5f),
                    new Vector3(spec.track * 0.5f, spec.wheelRadius, spec.wheelBase * 0.5f),
                    new Vector3(-spec.track * 0.5f, spec.wheelRadius, -spec.wheelBase * 0.5f),
                    new Vector3(spec.track * 0.5f, spec.wheelRadius, -spec.wheelBase * 0.5f)
                };
                names = new string[] { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            }

            for (int i = 0; i < positions.Length; i++)
            {
                Transform wheelRoot = new GameObject(names[i]).transform;
                wheelRoot.SetParent(visual, false);
                wheelRoot.localPosition = positions[i];

                bool rimOnRight = positions[i].x > 0f;
                AddTire(wheelRoot, Vector3.zero, spec, m, rimOnRight);

                // Tow truck: add an outer tire on each rear wheel.
                if (!spec.twoWheeler && spec.dualRearWheels && i >= 2)
                {
                    float side = positions[i].x > 0f ? 1f : -1f;
                    AddTire(wheelRoot, new Vector3(side * (spec.wheelWidth + 0.06f), 0f, 0f), spec, m, side > 0f);
                }

                result.WheelRoots.Add(wheelRoot);
            }
        }

        private static void AddTire(Transform wheelRoot, Vector3 localPos, VehicleSpec spec, Palette m, bool rimOnRight)
        {
            Part(wheelRoot, PrimitiveType.Cylinder, "Tire", localPos, new Vector3(spec.wheelRadius * 2f, spec.wheelWidth * 0.5f, spec.wheelRadius * 2f), m.Tire, new Vector3(0f, 0f, 90f));
            float rimOut = rimOnRight ? 0.012f : -0.012f;
            Part(wheelRoot, PrimitiveType.Cylinder, "Rim", localPos + new Vector3(rimOut, 0f, 0f), new Vector3(spec.wheelRadius * 1.16f, spec.wheelWidth * 0.5f + 0.02f, spec.wheelRadius * 1.16f), m.Trim, new Vector3(0f, 0f, 90f));
        }

        // ---------- Shared state changes ----------

        /// <summary>Updates colors, rust, upgrade parts, and wheel size from the car state.</summary>
        public static void ApplyState(CarVisual visual, CarState state, VehicleSpec spec)
        {
            if (visual == null || state == null || spec == null)
            {
                return;
            }

            int paint = ((state.paintIndex % spec.paints.Length) + spec.paints.Length) % spec.paints.Length;
            if (visual.BodyMaterial != null)
            {
                visual.BodyMaterial.SetColor("_Color", spec.paints[paint]);
            }

            float bodyCondition = Mathf.Clamp01(state.condition[GameBalance.PartBody]);
            int rustCount = 0;
            if (bodyCondition < 0.985f)
            {
                rustCount = Mathf.Clamp(Mathf.CeilToInt((1f - bodyCondition) * 8f), 1, visual.RustPatches.Count);
            }
            for (int i = 0; i < visual.RustPatches.Count; i++)
            {
                visual.RustPatches[i].SetActive(i < rustCount);
            }

            int engineLevel = GameBalance.GetUpgradeLevel(state, GameBalance.UpgradeEngine);
            int suspensionLevel = GameBalance.GetUpgradeLevel(state, GameBalance.UpgradeSuspension);
            if (visual.EngineScoop != null)
            {
                visual.EngineScoop.SetActive(engineLevel >= 1);
            }
            if (visual.Wing != null)
            {
                visual.Wing.SetActive(suspensionLevel >= 2);
            }
            if (visual.BodyGroup != null)
            {
                visual.BodyGroup.localPosition = new Vector3(0f, 0.022f * suspensionLevel, 0f);
            }

            float radius = GameBalance.WheelRadius(spec, state);
            float wheelScale = radius / Mathf.Max(0.01f, spec.wheelRadius);
            for (int i = 0; i < visual.WheelRoots.Count; i++)
            {
                if (visual.WheelRoots[i] != null)
                {
                    visual.WheelRoots[i].localScale = new Vector3(wheelScale, wheelScale, wheelScale);
                }
            }
        }

        /// <summary>Hides the roof, glass, and rider in first-person view so the camera can see out.</summary>
        public static void SetFirstPerson(CarVisual visual, bool firstPerson)
        {
            if (visual == null)
            {
                return;
            }
            for (int i = 0; i < visual.CabinParts.Count; i++)
            {
                if (visual.CabinParts[i] != null)
                {
                    visual.CabinParts[i].SetActive(!firstPerson);
                }
            }
        }

        private static void AddRust(CarVisual result, Transform parent, Vector3 pos, Vector3 size, Material rust)
        {
            AddRust(result, parent, pos, size, rust, Vector3.zero);
        }

        private static void AddRust(CarVisual result, Transform parent, Vector3 pos, Vector3 size, Material rust, Vector3 euler)
        {
            GameObject go = Part(parent, PrimitiveType.Cube, "Rust", pos, size, rust, euler);
            result.RustPatches.Add(go);
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material)
        {
            return Part(parent, type, name, localPos, localScale, material, Vector3.zero);
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            return go;
        }
    }
}
