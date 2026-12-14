using DataLogging;
using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. Its elements are in GameUI.uxml ("timer-options").
    /// The accessibility choice for the time limits: STANDARD, EXTENDED TIME or NO TIME LIMIT (TimerSettings).
    /// Opened from the start screen's TIMER OPTIONS button and from the HUD's SETTINGS button.
    /// The game is paused while it's open (Time.timeScale = 0), so reading the options never costs the player time.
    /// The option names and descriptions are on the Inspector.
    /// </summary>
    public class TimerOptionsPanel : GamePanel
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

        VisualElement options;
        Label titleLabel;
        Label hintLabel;
        string openedFrom = "hud";

        FirmController firm;   // handed in by UIInitializer.SendFirm. Only used to log whether a day was running

        /// <inheritdoc/>
        protected override string PanelName => "timer-options";
        /// <summary>
        /// reading the options never costs the player time
        /// </summary>
        protected override bool PausesGame => true;

        /// <summary>UIInitializer.SendFirm calls this once the lab scene is up.</summary>
        public void Initialize(FirmController firmController)
        {
            firm = firmController;
        }

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            options = Find<VisualElement>("timer-options-list");
            titleLabel = Find<Label>("timer-options-title");
            hintLabel = Find<Label>("timer-options-hint");
            HookButton("timer-options-close", Close);
        }

        /// <summary>Opens the panel. from is only for the data log: "start_screen" or "hud".</summary>
        public void Open(string from)
        {
            if (IsOpen) return;
            openedFrom = from;
            Show();
        }

        /// <summary>Opens the panel, or closes it if open. from names where it was opened, for the log.</summary>
        public void Toggle(string from)
        {
            if (IsOpen) Close();
            else Open(from);
        }

        /// <summary>
        /// fills the options. Again after a pick, so SELECTED moves to the new one
        /// </summary>
        protected override void OnShown()
        {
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
        }

        // one big button per option: the name, a line saying what it does, and SELECTED on the current one
        VisualElement Option(TimerMode mode, string name, string text)
        {
            Button button = new Button(() => Pick(mode));
            button.AddToClassList("timer-option");
            if (TimerSettings.Mode == mode) button.AddToClassList("selected");

            button.Add(SummaryUI.Text(name, "timer-option-name"));
            button.Add(SummaryUI.Text(text, "timer-option-text"));
            button.Add(SummaryUI.Text("SELECTED", "selected-tag"));
            return button;
        }

        void Pick(TimerMode mode)
        {
            TimerMode old = TimerSettings.Mode;
            if (old == mode) return;
            TimerSettings.Set(mode);   // FirmController hears this and stretches today's clock
            SettingsLog.TimerModeChanged(old, mode, openedFrom, firm != null && firm.Clock.IsDayRunning);   // DATA LOG
            OnShown();
        }
    }
}
