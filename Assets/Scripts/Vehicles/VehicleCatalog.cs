using UnityEngine;

namespace JunkyardGarage
{
    public sealed class VehicleSpec
    {
        public string id;
        public string displayName;
        public string className;
        public string tagline;

        // Price in the garage. 0 means the vehicle is owned from the start.
        public int price;

        // Size in meters. The vehicle origin is on the ground, in the center.
        public float length;
        public float width;
        public float wheelBase;
        public float track;
        public float wheelRadius;
        public float wheelWidth;

        // Driving and physics values.
        public float mass;
        public float topSpeed;        // meters per second, fully repaired, stock engine
        public float torque;          // newton-meters per driven wheel, fully repaired, stock engine
        public float frontDrive;      // fraction of engine torque sent to the front wheels
        public float brakeTorque;     // brake torque for one wheel
        public float steerLow;        // steering angle in degrees at a stop
        public float steerHigh;       // steering angle in degrees at top speed
        public float gripScale;       // tire grip multiplier
        public float centerOfMassY;
        public float colliderHeight;
        public float colliderCenterY;
        public float suspensionDistance;
        public float repairScale;     // repair cost multiplier
        public float upgradeScale;    // upgrade cost multiplier
        public bool twoWheeler;
        public bool dualRearWheels;

        // Camera anchors, in local space.
        public float eyeSide;
        public float eyeHeight;
        public float eyeForward;
        public float cameraBack;
        public float cameraHeight;
        public float headlightY;

        public Color[] paints;
        public string[] paintNames;
    }

    /// <summary>The list of vehicles. Each one keeps its own repairs, upgrades, and paint.</summary>
    public static class VehicleCatalog
    {
        public static readonly VehicleSpec Daisy = new VehicleSpec
        {
            id = "daisy",
            displayName = "Daisy",
            className = "Compact hatchback",
            tagline = "A little rough. A lot of heart.",
            price = 300,
            length = 4.1f,
            width = 1.78f,
            wheelBase = 2.45f,
            track = 1.52f,
            wheelRadius = 0.35f,
            wheelWidth = 0.24f,
            mass = 1200f,
            topSpeed = 24f,
            torque = 820f,
            frontDrive = 0.25f,
            brakeTorque = 6500f,
            steerLow = 32f,
            steerHigh = 15f,
            gripScale = 1f,
            centerOfMassY = 0.42f,
            colliderHeight = 0.98f,
            colliderCenterY = 0.76f,
            suspensionDistance = 0.22f,
            repairScale = 1f,
            upgradeScale = 1f,
            twoWheeler = false,
            dualRearWheels = false,
            eyeSide = 0.32f,
            eyeHeight = 1.22f,
            eyeForward = 0.10f,
            cameraBack = 7.2f,
            cameraHeight = 2.7f,
            headlightY = 0.84f,
            paints = new Color[]
            {
                Mat.Hex("#b3402f"), // Rust Red
                Mat.Hex("#d39b2f"), // Mustard
                Mat.Hex("#2f6c9e"), // Junkyard Blue
                Mat.Hex("#d8cfb8"), // Cream
                Mat.Hex("#356b4a"), // Forest Green
                Mat.Hex("#74457a")  // Plum
            },
            paintNames = new string[]
            {
                "Rust Red",
                "Mustard",
                "Junkyard Blue",
                "Cream",
                "Forest Green",
                "Plum"
            }
        };

        public static readonly VehicleSpec Bruno = new VehicleSpec
        {
            id = "bruno",
            displayName = "Bruno",
            className = "Tow truck",
            tagline = "Slow, heavy, and built to haul.",
            price = 650,
            length = 6.6f,
            width = 2.35f,
            wheelBase = 4.0f,
            track = 2.0f,
            wheelRadius = 0.48f,
            wheelWidth = 0.34f,
            mass = 2800f,
            topSpeed = 20f,
            torque = 1500f,
            frontDrive = 0f,
            brakeTorque = 9000f,
            steerLow = 30f,
            steerHigh = 13f,
            gripScale = 1.05f,
            centerOfMassY = 0.75f,
            colliderHeight = 1.7f,
            colliderCenterY = 1.35f,
            suspensionDistance = 0.20f,
            repairScale = 1.25f,
            upgradeScale = 1.2f,
            twoWheeler = false,
            dualRearWheels = true,
            eyeSide = -0.42f,
            eyeHeight = 1.95f,
            eyeForward = 2.45f,
            cameraBack = 10.5f,
            cameraHeight = 4.4f,
            headlightY = 1.32f,
            paints = new Color[]
            {
                Mat.Hex("#d98324"), // Tow Amber
                Mat.Hex("#2f5f8a"), // Fleet Blue
                Mat.Hex("#e4c22e"), // Hi-Vis Yellow
                Mat.Hex("#d8d3c6"), // Workshop White
                Mat.Hex("#4a5158")  // Gunmetal
            },
            paintNames = new string[]
            {
                "Tow Amber",
                "Fleet Blue",
                "Hi-Vis Yellow",
                "Workshop White",
                "Gunmetal"
            }
        };

        public static readonly VehicleSpec Wasp = new VehicleSpec
        {
            id = "wasp",
            displayName = "Wasp",
            className = "Motorcycle",
            tagline = "Two wheels and a bad attitude.",
            price = 420,
            length = 2.1f,
            width = 0.62f,
            wheelBase = 1.45f,
            track = 0f,
            wheelRadius = 0.31f,
            wheelWidth = 0.12f,
            mass = 210f,
            topSpeed = 33f,
            torque = 300f,
            frontDrive = 0f,
            brakeTorque = 1600f,
            steerLow = 36f,
            steerHigh = 18f,
            gripScale = 1f,
            centerOfMassY = 0.35f,
            colliderHeight = 0.9f,
            colliderCenterY = 0.6f,
            suspensionDistance = 0.16f,
            repairScale = 0.8f,
            upgradeScale = 0.9f,
            twoWheeler = true,
            dualRearWheels = false,
            eyeSide = 0f,
            eyeHeight = 1.42f,
            eyeForward = 0.15f,
            cameraBack = 5.0f,
            cameraHeight = 2.1f,
            headlightY = 0.96f,
            paints = new Color[]
            {
                Mat.Hex("#e6b422"), // Wasp Yellow
                Mat.Hex("#c23127"), // Race Red
                Mat.Hex("#22262c"), // Midnight
                Mat.Hex("#6fae2f"), // Lime
                Mat.Hex("#2d5ea8")  // Cobalt
            },
            paintNames = new string[]
            {
                "Wasp Yellow",
                "Race Red",
                "Midnight",
                "Lime",
                "Cobalt"
            }
        };

        public static readonly VehicleSpec[] All = { Daisy, Bruno, Wasp };

        public static int Count
        {
            get { return All.Length; }
        }

        public static VehicleSpec Get(int index)
        {
            return All[Mathf.Clamp(index, 0, All.Length - 1)];
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        public static string DriveName(VehicleSpec spec)
        {
            if (spec.twoWheeler)
            {
                return "Rear wheel (2 wheels)";
            }
            return spec.frontDrive > 0f ? "All-wheel drive" : "Rear-wheel drive";
        }
    }
}
