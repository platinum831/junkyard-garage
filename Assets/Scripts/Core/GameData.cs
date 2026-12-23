using System;
using System.Collections.Generic;
using UnityEngine;

namespace JunkyardGarage
{
    public enum GameMode
    {
        MainMenu,
        Playing,
        Garage,
        Jobs,
        Paused,
        Business, Setup, HowToPlay
    }

    [Serializable]
    public class CarState
    {
        public float[] condition = new float[] { 0.35f, 0.55f, 0.40f, 0.30f };
        public int engineLevel = 0;
        public int tireLevel = 0;
        public int suspensionLevel = 0;
        public int paintIndex = 0;
    }

    [Serializable]
    public class ActiveJobState
    {
        public bool active = false;
        public int templateIndex = 0;
        public int stage = 0;
        public float timeLeft = 0f;
    }

    [Serializable]
    public class VehicleSlot
    {
        public string id;
        public bool owned = false;
        public CarState state = new CarState();
    }

    [Serializable]
    public class SaveData
    {
        public YardEconomy yard;
        public int version = GameBalance.Version;
        public float money = GameBalance.StartingMoney;
        public int day = 1;
        public float hour = 8f;
        public int jobsDone = 0;
        public int jobsFailed = 0;
        public int reputation = 0;
        public int vehicleIndex = 0;
        public List<VehicleSlot> vehicles = new List<VehicleSlot>();
        // State of the vehicle in the bay. Always the same object as vehicles[vehicleIndex].state.
        public CarState car = new CarState();
        public ActiveJobState job = new ActiveJobState();
        public bool wasDriving = false;
        public float carX = GameBalance.BayPosition.x;
        public float carZ = GameBalance.BayPosition.z;
        public float carYaw = GameBalance.BayYaw;
        public float playerX = GameBalance.PlayerStart.x;
        public float playerZ = GameBalance.PlayerStart.z;
        public float playerYaw = 0f;

        public static SaveData CreateNew()
        {
            SaveData data = new SaveData();
            data.car = new CarState();
            data.job = new ActiveJobState();
            data.money = GameBalance.StartingMoney;
            data.day = 1;
            data.hour = 8f;
            data.carX = GameBalance.BayPosition.x;
            data.carZ = GameBalance.BayPosition.z;
            data.carYaw = GameBalance.BayYaw;
            data.playerX = GameBalance.PlayerStart.x;
            data.playerZ = GameBalance.PlayerStart.z;
            data.playerYaw = 0f;
            data.vehicleIndex = 0;
            data.vehicles = new List<VehicleSlot>();
            SaveSystem.EnsureVehicleSlots(data);
            foreach(var slot in data.vehicles)slot.owned=false;
            return data;
        }
    }

    /// <summary>All tuning numbers and shared positions live here.</summary>
    public static class GameBalance
    {
        public const int Version = 2;
        public const float StartingMoney = 300f;
        public const float DayLengthSeconds = 480f;
        public const float PaintCost = 40f;
        public const int MaxUpgradeLevel = 3;
        public const int ConditionCount = 4;

        public const int PartEngine = 0;
        public const int PartBody = 1;
        public const int PartTires = 2;
        public const int PartBattery = 3;

        public const int UpgradeEngine = 0;
        public const int UpgradeTires = 1;
        public const int UpgradeSuspension = 2;

        public static readonly string[] PartNames = { "Engine", "Body", "Tires", "Battery" };
        public static readonly string[] PartNotes =
        {
            "power limited",
            "rust and dents",
            "less grip",
            "corroded contacts"
        };
        public static readonly int[] RepairBaseCosts = { 160, 120, 90, 70 };

        public static readonly string[] UpgradeNames = { "Engine", "Tires", "Suspension" };
        public static readonly string[] UpgradeNotes =
        {
            "Top speed and power",
            "More grip in turns",
            "Stiffer springs, less sway"
        };
        public static readonly int[] UpgradeBaseCosts = { 180, 140, 120 };
        public static readonly int[] UpgradeStepCosts = { 160, 130, 110 };

        // World layout (must match WorldBuilder).
        public static readonly Vector3 BayPosition = new Vector3(-11f, 0f, -1.5f);
        public const float BayYaw = 180f;
        public static readonly Vector3 PlayerStart = new Vector3(-8.9f, 0f, -1.5f);
        public static readonly Vector3 BayZoneCenter = new Vector3(-11f, 0f, 2.2f);
        public const float BayZoneRadius = 4.7f;
        public static readonly Vector3 BoardPosition = new Vector3(-4f, 0f, 1.7f);
        public const float BoardRadius = 2.9f;
        public const float JobRadius = 4.4f;
        public const float EnterCarRadius = 4.2f;

        public const int PlayerLayer = 2;
        public const int CarLayer = 8;
        public const int DriveMask = ~((1 << PlayerLayer) | (1 << CarLayer));

        public static int RepairCost(VehicleSpec spec, CarState car, int part)
        {
            float missing = 1f - Mathf.Clamp01(car.condition[part]);
            float scale = spec != null ? spec.repairScale : 1f;
            int cost = Mathf.CeilToInt(missing * RepairBaseCosts[part] * scale - 0.001f);
            return Mathf.Max(0, cost);
        }

        public static int RepairAllCost(VehicleSpec spec, CarState car)
        {
            int total = 0;
            for (int i = 0; i < ConditionCount; i++)
            {
                total += RepairCost(spec, car, i);
            }
            return total;
        }

        public static int GetUpgradeLevel(CarState car, int type)
        {
            switch (type)
            {
                case UpgradeEngine: return Mathf.Clamp(car.engineLevel, 0, MaxUpgradeLevel);
                case UpgradeTires: return Mathf.Clamp(car.tireLevel, 0, MaxUpgradeLevel);
                case UpgradeSuspension: return Mathf.Clamp(car.suspensionLevel, 0, MaxUpgradeLevel);
                default: return 0;
            }
        }

        public static void SetUpgradeLevel(CarState car, int type, int level)
        {
            int clamped = Mathf.Clamp(level, 0, MaxUpgradeLevel);
            switch (type)
            {
                case UpgradeEngine: car.engineLevel = clamped; break;
                case UpgradeTires: car.tireLevel = clamped; break;
                case UpgradeSuspension: car.suspensionLevel = clamped; break;
            }
        }

        public static int UpgradeCost(VehicleSpec spec, CarState car, int type)
        {
            int level = GetUpgradeLevel(car, type);
            if (level >= MaxUpgradeLevel)
            {
                return -1;
            }
            float scale = spec != null ? spec.upgradeScale : 1f;
            return Mathf.CeilToInt((UpgradeBaseCosts[type] + UpgradeStepCosts[type] * level) * scale);
        }

        public static float OverallCondition(CarState car)
        {
            float sum = 0f;
            for (int i = 0; i < ConditionCount; i++)
            {
                sum += Mathf.Clamp01(car.condition[i]);
            }
            return sum / ConditionCount;
        }

        /// <summary>Top speed in meters per second.</summary>
        public static float MaxSpeed(VehicleSpec spec, CarState car)
        {
            float engine = Mathf.Clamp01(car.condition[PartEngine]);
            float baseSpeed = spec != null ? spec.topSpeed : 24f;
            return baseSpeed * (1f + 0.12f * GetUpgradeLevel(car, UpgradeEngine)) * Mathf.Lerp(0.72f, 1f, engine);
        }

        /// <summary>Motor torque for one driven wheel, in newton-meters.</summary>
        public static float EngineTorque(VehicleSpec spec, CarState car)
        {
            float engine = Mathf.Clamp01(car.condition[PartEngine]);
            float baseTorque = spec != null ? spec.torque : 820f;
            return baseTorque * (1f + 0.18f * GetUpgradeLevel(car, UpgradeEngine)) * Mathf.Lerp(0.55f, 1f, engine);
        }

        public static float TireGrip(CarState car)
        {
            float tires = Mathf.Clamp01(car.condition[PartTires]);
            return (1f + 0.15f * GetUpgradeLevel(car, UpgradeTires)) * Mathf.Lerp(0.70f, 1f, tires);
        }

        public static float Spring(VehicleSpec spec, CarState car)
        {
            float massScale = spec != null ? Mathf.Max(0.3f, spec.mass / 1200f) : 1f;
            return (38000f + 5000f * GetUpgradeLevel(car, UpgradeSuspension)) * massScale;
        }

        public static float Damper(VehicleSpec spec, CarState car)
        {
            float massScale = spec != null ? Mathf.Max(0.3f, spec.mass / 1200f) : 1f;
            return (3900f + 500f * GetUpgradeLevel(car, UpgradeSuspension)) * massScale;
        }

        public static float WheelRadius(VehicleSpec spec, CarState car)
        {
            return spec.wheelRadius + 0.012f * GetUpgradeLevel(car, UpgradeTires);
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static string FormatMoney(float money)
        {
            return "$" + Mathf.FloorToInt(Mathf.Max(0f, money)).ToString();
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString() + ":" + secs.ToString("00");
        }

        public static string FormatClock(float hour, int day)
        {
            float wrapped = Mathf.Repeat(hour, 24f);
            int h = Mathf.FloorToInt(wrapped);
            int m = Mathf.FloorToInt((wrapped - h) * 60f);
            return "Day " + day + "  \u00B7  " + h.ToString("00") + ":" + m.ToString("00");
        }
    }
}
