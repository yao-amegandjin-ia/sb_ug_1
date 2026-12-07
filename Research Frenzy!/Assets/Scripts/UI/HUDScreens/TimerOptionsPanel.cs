// TimerOptionsPanel - goes on the GameUI object. Its elements are in GameUI.uxml ("timer-options").
// The accessibility choice for the time limits: STANDARD, EXTENDED TIME or NO TIME LIMIT (TimerSettings).
// Opened from the start screen's TIMER OPTIONS button and from the HUD's SETTINGS button.
// The game is paused while it's open (Time.timeScale = 0), so reading the options never costs the player time.
// The option names and descriptions are on the Inspector.

using DataLogging;
using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    public class TimerOptionsPanel : MonoBehaviour, IGameUIPart
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "TIMER OPTIONS";
        [SerializeField] private string standardName = "STANDARD";
        [SerializeField, TextArea(2, 4)] private string standardText = "The normal time limits for client patience and the work day.";
        [SerializeField] private string extendedName = "EXTENDED TIME";
        [Tooltip("{0} = how much longer, e.g. 50%. The multiplier is on FirmController (Extended Time Multiplier).")]
        [SerializeField, TextArea(2, 4)] private string extendedText = "Clients wait {0} longer, and each day lasts {0} longer.";
        [SerializeField] private string noLimitName = "NO TIME LIMIT";
        [SerializeField, TextArea(2, 4)] private string noLimitText =
            "Clients never run out of patience and the day has no timer. The day ends once every client has been helped.";
        [SerializeField, TextArea(2, 4)] private string hint = "You can change this at any time from SETTINGS. The game is paused while this is open.";

        VisualElement panel;
        VisualElement options;
        Label titleLabel;
        Label hintLabel;
        bool open;
        string openedFrom = "hud";
        float timeScaleBefore = 1f;

        FirmController firm;   // handed in by UIInitializer.SendFirm. Only used to log whether a day was running

        public bool IsOpen => open;

        /// <summary>UIInitializer.SendFirm calls this once the lab scene is up.</summary>
        public void Initialize(FirmController firmController)
        {
            firm = firmController;
        }

        public void Bind(VisualElement root)
        {
            panel = root.Q("timer-options");
            if (panel == null)
            {
                Debug.LogWarning("TimerOptionsPanel: no element named 'timer-options' in the GameUI UXML.");
                return;
            }
            options = root.Q("timer-options-list");
            titleLabel = root.Q<Label>("timer-options-title");
            hintLabel = root.Q<Label>("timer-options-hint");
            Button close = root.Q<Button>("timer-options-close");
            if (close != null) close.clicked += Close;
            else Debug.LogWarning("TimerOptionsPanel: no Button named 'timer-options-close' in the GameUI UXML.");

            if (open) Fill();
        }

        /// <summary>Opens the panel. from is only for the data log: "start_screen" or "hud".</summary>
        public void Open(string from)
        {
            if (open) return;
            open = true;
            openedFrom = from;
            timeScaleBefore = Time.timeScale;
            Time.timeScale = 0f;   // pause the lab: timers, patience, research and walking all use Time.deltaTime
            Fill();
        }

        public void Toggle(string from)
        {
            if (open) Close();
            else Open(from);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            Time.timeScale = timeScaleBefore > 0f ? timeScaleBefore : 1f;
            if (panel != null) panel.AddToClassList("hidden");
        }

        // if the UI is unloaded while it's open, don't leave the game frozen
        void OnDisable()
        {
            if (open) Close();
        }

        void Fill()
        {
            if (panel == null) return;
            if (titleLabel != null) titleLabel.text = title;
            if (hintLabel != null) hintLabel.text = hint;

            if (options != null)
            {
                options.Clear();
                string extra = Mathf.RoundToInt((TimerSettings.MultiplierFor(TimerMode.Extended) - 1f) * 100f) + "%";
                options.Add(Option(TimerMode.Standard, standardName, standardText));
                options.Add(Option(TimerMode.Extended, extendedName, string.Format(extendedText, extra)));
                options.Add(Option(TimerMode.NoLimit, noLimitName, noLimitText));
            }
            panel.RemoveFromClassList("hidden");
        }

        // one big button per option: the name, a line saying what it does, and SELECTED on the current one
        VisualElement Option(TimerMode mode, string name, string text)
        {
            Button button = new Button(() => Pick(mode));
            button.AddToClassList("timer-option");
            if (TimerSettings.Mode == mode) button.AddToClassList("selected");

            Label n = new Label(name);
            n.AddToClassList("timer-option-name");
            Label t = new Label(text);
            t.AddToClassList("timer-option-text");
            Label tag = new Label("SELECTED");
            tag.AddToClassList("selected-tag");
            button.Add(n);
            button.Add(t);
            button.Add(tag);
            return button;
        }

        void Pick(TimerMode mode)
        {
            TimerMode old = TimerSettings.Mode;
            if (old == mode) return;
            TimerSettings.Set(mode);   // FirmController hears this and stretches today's clock
            SettingsLog.TimerModeChanged(old, mode, openedFrom, firm != null && firm.Clock.IsDayRunning);   // DATA LOG
            Fill();
        }
    }
}
