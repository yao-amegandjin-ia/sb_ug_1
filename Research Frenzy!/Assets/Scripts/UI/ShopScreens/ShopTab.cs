using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;
using GameLogic.Upgrades;

namespace UI
{
    /// <summary>
    /// Base class for one tab of the shop screen (Upgrades, Hire, ...).
    /// put tab components on the same GameObject as the ShopScreen. the shop makes one tab button per component,
    /// in the order they're listed in the Inspector, and opens on the first one.
    /// to add a new tab later: make a class that extends ShopTab, write Fill(), and add it to the ShopUI object.
    /// </summary>
    [RequireComponent(typeof(ShopScreen))]
    public abstract class ShopTab : MonoBehaviour
    {
        [Tooltip("Text on this tab's button.")]
        [SerializeField] private string tabTitle = "TAB";

        private ShopScreen shop;
        private FirmController firm;

        /// <summary>Tab name shown in the shop.</summary>
        public string Title => tabTitle;

        /// <summary>
        /// Add this tab's cards to the list. The list is already empty. Runs when the tab is picked
        /// and again after every Refresh(), so just build from the current game state each time.
        /// </summary>
        public abstract void Fill(VisualElement list);

        /// <summary>Call after something was bought or hired. Rebuilds the tab and keeps the scroll position.</summary>
        protected void Refresh()
        {
            if (shop == null) shop = GetComponent<ShopScreen>();
            shop.Refresh();
        }

        /// <summary>Hands the game rules to this tab. ShopScreen.Initialize(firm) calls this for every tab.</summary>
        public void Connect(FirmController firmController)
        {
            firm = firmController;
        }

        /// <summary>
        /// the game rules (on Lab Systems in the Research_Lab scene), from Connect
        /// </summary>
        protected FirmController Firm
        {
            get
            {
                if (firm == null) Debug.LogWarning($"{GetType().Name}: no FirmController yet. ShopScreen.Initialize(firm) hands it over.");
                return firm;
            }
        }

        /// <summary>
        /// the upgrades are on the same object as the FirmController
        /// </summary>
        protected UpgradeController Upgrades => Firm != null ? Firm.Upgrades : null;

        // --- helpers for filling in cards ---

        /// <summary>Sets the text of a label inside a card.</summary>
        protected static void SetText(VisualElement card, string elementName, string text)
        {
            TextElement element = card.Q<TextElement>(elementName);
            if (element != null) element.text = text;
        }

        /// <summary>
        /// the grey message shown when a tab has nothing in it
        /// </summary>
        protected static void AddEmptyMessage(VisualElement list, string text)
        {
            Label label = new Label(text);
            label.AddToClassList("shop-empty");
            list.Add(label);
        }
    }
}
