using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>Reads and writes the save file as JSON in the player's data folder.</summary>
    public static class SaveSystem
    {
        public const string FileName = "junkyard-garage-save.json";

        static readonly string BatchSlot=Guid.NewGuid().ToString("N");
        public static string SavePath
        {
            get {
                // Isolate editor and automated sessions from the desktop career.
                if(Application.isBatchMode)
                    return Path.Combine(Application.temporaryCachePath,"JG-Batch",BatchSlot,FileName);
                if(Application.isEditor)
                    return Path.Combine(Application.persistentDataPath,"Editor",FileName);
                return Path.Combine(Application.persistentDataPath,FileName);
            }
        }

        public static bool HasSave
        {
            get { return File.Exists(SavePath); }
        }

        public static bool Save(SaveData data)
        {
            if (data == null)
            {
                return false;
            }

            string tempPath = SavePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                data.version = GameBalance.Version;
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tempPath, json);
                if(File.Exists(SavePath)){
                    string backup=SavePath+".previous";
                    File.Replace(tempPath,SavePath,backup);
                }else File.Move(tempPath,SavePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Junkyard Garage: save failed. " + ex.Message);
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch (Exception)
                {
                    // Nothing else to do.
                }
                return false;
            }
        }

        public static SaveData Load()
        {
            if (!HasSave)
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    return null;
                }
                return Normalize(data);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Junkyard Garage: load failed. " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Makes the vehicle list match the catalog. Missing vehicles are added as locked,
        /// and a version 1 save (Daisy only) is moved into Daisy's slot.
        /// </summary>
        public static void EnsureVehicleSlots(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            if (data.vehicles == null)
            {
                data.vehicles = new List<VehicleSlot>();
            }
            if (data.car == null)
            {
                data.car = new CarState();
            }

            List<VehicleSlot> old = data.vehicles;
            List<VehicleSlot> ordered = new List<VehicleSlot>();
            for (int i = 0; i < VehicleCatalog.Count; i++)
            {
                VehicleSpec spec = VehicleCatalog.All[i];
                VehicleSlot found = null;
                for (int j = 0; j < old.Count; j++)
                {
                    if (old[j] != null && old[j].id == spec.id)
                    {
                        found = old[j];
                        break;
                    }
                }

                VehicleSlot slot = new VehicleSlot();
                slot.id = spec.id;
                if (found != null)
                {
                    slot.owned = found.owned;
                    slot.state = found.state ?? new CarState();
                }
                else
                {
                    slot.owned = i == 0;
                    slot.state = i == 0 && data.car != null ? data.car : new CarState();
                }
                ordered.Add(slot);
            }

            // Preserve empty careers as well as previously purchased vehicles.
            data.vehicles = ordered;

            data.vehicleIndex = Mathf.Clamp(data.vehicleIndex, 0, ordered.Count - 1);
            if (!ordered[data.vehicleIndex].owned)
            {
                data.vehicleIndex = 0;
            }
            data.car = ordered[data.vehicleIndex].state;
        }

        /// <summary>Clamps bad or old values so a broken save can still load.</summary>
        public static SaveData Normalize(SaveData data)
        {
            if (data == null)
            {
                return SaveData.CreateNew();
            }

            data.version = GameBalance.Version;
            data.money = Safe(data.money, GameBalance.StartingMoney, 0f, 100000000f);
            data.day = Mathf.Clamp(data.day, 1, 1000000);
            data.hour = Mathf.Repeat(Safe(data.hour, 8f, -1000000f, 1000000f), 24f);
            data.jobsDone = Mathf.Max(0, data.jobsDone);
            data.jobsFailed = Mathf.Max(0, data.jobsFailed);
            data.reputation = Mathf.Max(0, data.reputation);

            if (data.car == null)
            {
                data.car = new CarState();
            }
            EnsureVehicleSlots(data);
            for (int i = 0; i < data.vehicles.Count; i++)
            {
                VehicleSlot slot = data.vehicles[i];
                if (slot.state == null)
                {
                    slot.state = new CarState();
                }
                NormalizeCarState(slot.state, VehicleCatalog.All[i]);
            }
            data.car = data.vehicles[data.vehicleIndex].state;

            if (data.job == null)
            {
                data.job = new ActiveJobState();
            }
            if (JobCatalog.Templates.Length > 0)
            {
                data.job.templateIndex = Mathf.Clamp(data.job.templateIndex, 0, JobCatalog.Templates.Length - 1);
            }
            data.job.stage = Mathf.Clamp(data.job.stage, 0, 1);
            data.job.timeLeft = Safe(data.job.timeLeft, 0f, 0f, 100000f);
            if (!data.job.active)
            {
                data.job.timeLeft = 0f;
                data.job.stage = 0;
            }

            bool badCarPos = IsBadPosition(data.carX, data.carZ);
            if (badCarPos)
            {
                data.carX = GameBalance.BayPosition.x;
                data.carZ = GameBalance.BayPosition.z;
                data.carYaw = GameBalance.BayYaw;
            }
            data.carYaw = Safe(data.carYaw, GameBalance.BayYaw, -100000f, 100000f);

            if (IsBadPosition(data.playerX, data.playerZ) || badCarPos)
            {
                data.playerX = GameBalance.PlayerStart.x;
                data.playerZ = GameBalance.PlayerStart.z;
                data.playerYaw = 0f;
            }
            data.playerYaw = Safe(data.playerYaw, 0f, -100000f, 100000f);

            return data;
        }

        private static void NormalizeCarState(CarState car, VehicleSpec spec)
        {
            if (car.condition == null || car.condition.Length != GameBalance.ConditionCount)
            {
                car.condition = new CarState().condition;
            }
            for (int i = 0; i < GameBalance.ConditionCount; i++)
            {
                car.condition[i] = Safe(car.condition[i], 0.5f, 0f, 1f);
            }
            car.engineLevel = Mathf.Clamp(car.engineLevel, 0, GameBalance.MaxUpgradeLevel);
            car.tireLevel = Mathf.Clamp(car.tireLevel, 0, GameBalance.MaxUpgradeLevel);
            car.suspensionLevel = Mathf.Clamp(car.suspensionLevel, 0, GameBalance.MaxUpgradeLevel);
            car.paintIndex = Mathf.Clamp(car.paintIndex, 0, spec.paints.Length - 1);
        }

        private static bool IsBadPosition(float x, float z)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z))
            {
                return true;
            }
            return Mathf.Abs(x)>298f || Mathf.Abs(z)>258f || (x>108 && x<144 && Mathf.Abs(z-2)>6.4f && Mathf.Abs(Mathf.Abs(z)-180)>6.4f);
        }

        private static float Safe(float value, float fallback, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }
            return Mathf.Clamp(value, min, max);
        }
    }
}

