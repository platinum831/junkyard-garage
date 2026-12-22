// Headless checks for the pure game logic (save data, vehicle catalog, economy, job offers).
// What this does NOT cover: Unity import, scene, UI, physics, visuals. Those need the Editor.
using System;
using System.Collections.Generic;
using System.IO;
using JunkyardGarage;
using UnityEngine;

static class Program
{
    static int passed;
    static int failed;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { passed++; Console.WriteLine("PASS  " + name); }
        else { failed++; Console.WriteLine("FAIL  " + name + (detail != "" ? "  -> " + detail : "")); }
    }

    static void Eq<T>(string name, T actual, T expected)
    {
        Check(name, EqualityComparer<T>.Default.Equals(actual, expected), "got " + actual + ", want " + expected);
    }

    static void ResetSaveFolder()
    {
        if (Directory.Exists(Application.persistentDataPath)) { Directory.Delete(Application.persistentDataPath, true); }
        Directory.CreateDirectory(Application.persistentDataPath);
    }

    static int Main()
    {
        ResetSaveFolder();

        // ---------- Catalog ----------
        Eq("catalog has 3 vehicles", VehicleCatalog.Count, 3);
        Eq("catalog Get clamps low", VehicleCatalog.Get(-5).id, "daisy");
        Eq("catalog Get clamps high", VehicleCatalog.Get(99).id, "wasp");
        Eq("IndexOf daisy", VehicleCatalog.IndexOf("daisy"), 0);
        Eq("IndexOf bruno", VehicleCatalog.IndexOf("bruno"), 1);
        Eq("IndexOf wasp", VehicleCatalog.IndexOf("wasp"), 2);
        Eq("IndexOf unknown", VehicleCatalog.IndexOf("nope"), -1);
        Eq("DriveName daisy", VehicleCatalog.DriveName(VehicleCatalog.Daisy), "All-wheel drive");
        Eq("DriveName bruno", VehicleCatalog.DriveName(VehicleCatalog.Bruno), "Rear-wheel drive");
        Eq("DriveName wasp", VehicleCatalog.DriveName(VehicleCatalog.Wasp), "Rear wheel (2 wheels)");
        Check("only Daisy is free", VehicleCatalog.Daisy.price == 0 && VehicleCatalog.Bruno.price > 0 && VehicleCatalog.Wasp.price > 0);
        Eq("bruno price 650", VehicleCatalog.Bruno.price, 650);
        Eq("wasp price 420", VehicleCatalog.Wasp.price, 420);
        Check("wasp is two wheeler", VehicleCatalog.Wasp.twoWheeler && !VehicleCatalog.Wasp.dualRearWheels);
        Check("bruno has dual rear wheels", VehicleCatalog.Bruno.dualRearWheels && !VehicleCatalog.Bruno.twoWheeler);
        var ids = new HashSet<string>();
        var okSpecs = true;
        string specProblem = "";
        foreach (VehicleSpec s in VehicleCatalog.All)
        {
            if (!ids.Add(s.id)) { okSpecs = false; specProblem = "duplicate id " + s.id; }
            if (s.paints == null || s.paintNames == null || s.paints.Length != s.paintNames.Length || s.paints.Length == 0)
            { okSpecs = false; specProblem = s.id + " paint list mismatch"; }
            if (s.wheelBase <= 0f || s.wheelRadius <= 0f || s.mass <= 0f || s.topSpeed <= 0f || s.torque <= 0f || s.brakeTorque <= 0f)
            { okSpecs = false; specProblem = s.id + " bad physics number"; }
            if (s.repairScale <= 0f || s.upgradeScale <= 0f) { okSpecs = false; specProblem = s.id + " bad cost scale"; }
        }
        Check("specs are valid (ids, paints, numbers)", okSpecs, specProblem);

        // ---------- New game ----------
        SaveData fresh = SaveData.CreateNew();
        Eq("new game money 300", fresh.money, 300f);
        Eq("new game version 2", fresh.version, 2);
        Eq("new game has 3 slots", fresh.vehicles.Count, 3);
        Check("slot ids follow catalog", fresh.vehicles[0].id == "daisy" && fresh.vehicles[1].id == "bruno" && fresh.vehicles[2].id == "wasp");
        Check("only Daisy owned on new game", fresh.vehicles[0].owned && !fresh.vehicles[1].owned && !fresh.vehicles[2].owned);
        Check("Data.car is the active slot state", ReferenceEquals(fresh.car, fresh.vehicles[0].state));
        Check("slot states are separate objects", !ReferenceEquals(fresh.vehicles[0].state, fresh.vehicles[1].state) && !ReferenceEquals(fresh.vehicles[1].state, fresh.vehicles[2].state));
        Check("new game has no save file yet", !SaveSystem.HasSave);
        Eq("starting repair-all cost (Daisy, 261)", GameBalance.RepairAllCost(VehicleCatalog.Daisy, fresh.car), 261);
        Eq("player can afford full repair at start", 300 >= GameBalance.RepairAllCost(VehicleCatalog.Daisy, fresh.car), true);

        // ---------- Save / load round trip (two owned, truck active) ----------
        SaveData d = SaveData.CreateNew();
        d.money = 1234.5f;
        d.day = 4; d.hour = 19.75f; d.jobsDone = 7; d.jobsFailed = 1; d.reputation = 3;
        d.vehicles[1].owned = true;
        d.vehicles[1].state.condition = new float[] { 1f, 0.8f, 0.5f, 0.25f };
        d.vehicles[1].state.engineLevel = 2;
        d.vehicles[1].state.tireLevel = 1;
        d.vehicles[1].state.suspensionLevel = 3;
        d.vehicles[1].state.paintIndex = 4;
        d.vehicles[2].state.paintIndex = 3; // paint kept on a car the player does not own yet
        d.vehicleIndex = 1;
        d.car = d.vehicles[1].state;
        d.job.active = true; d.job.templateIndex = 4; d.job.stage = 1; d.job.timeLeft = 42.5f;
        d.wasDriving = true; d.carX = 12f; d.carZ = -7f; d.carYaw = 95f;
        d.playerX = 11f; d.playerZ = -5f; d.playerYaw = 30.5f;
        Check("save writes the file", SaveSystem.Save(d));

        string json = File.ReadAllText(SaveSystem.SavePath);
        Check("no temp file left after save", !File.Exists(SaveSystem.SavePath + ".tmp"));
        Check("save file is readable JSON", json.Contains("\"vehicles\"") && json.Contains("\"bruno\""));
        SaveData l = SaveSystem.Load();
        Check("load returns data", l != null);
        if (l != null)
        {
            Eq("round trip money", l.money, 1234.5f);
            Eq("round trip day", l.day, 4);
            Eq("round trip hour", l.hour, 19.75f);
            Eq("round trip jobsDone", l.jobsDone, 7);
            Eq("round trip vehicleIndex", l.vehicleIndex, 1);
            Eq("round trip wasDriving", l.wasDriving, true);
            Eq("round trip car position", l.carX, 12f);
            Eq("round trip car yaw", l.carYaw, 95f);
            Check("round trip job", l.job.active && l.job.templateIndex == 4 && l.job.stage == 1 && l.job.timeLeft == 42.5f);
            Check("round trip ownership", l.vehicles[0].owned && l.vehicles[1].owned && !l.vehicles[2].owned);
            Check("round trip bruno condition", l.vehicles[1].state.condition.Length == 4 && l.vehicles[1].state.condition[0] == 1f && l.vehicles[1].state.condition[3] == 0.25f);
            Check("round trip bruno upgrades", l.vehicles[1].state.engineLevel == 2 && l.vehicles[1].state.tireLevel == 1 && l.vehicles[1].state.suspensionLevel == 3);
            Eq("round trip bruno paint", l.vehicles[1].state.paintIndex, 4);
            Eq("round trip wasp paint", l.vehicles[2].state.paintIndex, 3);
            Check("loaded Data.car is the active slot", ReferenceEquals(l.car, l.vehicles[1].state));
            Check("loaded Daisy is not the active car", !ReferenceEquals(l.car, l.vehicles[0].state));
            Check("loaded conditions are not shared", !ReferenceEquals(l.vehicles[0].state.condition, l.vehicles[1].state.condition));
        }

        // ---------- Second save after switching cars keeps both states ----------
        d.vehicleIndex = 0;
        d.car = d.vehicles[0].state;
        SaveSystem.Save(d);
        SaveData l2 = SaveSystem.Load();
        Check("second save keeps bruno upgrades", l2 != null && l2.vehicles[1].state.engineLevel == 2 && l2.vehicles[1].state.paintIndex == 4 && l2.vehicles[1].state.condition[2] == 0.5f);
        Eq("second save active index", l2.vehicleIndex, 0);
        Check("second save Data.car is Daisy", ReferenceEquals(l2.car, l2.vehicles[0].state));

        // ---------- Version 1 save migration ----------
        string v1 = @"{
          ""version"": 1, ""money"": 777, ""day"": 3, ""hour"": 10.5, ""jobsDone"": 2,
          ""car"": { ""condition"": [0.9, 0.8, 0.7, 0.6], ""engineLevel"": 1, ""tireLevel"": 0, ""suspensionLevel"": 2, ""paintIndex"": 3 },
          ""job"": { ""active"": false, ""templateIndex"": 1, ""stage"": 0, ""timeLeft"": 0 },
          ""wasDriving"": false, ""carX"": -11, ""carZ"": 4.4, ""carYaw"": 180, ""playerX"": -8.9, ""playerZ"": 0.2, ""playerYaw"": 0
        }";
        File.WriteAllText(SaveSystem.SavePath, v1);
        SaveData m = SaveSystem.Load();
        Check("v1 save loads", m != null);
        if (m != null)
        {
            Eq("v1 money kept", m.money, 777f);
            Eq("v1 upgraded to version 2", m.version, 2);
            Eq("v1 gets 3 slots", m.vehicles.Count, 3);
            Check("v1 Daisy owned, others locked", m.vehicles[0].owned && !m.vehicles[1].owned && !m.vehicles[2].owned);
            Eq("v1 car moved into Daisy slot", m.car.paintIndex, 3);
            Eq("v1 car condition moved", m.car.condition[0], 0.9f);
            Eq("v1 suspension upgrade kept", m.car.suspensionLevel, 2);
            Eq("v1 active vehicle is Daisy", m.vehicleIndex, 0);
            Check("v1 car is the Daisy slot state", ReferenceEquals(m.car, m.vehicles[0].state));
            Check("v1 job kept", !m.job.active && m.job.templateIndex == 1);
        }
        SaveSystem.Save(m);
        SaveData m2 = SaveSystem.Load();
        Check("migrated save re-saves and reloads", m2 != null && m2.vehicles.Count == 3 && m2.car.paintIndex == 3 && m2.money == 777f);

        // ---------- Broken saves ----------
        File.WriteAllText(SaveSystem.SavePath, "this is not json {{{");
        Check("garbage save returns null", SaveSystem.Load() == null);

        File.WriteAllText(SaveSystem.SavePath, "");
        Check("empty save returns null", SaveSystem.Load() == null);

        File.WriteAllText(SaveSystem.SavePath, "{}");
        SaveData e = SaveSystem.Load();
        Check("empty object save becomes a playable new game", e != null && e.money == 300f && e.vehicles.Count == 3 && e.vehicles[0].owned && e.car != null);

        string bad = @"{
          ""version"": 2, ""money"": -50, ""day"": -3, ""hour"": 99, ""jobsDone"": -5, ""jobsFailed"": -1, ""reputation"": -9,
          ""vehicleIndex"": 99,
          ""vehicles"": [
            { ""id"": ""daisy"", ""owned"": false, ""state"": { ""condition"": [5, -2], ""engineLevel"": 99, ""tireLevel"": -3, ""suspensionLevel"": 7, ""paintIndex"": 42 } },
            { ""id"": ""bruno"", ""owned"": false, ""state"": { ""condition"": null, ""engineLevel"": 0, ""tireLevel"": 0, ""suspensionLevel"": 0, ""paintIndex"": 99 } },
            { ""id"": ""wasp"", ""owned"": false, ""state"": null },
            { ""id"": ""ghost"", ""owned"": true, ""state"": { } }
          ],
          ""carX"": -99999, ""carZ"": 9999, ""carYaw"": -99999,
          ""playerX"": 1e300, ""playerZ"": 0,
          ""job"": { ""active"": true, ""templateIndex"": 77, ""stage"": 5, ""timeLeft"": -20 }
        }";
        File.WriteAllText(SaveSystem.SavePath, bad);
        SaveData b = SaveSystem.Load();
        Check("bad-value save loads", b != null);
        if (b != null)
        {
            Eq("bad money clamped to 0", b.money, 0f);
            Eq("bad day clamped to 1", b.day, 1);
            Eq("bad hour wrapped", b.hour, 3f);
            Eq("bad counters clamped", b.jobsDone == 0 && b.jobsFailed == 0 && b.reputation == 0, true);
            Eq("bad slots trimmed to catalog", b.vehicles.Count, 3);
            Check("broken save cannot lock out Daisy", b.vehicles[0].owned);
            Eq("bad index falls back to an owned slot", b.vehicleIndex, 0);
            Check("bad car condition reset to starter values", b.car.condition.Length == 4 && b.car.condition[0] == 0.35f && b.car.condition[1] == 0.55f && b.car.condition[2] == 0.40f && b.car.condition[3] == 0.30f);
            Check("bad condition values clamped", new Func<bool>(() => { var t = new CarState { condition = new float[] { 5f, -2f, 0.5f, 1.5f } }; var raw = new SaveData { vehicleIndex = 0, vehicles = new List<VehicleSlot> { new VehicleSlot { id = "daisy", owned = true, state = t } } }; var n = SaveSystem.Normalize(raw); return n.vehicles[0].state.condition[0] == 1f && n.vehicles[0].state.condition[1] == 0f && n.vehicles[0].state.condition[2] == 0.5f && n.vehicles[0].state.condition[3] == 1f; })());
            Check("bad upgrades clamped", b.car.engineLevel == 3 && b.car.tireLevel == 0 && b.car.suspensionLevel == 3);
            Eq("bad paint clamped to Daisy range", b.car.paintIndex, 5);
            Check("null state replaced", b.vehicles[2].state != null && b.vehicles[2].state.condition.Length == 4);
            Eq("null state paint clamped", b.vehicles[2].state.paintIndex, 0);
            Eq("bruno paint clamped", b.vehicles[1].state.paintIndex, 4);
            Check("bad car position moved to bay", b.carX == GameBalance.BayPosition.x && b.carZ == GameBalance.BayPosition.z && b.carYaw == GameBalance.BayYaw);
            Check("bad player position moved to start", b.playerX == GameBalance.PlayerStart.x && b.playerZ == GameBalance.PlayerStart.z && b.playerYaw == 0f);
            Eq("bad job template clamped", b.job.templateIndex, JobCatalog.Templates.Length - 1);
            Eq("bad job stage clamped", b.job.stage, 1);
            Eq("bad job time clamped", b.job.timeLeft, 0f);
            Check("Data.car points at active slot after repair", ReferenceEquals(b.car, b.vehicles[b.vehicleIndex].state));
        }

        // Unowned active vehicle falls back to Daisy; owned active vehicle stays.
        string idx = @"{
          ""version"": 2, ""money"": 100,
          ""vehicleIndex"": 2,
          ""vehicles"": [
            { ""id"": ""daisy"", ""owned"": true, ""state"": { ""condition"": [1,1,1,1], ""paintIndex"": 0 } },
            { ""id"": ""bruno"", ""owned"": true, ""state"": { ""condition"": [1,1,1,1], ""paintIndex"": 2 } },
            { ""id"": ""wasp"", ""owned"": false, ""state"": { ""condition"": [1,1,1,1], ""paintIndex"": 1 } }
          ]
        }";
        File.WriteAllText(SaveSystem.SavePath, idx);
        SaveData u = SaveSystem.Load();
        Eq("active unowned vehicle falls back to Daisy", u.vehicleIndex, 0);
        File.WriteAllText(SaveSystem.SavePath, idx.Replace("\"vehicleIndex\": 2", "\"vehicleIndex\": 1"));
        SaveData u2 = SaveSystem.Load();
        Check("active owned vehicle is kept", u2.vehicleIndex == 1 && u2.car.paintIndex == 2 && ReferenceEquals(u2.car, u2.vehicles[1].state));

        // Save with null data must not throw or write a file.
        ResetSaveFolder();
        Check("Save(null) returns false", SaveSystem.Save(null) == false);
        Check("Save(null) writes no file", !SaveSystem.HasSave);
        Eq("Load with no file returns null", SaveSystem.Load(), null);

        // Broken save folder: the save path is a folder, so writing fails and Save returns false.
        Directory.CreateDirectory(SaveSystem.SavePath);
        SaveData w = SaveData.CreateNew();
        bool saved = SaveSystem.Save(w);
        Check("save failure returns false", saved == false);
        Check("save failure leaves no temp file", !File.Exists(SaveSystem.SavePath + ".tmp"));
        Directory.Delete(SaveSystem.SavePath, true);

        // ---------- Economy per vehicle ----------
        var full = new CarState { condition = new float[] { 1f, 1f, 1f, 1f } };
        foreach (VehicleSpec s in VehicleCatalog.All)
        {
            Check(s.id + ": full condition repair costs 0", GameBalance.RepairAllCost(s, full) == 0);
            Check(s.id + ": repair cost is positive when damaged", GameBalance.RepairAllCost(s, new CarState()) > 0);
            var u0 = new CarState { condition = new float[] { 1f, 1f, 1f, 1f } };
            int up0 = GameBalance.UpgradeCost(s, u0, GameBalance.UpgradeEngine);
            GameBalance.SetUpgradeLevel(u0, GameBalance.UpgradeEngine, 3);
            Check(s.id + ": upgrade cost rises and stops at level 3", up0 > 0 && GameBalance.UpgradeCost(s, u0, GameBalance.UpgradeEngine) == -1);
            float sp0 = GameBalance.MaxSpeed(s, u0), tq0 = GameBalance.EngineTorque(s, u0);
            var low = new CarState { condition = new float[] { 0.35f, 0.55f, 0.40f, 0.30f } };
            Check(s.id + ": bad engine lowers speed and torque", GameBalance.MaxSpeed(s, low) < sp0 && GameBalance.EngineTorque(s, low) < tq0);
            Check(s.id + ": spring and damper are positive", GameBalance.Spring(s, low) > 0f && GameBalance.Damper(s, low) > 0f);
            Check(s.id + ": wheel radius grows with tire level", GameBalance.WheelRadius(s, low) <= s.wheelRadius + 0.012f * 3 + 0.0001f && GameBalance.WheelRadius(s, low) >= s.wheelRadius);
        }
        var dmg = new CarState { condition = new float[] { 0.35f, 0.55f, 0.40f, 0.30f } };
        int daisyAll = GameBalance.RepairAllCost(VehicleCatalog.Daisy, dmg);
        int brunoAll = GameBalance.RepairAllCost(VehicleCatalog.Bruno, dmg);
        int waspAll = GameBalance.RepairAllCost(VehicleCatalog.Wasp, dmg);
        Check("bruno repair is $328 from starter damage (per-part rounding)", brunoAll == 328);
        Check("wasp repair is cheaper than daisy", waspAll < daisyAll);
        Console.WriteLine("      repair-all from starter damage: Daisy $" + daisyAll + ", Bruno $" + brunoAll + ", Wasp $" + waspAll);
        Console.WriteLine("      starter money is $300; Wasp costs $420, Bruno costs $650.");
        Console.WriteLine("      full repair, stock upgrades: Daisy " + GameBalance.MaxSpeed(VehicleCatalog.Daisy, full).ToString("F1") + " m/s, " +
                          "Bruno " + GameBalance.MaxSpeed(VehicleCatalog.Bruno, full).ToString("F1") + " m/s, " +
                          "Wasp " + GameBalance.MaxSpeed(VehicleCatalog.Wasp, full).ToString("F1") + " m/s");
        Check("speed order: Wasp > Daisy > Bruno", GameBalance.MaxSpeed(VehicleCatalog.Wasp, full) > GameBalance.MaxSpeed(VehicleCatalog.Daisy, full) &&
                                                   GameBalance.MaxSpeed(VehicleCatalog.Daisy, full) > GameBalance.MaxSpeed(VehicleCatalog.Bruno, full));
        Check("overall condition of starter car", Math.Abs(GameBalance.OverallCondition(dmg) - 0.4f) < 0.0001f);

        // ---------- Job offers ----------
        var seen = new HashSet<int>();
        bool slotOk = true;
        for (int done = 0; done < JobCatalog.Templates.Length * 2; done++)
        {
            for (int slot = 0; slot < JobCatalog.OfferCount; slot++)
            {
                int oi = JobCatalog.OfferIndex(done, slot);
                if (oi < 0 || oi >= JobCatalog.Templates.Length) { slotOk = false; }
                seen.Add(oi);
                if (JobCatalog.OfferIndex(done, slot) != JobCatalog.OfferIndex(done, slot)) { slotOk = false; }
            }
            if (JobCatalog.OfferIndex(done, 0) == JobCatalog.OfferIndex(done, 1) || JobCatalog.OfferIndex(done, 1) == JobCatalog.OfferIndex(done, 2))
            {
                slotOk = false;
            }
        }
        Check("job offers stay in range and differ per slot", slotOk);
        Eq("job offers reach every template", seen.Count, JobCatalog.Templates.Length);
        Check("job pay and time limits are positive", Array.TrueForAll(JobCatalog.Templates, t => t.pay > 0 && t.timeLimit > 0f));

        // ---------- Formatting ----------
        Eq("FormatMoney", GameBalance.FormatMoney(1234.9f), "$1234");
        Eq("FormatMoney negative", GameBalance.FormatMoney(-5f), "$0");
        Eq("FormatTime 61", GameBalance.FormatTime(61f), "1:01");
        Eq("FormatClock wraps", GameBalance.FormatClock(25.5f, 2), "Day 2  \u00B7  01:30");

        Console.WriteLine();
        Console.WriteLine("Passed: " + passed + ", failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
