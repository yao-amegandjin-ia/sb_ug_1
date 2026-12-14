using System.Collections.Generic;
using GameDataObjects;
using GameLogic;
using GameLogic.Controllers;
using GameLogic.Upgrades;
using Researchers;
using UnityEngine;
using UnityEngine.UIElements;
using Bootstrap;

namespace UI.HUDScreens
{
    /// <summary>
    /// Left side panel with the firm's current state:
    /// hired researchers, upgrades, and stats for this session. it rebuilds every time it opens.
    /// upgrades come from the UpgradeController (buying them is in the shop screen, this only shows them).
    /// </summary>
    public class ManageFirmPanel : GamePanel
    {
        VisualElement researcherList;
        VisualElement upgradeList;
        VisualElement statsGrid;
        HUD hud;
        StartScreen startScreen;
        private DataManager dataManager;
        private UpgradeController upgrades;   // from the FirmController, handed in by UIInitializer.SendFirm

        void Awake()
        {
            hud = GetComponent<HUD>();
            startScreen = GetComponent<StartScreen>();
        }

        /// <summary>Called by UIInitializer with the DataManager.</summary>
        public void Initialize(DataManager dataManager)
        {
            this.dataManager = dataManager;
        }

        /// <summary>UIInitializer.SendFirm calls this once the lab scene is up.</summary>
        public void Initialize(FirmController firm)
        {
            upgrades = firm != null ? firm.Upgrades : null;
        }

        /// <inheritdoc/>
        protected override string PanelName => "manage-firm";

        /// <summary>Shows the panel.</summary>
        public void Open() => Show();

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            researcherList = Find<VisualElement>("firm-researchers");
            upgradeList = Find<VisualElement>("firm-upgrades");
            statsGrid = Find<VisualElement>("firm-stats");
            HookButton("firm-close", Close);
        }

        /// <summary>
        /// it rebuilds every time it opens, so it's never out of date
        /// </summary>
        protected override void OnShown()
        {
            RefreshResearchers();
            RefreshUpgrades();
            RefreshStats();
        }

        void RefreshResearchers()
        {
            if (researcherList == null) return;
            researcherList.Clear();
            int count = 0;

            if (dataManager != null)
            {
                foreach (ResearcherData r in dataManager.Researchers)
                {
                    if (!r.IsPurchased) continue;
                    string xp = r.IsMaxLevel ? "XP " + r.Experience + " (MAX)" : "XP " + r.Experience + "/" + r.NextLevelExperience;
                    string detail = "Level " + r.Level + "  ·  " + xp + "  ·  Cubicle " + r.Position +
                                    "  ·  Speed " + r.Speed + "  ·  Quality " + r.Quality;
                    if (r.CurrentState == ResearcherState.Busy)
                        detail += "  ·  busy";
                    AddResearcherCard(r.Name, detail, r.KnownMethodologyIds, r.UnlockedMethodCount);
                    count++;
                }
            }

            // nobody is hired through the generator yet, so show the starter from the start screen
            if (count == 0)
            {
                AddResearcherCard(startScreen.GetStarterName(), "Starting researcher", new int[] { startScreen.GetStarterMethod() });
            }
        }

        void AddResearcherCard(string name, string detail, IEnumerable<int> methods, int unlocked = int.MaxValue)
        {
            VisualElement card = new VisualElement();
            card.AddToClassList("firm-card");

            Label nameLabel = SummaryUI.Text(name, "firm-name");
            Label detailLabel = SummaryUI.Text(detail, "firm-detail");

            VisualElement badges = new VisualElement();
            badges.AddToClassList("badge-row");
            int index = 0;
            foreach (int id in methods)
            {
                Label badge = SummaryUI.Text(id.ToString(), "method-badge");
                badge.tooltip = MethodLibrary.GetName(id);
                if (index >= unlocked)
                {
                    badge.AddToClassList("locked");
                    badge.style.opacity = 0.35f;   // so it reads as locked without any USS
                    badge.tooltip += " (unlocks at level " + (index + 1) + ")";
                }
                badges.Add(badge);
                index++;
            }

            card.Add(nameLabel);
            card.Add(detailLabel);
            card.Add(badges);
            researcherList.Add(card);
        }

        void RefreshUpgrades()
        {
            if (upgradeList == null) return;
            upgradeList.Clear();

            if (upgrades == null) return;

            foreach (UpgradeDefinition upgrade in upgrades.All)
            {
                if (upgrade == null) continue;
                int level = upgrades.GetLevel(upgrade);

                VisualElement card = new VisualElement();
                card.AddToClassList("firm-card");

                string levelText = level == 0 ? "Not bought yet" : "Level " + level + "/" + upgrade.MaxLevel;
                card.Add(SummaryUI.Text(upgrade.DisplayName + "  (" + levelText + ")", "firm-name"));
                card.Add(SummaryUI.Text(upgrade.Description, "firm-detail"));
                upgradeList.Add(card);
            }
        }

        void RefreshStats()
        {
            if (statsGrid == null) return;
            statsGrid.Clear();
            AddStat("DAY", hud.day + "/" + hud.totalDays);
            AddStat("MONEY", SummaryUI.Money(hud.money));
            AddStat("ONGOING", hud.ongoing.ToString());
            // today, from FirmController.Today (the same numbers as the HUD and the day summary)
            AddStat("BEST TODAY", hud.best.ToString());
            AddStat("GOOD TODAY", hud.good.ToString());
            AddStat("WRONG TODAY", hud.wrong.ToString());
            // the whole game, from the save data, so they're right after CONTINUE too
            if (dataManager != null)
            {
                AddStat("RIGHT (GAME)", dataManager.PlayerData.RequestsCorrect.ToString());
                AddStat("WRONG (GAME)", dataManager.PlayerData.RequestsIncorrect.ToString());
            }
        }

        void AddStat(string label, string value)
        {
            VisualElement stat = new VisualElement();
            stat.AddToClassList("stat");
            stat.Add(SummaryUI.Text(label, "stat-label"));
            stat.Add(SummaryUI.Text(value, "stat-value"));
            statsGrid.Add(stat);
        }
    }
}
