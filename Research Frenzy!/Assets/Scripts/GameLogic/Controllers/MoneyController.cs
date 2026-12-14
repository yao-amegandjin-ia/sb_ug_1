using System;
using Bootstrap;

namespace GameLogic.Controllers
{
    /// <summary>
    /// Earning and spending money, with one event for both. A plain class (not a MonoBehaviour),
    /// because it has no Inspector settings and nothing in the scene to show.
    /// </summary>
    /// <remarks>
    /// MoneyController - the ONE way money changes in the game. FirmController makes it (FirmController.MoneyController) and hands it to
    /// whoever pays or charges: studies and rejects (FirmController.FinishClient), the quiz reward, hiring and upgrades.
    /// The money itself is still kept in the save data (DataManager), this only decides how it may change and tells
    /// everyone when it did. The HUD and the shop listen to MoneyChanged to update their money labels.
    /// </remarks>
    public class MoneyController
    {
        private readonly DataManager dataManager;

        /// <summary>
        /// The money changed. Gives the change: positive when money was earned, negative when it was spent.
        /// </summary>
        public event Action<int> MoneyChanged;

        /// <summary>Built by FirmController.InitializeScene.</summary>
        public MoneyController(DataManager dataManager)
        {
            this.dataManager = dataManager ?? throw new ArgumentNullException(nameof(dataManager));
        }

        /// <summary>The money the player has right now (read from the save data, so there's only one copy).</summary>
        public int Money => dataManager.PlayerData.CurrentMoney;

        /// <summary>True if the player has at least this much.</summary>
        public bool CanAfford(int amount) => amount >= 0 && Money >= amount;

        /// <summary>Adds money. It also counts toward the total earned (the score). Does nothing for 0 or less.</summary>
        public void Earn(int amount)
        {
            if (amount <= 0) return;
            dataManager.AddMoney(amount);
            MoneyChanged?.Invoke(amount);
        }

        /// <summary>Takes money for a purchase.</summary>
        /// <returns>False (and nothing is taken) if the player doesn't have enough.</returns>
        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            if (amount == 0) return true;
            dataManager.SpendMoney(amount);
            MoneyChanged?.Invoke(-amount);
            return true;
        }
    }
}
