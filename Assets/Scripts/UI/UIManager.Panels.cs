using UnityEngine;
using UnityEngine.UI;

namespace JunkyardGarage
{
    public sealed partial class UIManager
    {
        // ---------- Garage ----------

        private void BuildGarage()
        {
            UIFactory.Clear(garageRoot.transform);
            Image window = PrepareModal(garageRoot, new Vector2(1380f, 860f));
            RectTransform w = window.rectTransform;

            CarState car = game.Data.car;
            float money = game.Data.money;
            VehicleSpec spec = game.Spec;
            bool tuneTab = garageTab == GarageTabTune;

            UIFactory.TopLeftText(w, "GarageLabel", 56f, 28f, 500f, 22f, "GARAGE  \u00B7  BAY 01", 16, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            if (tuneTab)
            {
                UIFactory.TopLeftText(w, "GarageTitle", 56f, 50f, 460f, 60f, spec.displayName, 52, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(w, "GarageSub", 56f, 110f, 840f, 28f, spec.className + "  \u00B7  Repair, tune, and repaint.", 20, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            }
            else
            {
                UIFactory.TopLeftText(w, "GarageTitle", 56f, 50f, 460f, 60f, "Vehicles", 52, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(w, "GarageSub", 56f, 110f, 840f, 28f, "Buy a new ride or move one into Bay 01.", 20, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            }
            UIFactory.TopLeftText(w, "GarageMoney", 940f, 46f, 350f, 48f, GameBalance.FormatMoney(money), 38, Cream, TextAnchor.MiddleRight, FontStyle.Bold, false);
            UIFactory.TopLeftButton(w, "GarageCloseX", 1304f, 32f, 48f, 48f, "X", Card, Cream, () => game.ClosePanel(), 22);
            UIFactory.TopLeftButton(w, "TabTune", 560f, 54f, 150f, 46f, "Tune", tuneTab ? Accent : Card, tuneTab ? AccentText : Cream, () => SetGarageTab(GarageTabTune), 21);
            UIFactory.TopLeftButton(w, "TabVehicles", 720f, 54f, 160f, 46f, "Vehicles", tuneTab ? Card : Accent, tuneTab ? Cream : AccentText, () => SetGarageTab(GarageTabVehicles), 21);
            UIFactory.TopLeftImage(w, "GarageRule", 56f, 150f, 1268f, 2f, Divider);

            if (tuneTab)
            {
                BuildRepairCard(w, car, money);
                BuildUpgradeCard(w, car, money);
                BuildPaintCard(w, car, money, spec);
                UIFactory.TopLeftText(w, "GarageFoot", 56f, 788f, 900f, 26f, "Repairs and upgrades apply now. Paint costs $40.", 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            }
            else
            {
                BuildVehicleCards(w, money);
                UIFactory.TopLeftText(w, "GarageFoot", 56f, 748f, 940f, 26f, "Each vehicle keeps its own repairs, upgrades, and paint. A swap moves it to Bay 01.", 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            }

            UIFactory.TopLeftButton(w, "GarageBack", 1056f, 782f, 268f, 54f, "Back to the yard", Accent, AccentText, () => game.ClosePanel(), 24);
        }

        /// <summary>Switches the open garage between the Tune and Vehicles tabs.</summary>
        public void ShowGarageTab(bool vehicles)
        {
            garageTab = vehicles ? GarageTabVehicles : GarageTabTune;
            if (game != null && game.Mode == GameMode.Garage)
            {
                BuildGarage();
            }
        }

        private void SetGarageTab(int tab)
        {
            garageTab = tab;
            BuildGarage();
        }

        private void BuildVehicleCards(RectTransform w, float money)
        {
            if (game.Data.vehicles == null || game.Data.vehicles.Count < VehicleCatalog.Count)
            {
                return;
            }

            for (int i = 0; i < VehicleCatalog.Count; i++)
            {
                int index = i;
                VehicleSpec spec = VehicleCatalog.All[i];
                VehicleSlot slot = game.Data.vehicles[i];
                bool owned = slot.owned;
                bool selected = owned && i == game.Data.vehicleIndex;
                float x = 56f + i * 430f;

                Image card = UIFactory.TopLeftImage(w, "VehicleCard" + i, x, 168f, 408f, 560f, Card);
                Transform c = card.transform;
                UIFactory.TopLeftImage(c, "CardBar", 20f, 0f, 368f, 6f, selected ? Accent : CardLight);

                UIFactory.TopLeftText(c, "Name", 24f, 20f, 360f, 44f, spec.displayName, 34, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "Class", 24f, 66f, 360f, 24f, spec.className, 18, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "Tagline", 24f, 94f, 360f, 44f, spec.tagline, 17, Muted, TextAnchor.UpperLeft, FontStyle.Normal, true);

                string priceLine = owned ? (selected ? "In Bay 01" : "Owned") : GameBalance.FormatMoney(spec.price);
                UIFactory.TopLeftText(c, "Price", 24f, 144f, 360f, 38f, priceLine, 30, owned ? Good : Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);

                string[] labels = { "Top speed", "Weight", "Wheels", "Drive" };
                string[] values =
                {
                    Mathf.RoundToInt(spec.topSpeed * 3.6f) + " km/h",
                    Mathf.RoundToInt(spec.mass) + " kg",
                    spec.twoWheeler ? "2" : "4",
                    spec.twoWheeler ? "Rear wheel" : (spec.frontDrive > 0f ? "All-wheel" : "Rear-wheel")
                };
                for (int s = 0; s < labels.Length; s++)
                {
                    float y = 194f + s * 30f;
                    UIFactory.TopLeftText(c, "StatLabel" + s, 24f, y, 180f, 24f, labels[s], 17, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                    UIFactory.TopLeftText(c, "StatValue" + s, 204f, y, 180f, 24f, values[s], 17, Cream, TextAnchor.MiddleRight, FontStyle.Bold, false);
                }

                float infoY = 326f;
                if (owned)
                {
                    float condition = GameBalance.OverallCondition(slot.state);
                    UIFactory.TopLeftText(c, "CondLabel", 24f, infoY, 360f, 22f, "Condition " + Mathf.RoundToInt(condition * 100f) + "%", 17, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                    Color barColor = condition < 0.40f ? Danger : (condition < 0.75f ? Warn : Good);
                    UIFactory.TopLeftBar(c, "CondBar", 24f, infoY + 26f, 360f, 10f, condition, Panel, barColor);
                }
                else
                {
                    UIFactory.TopLeftText(c, "CondLabel", 24f, infoY, 360f, 46f, "Comes as a project: repairs needed. It keeps its own upgrades and paint.", 16, Muted, TextAnchor.UpperLeft, FontStyle.Normal, true);
                }

                int paintCount = spec.paints.Length;
                int currentPaint = owned ? Mathf.Clamp(slot.state.paintIndex, 0, paintCount - 1) : -1;
                for (int p = 0; p < paintCount; p++)
                {
                    Color holder = p == currentPaint ? Cream : CardLight;
                    Image holderImage = UIFactory.TopLeftImage(c, "PaintDot" + p, 24f + p * 42f, 390f, 34f, 34f, holder);
                    Image swatch = UIFactory.Image(holderImage.transform, "Swatch", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), spec.paints[p]);
                    swatch.raycastTarget = false;
                }

                UIFactory.TopLeftImage(c, "CardRule", 24f, 434f, 360f, 2f, Divider);
                if (!owned)
                {
                    bool canAfford = money >= spec.price;
                    if (!canAfford)
                    {
                        UIFactory.TopLeftText(c, "ShortNote", 24f, 444f, 360f, 22f, "You need " + GameBalance.FormatMoney(spec.price - money) + " more.", 16, Warn, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                    }
                    string buyLabel = "Buy  \u00B7  " + GameBalance.FormatMoney(spec.price);
                    UIFactory.TopLeftButton(c, "VehicleButton", 24f, 478f, 360f, 54f, buyLabel, canAfford ? Accent : CardLight, canAfford ? AccentText : Muted, () => game.BuyVehicle(index), 22, canAfford);
                }
                else if (selected)
                {
                    UIFactory.TopLeftButton(c, "VehicleButton", 24f, 478f, 360f, 54f, "In the bay", CardLight, Muted, () => { }, 22, false);
                }
                else
                {
                    UIFactory.TopLeftButton(c, "VehicleButton", 24f, 478f, 360f, 54f, "Move to Bay 01", Accent, AccentText, () => game.SelectVehicle(index), 22);
                }
            }
        }

        private void BuildRepairCard(RectTransform w, CarState car, float money)
        {
            Image card = UIFactory.TopLeftImage(w, "RepairCard", 56f, 168f, 620f, 560f, Card);
            Transform c = card.transform;

            UIFactory.TopLeftText(c, "RepairTitle", 24f, 18f, 320f, 24f, "REPAIR", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(c, "RepairSummary", 24f, 44f, 520f, 24f, "Overall condition " + Mathf.RoundToInt(GameBalance.OverallCondition(car) * 100f) + "%", 19, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);

            for (int i = 0; i < GameBalance.ConditionCount; i++)
            {
                int part = i;
                float condition = Mathf.Clamp01(car.condition[i]);
                int cost = GameBalance.RepairCost(game.Spec, car, i);
                float y = 78f + i * 92f;

                UIFactory.TopLeftText(c, "PartName" + i, 24f, y, 260f, 28f, GameBalance.PartNames[i], 24, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "PartStatus" + i, 24f, y + 30f, 390f, 22f, GameBalance.PartNames[i] + "  \u00B7  " + Mathf.RoundToInt(condition * 100f) + "%  \u00B7  " + GameBalance.PartNotes[i], 16, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                Color barColor = condition < 0.40f ? Danger : (condition < 0.75f ? Warn : Good);
                UIFactory.TopLeftBar(c, "PartBar" + i, 24f, y + 60f, 382f, 10f, condition, Panel, barColor);

                bool fixedPart = cost <= 0;
                bool canAfford = money >= cost;
                string label = fixedPart ? "Repaired" : "Repair " + GameBalance.FormatMoney(cost);
                Color bg = fixedPart ? CardLight : (canAfford ? Accent : CardLight);
                Color fg = fixedPart ? Muted : (canAfford ? AccentText : Muted);
                UIFactory.TopLeftButton(c, "RepairButton" + i, 430f, y + 10f, 166f, 54f, label, bg, fg, () => game.RepairPart(part), 19, !fixedPart && canAfford);
            }

            int totalCost = GameBalance.RepairAllCost(game.Spec, car);
            bool allFixed = totalCost <= 0;
            bool canAffordAll = money >= totalCost;
            string allLabel = allFixed ? "All parts are repaired" : "Repair all  \u00B7  " + GameBalance.FormatMoney(totalCost);
            Color allBg = allFixed ? CardLight : (canAffordAll ? Accent : CardLight);
            Color allFg = allFixed ? Muted : (canAffordAll ? AccentText : Muted);
            UIFactory.TopLeftButton(c, "RepairAllButton", 24f, 480f, 572f, 56f, allLabel, allBg, allFg, () => game.RepairAll(), 23, !allFixed && canAffordAll);
        }

        private void BuildUpgradeCard(RectTransform w, CarState car, float money)
        {
            Image card = UIFactory.TopLeftImage(w, "UpgradeCard", 704f, 168f, 620f, 364f, Card);
            Transform c = card.transform;

            UIFactory.TopLeftText(c, "UpgradeTitle", 24f, 18f, 320f, 24f, "UPGRADES", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);

            for (int type = 0; type < 3; type++)
            {
                int upgradeType = type;
                int level = GameBalance.GetUpgradeLevel(car, type);
                int cost = GameBalance.UpgradeCost(game.Spec, car, type);
                float y = 78f + type * 92f;

                UIFactory.TopLeftText(c, "UpgradeName" + type, 24f, y, 260f, 28f, GameBalance.UpgradeNames[type], 24, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "UpgradeNote" + type, 24f, y + 29f, 280f, 22f, GameBalance.UpgradeNotes[type], 16, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                UIFactory.TopLeftText(c, "UpgradeLevelLabel" + type, 24f, y + 54f, 60f, 20f, "LEVEL", 13, Muted, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                for (int pip = 0; pip < GameBalance.MaxUpgradeLevel; pip++)
                {
                    UIFactory.TopLeftImage(c, "Pip" + type + "_" + pip, 88f + pip * 22f, y + 57f, 15f, 15f, pip < level ? Accent : CardLight);
                }

                bool maxed = cost < 0;
                bool canAfford = !maxed && money >= cost;
                string label = maxed ? "Max level" : "Upgrade " + GameBalance.FormatMoney(cost);
                Color bg = maxed ? CardLight : (canAfford ? Accent : CardLight);
                Color fg = maxed ? Muted : (canAfford ? AccentText : Muted);
                UIFactory.TopLeftButton(c, "UpgradeButton" + type, 430f, y + 10f, 166f, 54f, label, bg, fg, () => game.UpgradePart(upgradeType), 19, canAfford);
            }
        }

        private void BuildPaintCard(RectTransform w, CarState car, float money, VehicleSpec spec)
        {
            Image card = UIFactory.TopLeftImage(w, "PaintCard", 704f, 548f, 620f, 180f, Card);
            Transform c = card.transform;

            UIFactory.TopLeftText(c, "PaintTitle", 24f, 16f, 320f, 24f, "PAINT", 17, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);

            int count = spec.paints.Length;
            for (int i = 0; i < count; i++)
            {
                int paint = i;
                bool selected = i == car.paintIndex;
                bool canBuy = money >= GameBalance.PaintCost;
                Color holder = selected ? Cream : CardLight;
                Button button = UIFactory.TopLeftButton(c, "PaintButton" + i, 26f + i * 62f, 56f, 52f, 52f, "", holder, Cream, () => game.Repaint(paint), 10, selected || canBuy);
                Image swatch = UIFactory.Image(button.transform, "Swatch", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f), spec.paints[i]);
                swatch.raycastTarget = false;
            }

            string paintName = spec.paintNames[Mathf.Clamp(car.paintIndex, 0, spec.paintNames.Length - 1)];
            UIFactory.TopLeftText(c, "PaintNote", 24f, 124f, 572f, 24f, "Current: " + paintName + "  \u00B7  Repainting costs $40.", 17, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
        }

        // ---------- Job board ----------

        private void BuildJobs()
        {
            UIFactory.Clear(jobsRoot.transform);
            Image window = PrepareModal(jobsRoot, new Vector2(1120f, 768f));
            RectTransform w = window.rectTransform;

            UIFactory.TopLeftText(w, "JobsLabel", 56f, 28f, 400f, 22f, "JOB BOARD", 16, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "JobsTitle", 56f, 48f, 520f, 56f, "Customers", 48, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(w, "JobsSub", 56f, 106f, 820f, 26f, "Pick a job. Drive to the pickup. Then drive to the drop-off.", 19, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            UIFactory.TopLeftText(w, "JobsMoney", 700f, 36f, 300f, 46f, GameBalance.FormatMoney(game.Data.money), 34, Cream, TextAnchor.MiddleRight, FontStyle.Bold, false);
            UIFactory.TopLeftButton(w, "JobsCloseX", 1044f, 28f, 48f, 48f, "X", Card, Cream, () => game.ClosePanel(), 22);
            UIFactory.TopLeftImage(w, "JobsRule", 56f, 142f, 1008f, 2f, Divider);

            if (game.Data.job.active)
            {
                BuildActiveJob(w);
            }
            else
            {
                BuildJobOffers(w);
            }

            UIFactory.TopLeftText(w, "JobsFootHint", 56f, 710f, 760f, 24f, "Close with Esc. New offers appear after each delivery.", 17, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            UIFactory.TopLeftButton(w, "JobsBack", 860f, 694f, 204f, 48f, "Back to town", Accent, AccentText, () => game.ClosePanel(), 22);
        }

        private void BuildJobOffers(RectTransform w)
        {
            for (int slot = 0; slot < JobCatalog.OfferCount; slot++)
            {
                int templateIndex = JobCatalog.OfferIndex(game.Data.jobsDone, slot);
                JobTemplate t = JobCatalog.Get(templateIndex);
                float y = 164f + slot * 170f;
                Image card = UIFactory.TopLeftImage(w, "JobCard" + slot, 56f, y, 1008f, 158f, Card);
                Transform c = card.transform;

                UIFactory.TopLeftText(c, "JobTitle", 24f, 17f, 650f, 34f, t.title, 27, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "JobCustomer", 24f, 52f, 650f, 24f, t.customer + "  \u00B7  " + t.customerPlace, 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                UIFactory.TopLeftText(c, "JobRoute", 24f, 86f, 650f, 28f, t.pickupName + "  >  " + t.dropoffName, 22, Cream, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                UIFactory.TopLeftText(c, "JobCargo", 24f, 120f, 650f, 22f, "Cargo: " + t.cargo, 17, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);

                UIFactory.TopLeftText(c, "JobPay", 724f, 15f, 126f, 42f, GameBalance.FormatMoney(t.pay), 34, Accent, TextAnchor.MiddleRight, FontStyle.Bold, false);
                UIFactory.TopLeftText(c, "JobTime", 724f, 58f, 126f, 22f, Mathf.RoundToInt(t.timeLimit) + " sec", 17, Muted, TextAnchor.MiddleRight, FontStyle.Normal, false);
                UIFactory.TopLeftButton(c, "TakeJobButton", 828f, 92f, 156f, 48f, "Take job", Accent, AccentText, () => game.AcceptJob(templateIndex), 22);
            }
        }

        private void BuildActiveJob(RectTransform w)
        {
            ActiveJobState job = game.Data.job;
            JobTemplate t = JobCatalog.Get(job.templateIndex);
            bool pickupStage = job.stage == 0;

            Image card = UIFactory.TopLeftImage(w, "ActiveJobCard", 56f, 164f, 1008f, 286f, Card);
            Transform c = card.transform;

            UIFactory.TopLeftText(c, "ActiveJobTag", 24f, 16f, 400f, 20f, "ACTIVE JOB", 15, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(c, "ActiveJobTitle", 24f, 40f, 700f, 36f, t.title, 30, Cream, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(c, "ActiveJobCustomer", 24f, 78f, 700f, 24f, t.customer + "  \u00B7  " + t.customerPlace, 18, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            UIFactory.TopLeftText(c, "ActiveJobRoute", 24f, 112f, 700f, 28f, t.pickupName + "  >  " + t.dropoffName, 22, Cream, TextAnchor.MiddleLeft, FontStyle.Normal, false);

            string stageText = pickupStage
                ? "Pick up " + t.cargo + " at " + t.pickupName + "."
                : "Deliver " + t.cargo + " to " + t.dropoffName + ".";
            UIFactory.TopLeftText(c, "ActiveJobStage", 24f, 154f, 720f, 32f, stageText, 25, Accent, TextAnchor.MiddleLeft, FontStyle.Bold, false);
            UIFactory.TopLeftText(c, "ActiveJobTime", 24f, 192f, 360f, 26f, "Time left  " + GameBalance.FormatTime(job.timeLeft), 21, Cream, TextAnchor.MiddleLeft, FontStyle.Normal, false);

            UIFactory.TopLeftText(c, "ActiveJobPay", 744f, 24f, 240f, 42f, GameBalance.FormatMoney(t.pay), 36, Accent, TextAnchor.MiddleRight, FontStyle.Bold, false);
            UIFactory.TopLeftText(c, "ActiveJobPayNote", 744f, 68f, 240f, 22f, "base pay", 16, Muted, TextAnchor.MiddleRight, FontStyle.Normal, false);
            UIFactory.TopLeftText(c, "ActiveJobCargo", 744f, 110f, 240f, 22f, "Cargo: " + t.cargo, 17, Muted, TextAnchor.MiddleRight, FontStyle.Normal, false);

            UIFactory.TopLeftButton(c, "AbandonJobButton", 24f, 220f, 204f, 48f, "Abandon job", CardLight, Danger, () => game.AbandonJob(), 21);
            UIFactory.TopLeftButton(c, "ActiveJobBack", 788f, 220f, 196f, 48f, "Back to town", Accent, AccentText, () => game.ClosePanel(), 22);

            UIFactory.TopLeftText(w, "ActiveJobHint", 56f, 468f, 1008f, 28f, "Follow the tall marker. Finish this delivery, then come back for new offers.", 20, Muted, TextAnchor.MiddleLeft, FontStyle.Normal, false);
        }
    }
}
