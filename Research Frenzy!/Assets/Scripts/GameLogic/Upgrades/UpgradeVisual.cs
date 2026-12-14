using UnityEngine;

namespace GameLogic.Upgrades
{
    /// <summary>
    /// Shows things in the lab once an upgrade is bought, e.g. Flyer.png after Advertisements,
    /// UpgradedWaitingArea.png after the Couch. Put it on an object in the Research_Lab scene that is ALWAYS active
    /// (an empty "Upgrade Visuals" object is easiest), NOT on the sprite it hides, or it would switch itself off.
    /// </summary>
    /// <remarks>
    /// It listens to UpgradeController.UpgradesChanged, which fires when something is bought in the shop, when a save
    /// is loaded, when a new game clears the upgrades, and when a failed day is rolled back. So the sprite is always
    /// right without anything else having to call it. One component per upgrade (add two for Flyer + Couch).
    /// </remarks>
    public class UpgradeVisual : MonoBehaviour
    {
        [Tooltip("The upgrade asset (Resources/Upgrades), e.g. Advertisements or Couch Upgrade.")]
        [SerializeField] private UpgradeDefinition upgrade;

        [Tooltip("Show the objects below from this level on. 1 = as soon as the first level is bought.")]
        [SerializeField, Min(1)] private int minimumLevel = 1;

        [Tooltip("Turned ON once the upgrade is owned (e.g. the Flyer sprite, the upgraded waiting area).")]
        [SerializeField] private GameObject[] showWhenOwned = new GameObject[0];

        [Tooltip("Turned OFF once the upgrade is owned (e.g. the old waiting area the new one replaces). Optional.")]
        [SerializeField] private GameObject[] hideWhenOwned = new GameObject[0];

        private UpgradeController upgrades;

        private void Start()
        {
            // the UpgradeController is on the Lab Systems object in this same scene
            upgrades = FindAnyObjectByType<UpgradeController>();
            if (upgrades == null)
                Debug.LogWarning($"UpgradeVisual ({name}): no UpgradeController in the scene, so this never changes.");
            else
                upgrades.UpgradesChanged += Apply;

            if (upgrade == null)
                Debug.LogWarning($"UpgradeVisual ({name}): no Upgrade asset set in the Inspector.");

            Apply();   // the right look from the first frame (nothing owned yet in a new game)
        }

        private void OnDestroy()
        {
            if (upgrades != null) upgrades.UpgradesChanged -= Apply;
        }

        /// <summary>True when the player owns at least Minimum Level of the upgrade.</summary>
        public bool IsOwned => upgrades != null && upgrade != null && upgrades.GetLevel(upgrade) >= minimumLevel;

        private void Apply()
        {
            bool owned = IsOwned;
            foreach (GameObject go in showWhenOwned)
                if (go != null) go.SetActive(owned);
            foreach (GameObject go in hideWhenOwned)
                if (go != null) go.SetActive(!owned);
        }
    }
}
