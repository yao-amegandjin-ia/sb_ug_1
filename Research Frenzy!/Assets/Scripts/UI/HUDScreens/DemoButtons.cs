using GameLogic;
using GameLogic.Controllers;
using UI.HUDScreens;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>
    /// Goes on the GameUI object. Demo only, not part of the real game:
    /// adds temporary "Spawn Client", "Upgrades" and "Skip Day" buttons to the HUD.
    /// the lab is a different scene, so it finds the FirmController at runtime instead of through the Inspector.
    /// </summary>
    [RequireComponent(typeof(GameUIPanel))]
    public class DemoButtons : MonoBehaviour, IGameUIPart
    {
        /// <summary>
        /// called by GameUIPanel once the UI has loaded (and again if it reloads)
        /// </summary>
        public void Bind(VisualElement root)
        {
            Button button = new Button(SpawnClicked);
            button.text = "Spawn Client";
            button.style.position = Position.Absolute;
            button.style.top = 16;
            button.style.right = 16;
            root.Add(button);

            Button upgradesButton = new Button(UpgradesClicked);
            upgradesButton.text = "Upgrades";
            upgradesButton.style.position = Position.Absolute;
            upgradesButton.style.top = 52;   // just under Spawn Client
            upgradesButton.style.right = 16;
            root.Add(upgradesButton);

            // the quiz demo buttons (QuizScreen) sit at 88 and 124, so this goes under them
            Button skipButton = new Button(SkipDayClicked);
            skipButton.text = "Skip Day";
            skipButton.style.position = Position.Absolute;
            skipButton.style.top = 160;
            skipButton.style.right = 16;
            root.Add(skipButton);
        }

        // ends today the same way as DebugSkipDay's right-click menu. DebugSkipDay has to be on the Lab Systems object
        void SkipDayClicked()
        {
            DebugSkipDay skip = FindAnyObjectByType<DebugSkipDay>();
            if (skip == null)
            {
                Debug.LogWarning("DemoButtons: no DebugSkipDay found. Add it to the Lab Systems object in Research_Lab.");
                return;
            }
            skip.SkipDay();
        }

        // sends in the next client of the day. FirmController (in the Research_Lab scene) owns the day's client list
        void SpawnClicked()
        {
            FirmController firm = FindAnyObjectByType<FirmController>();
            if (firm == null)
            {
                Debug.LogWarning("DemoButtons: no FirmController found. Is the Research_Lab scene loaded?");
                return;
            }
            firm.SpawnNextClient();
        }

        void UpgradesClicked()
        {
            ShopScreen shop = FindAnyObjectByType<ShopScreen>();
            if (shop == null)
            {
                Debug.LogWarning("DemoButtons: no ShopScreen found. Is the ShopUI object under UIRoot in the UI scene?");
                return;
            }
            shop.Toggle();
        }
    }
}