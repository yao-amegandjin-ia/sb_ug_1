using System;
using System.Collections.Generic;
using Bootstrap;
using GameLogic.Controllers;
using UnityEngine;

namespace GameLogic.Upgrades
{
    /// <summary>
    /// UpgradeController has the rules for buying upgrades and their effects.
    /// Same object as FirmController.
    /// Knows the upgrade assets in the list. How many levels the player has for each is kept in the save data
    /// (PlayerData.OwnedUpgrades, through the DataManager), so there is only one copy of it.
    /// The scripts that have the effect call here, so this doesn't change when new upgrade assets are added.
    /// </summary>
    /// <remarks>
    /// UpgradeController - the rules for buying upgrades and the bonuses they give.
    /// goes on the same GameObject as FirmController (Lab Systems, in the Research_Lab scene).
    /// it knows the upgrade assets in its list. The levels the player owns are kept in the save data (DataManager).
    /// the scripts that use a bonus ask for it (HUD for day time, ClientGenerator for patience, ...),
    /// so this script never has to change when a new upgrade asset is added.
    /// </remarks>
    public class UpgradeController : MonoBehaviour
    {
        [Tooltip("Every upgrade in the shop, in the order the cards appear. Drag the Upgrade assets in here.")]
        [SerializeField] private List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();

        /// <summary>An upgrade was bought. Gives the upgrade and its new level.</summary>
        public event Action<UpgradeDefinition, int> UpgradePurchased;

        /// <summary>Any level changed (bought, new game, continue, Restart Day). Listen to this to re-read a bonus.</summary>
        public event Action UpgradesChanged;

        private MoneyController _moneyController;   // FirmController's, handed in by Initialize. Buying goes through it like every other payment
        private DataManager dataManager;

        /// <summary>Every upgrade in the shop.</summary>
        public IReadOnlyList<UpgradeDefinition> All => upgrades;

        private void Awake()
        {
            CheckList();
        }

        /// <summary>FirmController.InitializeScene calls this, with the save data and its MoneyController.</summary>
        public void Initialize(GameSystems systems, MoneyController moneyController)
        {
            dataManager = systems.DataManager;
            this._moneyController = moneyController;
        }

        // --- levels and prices ---

        /// <summary>The level owned, read from the save data. 0 if it isn't owned (or the game hasn't loaded yet).</summary>
        public int GetLevel(UpgradeDefinition upgrade)
        {
            if (upgrade == null || dataManager == null) return 0;
            int level = dataManager.PlayerData.OwnedUpgrades.GetValueOrDefault(upgrade.Id, 0);
            return Mathf.Clamp(level, 0, upgrade.MaxLevel);   // a save from before a MaxLevel change can't go over it
        }

        /// <summary>True if the upgrade is at its max level.</summary>
        public bool IsMaxed(UpgradeDefinition upgrade)
        {
            return upgrade != null && GetLevel(upgrade) >= upgrade.MaxLevel;
        }

        /// <summary>Price of the next level, or 0 if it's maxed.</summary>
        public int GetNextCost(UpgradeDefinition upgrade)
        {
            if (upgrade == null || IsMaxed(upgrade)) return 0;
            return upgrade.CostForNextLevel(GetLevel(upgrade));
        }

        /// <summary>True if the next level can be bought right now (not maxed and the player has the money).</summary>
        public bool CanBuy(UpgradeDefinition upgrade)
        {
            if (upgrade == null || _moneyController == null || IsMaxed(upgrade)) return false;
            return _moneyController.CanAfford(GetNextCost(upgrade));
        }

        /// <summary>BUY. Takes the money and adds one level.</summary>
        /// <returns>False if it's maxed or the player can't afford it.</returns>
        public bool TryBuy(UpgradeDefinition upgrade)
        {
            if (!CanBuy(upgrade)) return false;

            int cost = GetNextCost(upgrade);
            if (!_moneyController.TrySpend(cost)) return false;   // fires MoneyChanged, so the HUD and shop update

            int newLevel = GetLevel(upgrade) + 1;
            dataManager.SetUpgradeLevel(upgrade.Id, newLevel);
            Debug.Log($"Bought {upgrade.DisplayName} level {newLevel}/{upgrade.MaxLevel} for ${cost} (${_moneyController.Money} left)");

            UpgradePurchased?.Invoke(upgrade, newLevel);
            UpgradesChanged?.Invoke();
            return true;
        }

        // --- bonuses ---

        /// <summary>
        /// Everything owned that has this effect, added up. Works for any effect, including ones added later.
        /// e.g. Clock at level 2 with 5 per level: Total(DayLengthSeconds) = 10.
        /// </summary>
        public float Total(UpgradeEffect effect)
        {
            float total = 0f;
            foreach (UpgradeDefinition upgrade in upgrades)
            {
                if (upgrade != null && upgrade.Effect == effect)
                    total += upgrade.AmountAt(GetLevel(upgrade));
            }
            return total;
        }

        /// <summary>
        /// shortcuts for the four effects that exist now, so callers don't have to round
        /// </summary>
        public float ExtraDaySeconds => Total(UpgradeEffect.DayLengthUpgrade);
        /// <summary>Extra clients per day from upgrades.</summary>
        public int ExtraDailyClients => Mathf.RoundToInt(Total(UpgradeEffect.DailyClientsUpgrade));
        /// <summary>Extra waiting room seats from upgrades.</summary>
        public int ExtraWaitingSeats => Mathf.RoundToInt(Total(UpgradeEffect.WaitingRoomSeatsUpgrade));
        /// <summary>Extra seconds of client patience from upgrades.</summary>
        public float ExtraPatienceSeconds => Total(UpgradeEffect.PatienceUpgrade);

        // --- after the save data changes ---

        /// <summary>
        /// Call after the levels in the save data were replaced all at once (new game, continue, Restart Day),
        /// so everything that shows or uses a bonus re-reads it. Also warns about saved ids that match no asset.
        /// </summary>
        public void Refresh()
        {
            if (dataManager != null)
            {
                foreach (string id in dataManager.PlayerData.OwnedUpgrades.Keys)
                    if (FindDefinition(id) == null)
                        Debug.LogWarning($"UpgradeController: save has upgrade '{id}', but no asset in the list has that id. Ignored.");
            }
            UpgradesChanged?.Invoke();
        }

        private UpgradeDefinition FindDefinition(string id)
        {
            return upgrades.Find(u => u != null && u.Id == id);
        }

        // two assets with the same id would share one level, so warn about it early
        private void CheckList()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (UpgradeDefinition upgrade in upgrades)
            {
                if (upgrade == null) { Debug.LogWarning("UpgradeController: there's an empty slot in the Upgrades list."); continue; }
                if (!ids.Add(upgrade.Id))
                    Debug.LogWarning($"UpgradeController: more than one upgrade has the id '{upgrade.Id}'. Give each asset its own id.");
            }
            if (upgrades.Count == 0)
                Debug.LogWarning("UpgradeController: the Upgrades list is empty, so the shop will have nothing to sell.");
        }
    }
}
