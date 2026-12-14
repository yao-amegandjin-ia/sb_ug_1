using Bootstrap;
using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. bottom bar: codex, manage firm, studies, money, day, timer.
    /// adding this script also adds the other UI scripts it needs (RequireComponent).
    /// the HUD keeps no counts of its own. best / good / wrong are read from FirmController.Today (the one record of the
    /// day), and ongoing from FirmController.Research.ActiveCount. The events only say WHEN to re-read them.
    /// the day timer lives in FirmController.Clock. the HUD only shows it: Update reads Clock.TimeLeft.
    /// the labels are looked up in Bind (called by GameUIPanel when the PanelRenderer has built the UI),
    /// the FirmController is handed in by UIInitializer.SendFirm. either one can come first.
    /// </summary>
    [RequireComponent(typeof(GameUIPanel), typeof(StartScreen), typeof(DaySummary))]
    [RequireComponent(typeof(CodexPanel), typeof(ManageFirmPanel), typeof(SoundPanel))]
    public class HUD : GameUIPart
    {
        /// <summary>
        /// read straight from DataManager, so there is only one money value. DaySummary and ManageFirmPanel still use hud.money
        /// </summary>
        public int money => dataManager != null ? dataManager.PlayerData.CurrentMoney : 0;
        /// <summary>
        /// read from FirmController, which owns the day. ManageFirmPanel still uses hud.day / hud.totalDays
        /// </summary>
        public int day => firmRules != null ? firmRules.CurrentDay : 1;
        /// <summary>Days in a full game.</summary>
        public int totalDays => firmRules != null ? firmRules.TotalDays : 7;

        /// <summary>
        /// today's studies, read from FirmController.Today. ManageFirmPanel shows these too.
        /// wrong counts a wrong methodology and turning away a request that could be researched (like the day summary)
        /// </summary>
        public int best => Today != null ? Today.Best : 0;
        /// <summary>Good matches today.</summary>
        public int good => Today != null ? Today.Good : 0;
        /// <summary>Wrong matches and wrong rejections today.</summary>
        public int wrong => Today != null ? Today.Wrong + Today.WrongRejects : 0;
        /// <summary>
        /// clients with a researcher right now, or waiting to be collected
        /// </summary>
        public int ongoing => firmRules != null && firmRules.Research != null ? firmRules.Research.ActiveCount : 0;

        DayResult Today => firmRules != null ? firmRules.Today : null;

        private DataManager dataManager;

        string shownTime;   // what the timer label says, so it's only rewritten when it changes

        Label moneyText, dayText, timerText;
        Label bestText, partialText, wrongText, ongoingText;
        CodexPanel codex;
        FirmController firmRules;   // game rules, in the Research_Lab scene. not the ManageFirmPanel below
        private ManageFirmPanel firm;

        void Awake()
        {
            codex = GetComponent<CodexPanel>();
            firm = GetComponent<ManageFirmPanel>();
        }

        /// <inheritdoc/>
        protected override void OnBind(VisualElement root)
        {
            moneyText = Find<Label>("money-text");
            dayText = Find<Label>("day-text");
            timerText = Find<Label>("timer-text");
            bestText = Find<Label>("best-count");
            partialText = Find<Label>("partial-count");
            wrongText = Find<Label>("wrong-count");
            ongoingText = Find<Label>("ongoing-count");

            HookButton("codex-button", ToggleCodex);
            HookButton("manage-button", ToggleFirm);
            HookButton("sound-button", ToggleSound);
            HookButton("settings-button", () => GetComponent<TimerOptionsPanel>()?.Toggle("hud"));
            HookButton("help-button", () => GetComponent<HelpPanel>()?.Open());

            Refresh();
        }

        // FirmController counts the time down. this just shows it.
        // reading a property every frame is cheap, an event every frame would be noisier for no gain
        void Update()
        {
            ShowTime();
        }

        void ShowTime()
        {
            if (timerText == null) return;
            DayClock clock = firmRules != null ? firmRules.Clock : null;
            string text;
            if (clock != null && clock.IsClosing) text = "CLOSING";
            else if (!TimerSettings.TimersRun) text = "NO LIMIT";
            else text = SummaryUI.FormatTime(Mathf.CeilToInt(clock != null ? clock.TimeLeft : 0f));   // up: 0:00 only at the very end

            if (text == shownTime) return;   // same text as last frame
            shownTime = text;
            timerText.text = text;
        }

        /// <summary>Called by UIInitializer with the game systems.</summary>
        public void Initialize(GameSystems systems)
        {
            dataManager = systems.DataManager;
        }

        /// <summary>Called once the lab scene is up. Also connects the DaySummary.</summary>
        public void Initialize(FirmController firm)
        {
            Connect(firm);
            GetComponent<DaySummary>().Initialize(firm);   // the day summary needs the same FirmController
        }

        // listens to the firm's events. safe to call twice: it lets go of the old firm first, so nothing is counted double
        void Connect(FirmController firm)
        {
            if (firm == firmRules && firm != null) return;
            Disconnect();
            firmRules = firm;
            if (firmRules == null) return;

            firmRules.MoneyController.MoneyChanged += OnMoneyChanged;
            firmRules.ClientResolved += OnClientResolved;
            firmRules.Research.ResearchStarted += OnResearchStarted;
            firmRules.DayStarted += OnDayChanged;
            firmRules.DayEnded += OnDayChanged;
            firmRules.DayFailed += OnDayFailed;
            Refresh();
        }

        void Disconnect()
        {
            if (firmRules == null) return;
            firmRules.MoneyController.MoneyChanged -= OnMoneyChanged;
            firmRules.ClientResolved -= OnClientResolved;
            firmRules.Research.ResearchStarted -= OnResearchStarted;
            firmRules.DayStarted -= OnDayChanged;
            firmRules.DayEnded -= OnDayChanged;
            firmRules.DayFailed -= OnDayFailed;
            firmRules = null;
        }

        // a new day (Today is a fresh DayResult, so the counts go back to 0), or the day ended
        // (the timer label shows 0:00 straight away, even if this frame's Update already ran)
        void OnDayChanged(int day)
        {
            Refresh();
        }

        void OnDayFailed(DayResult result)
        {
            Refresh();
        }

        void OnDestroy()
        {
            Disconnect();
        }

        // the MoneyController already changed the money (a study, the quiz, an upgrade or a hire), this just updates the label
        void OnMoneyChanged(int change)
        {
            Refresh();
        }

        // a client finished (matched, turned away or lost). It's already in Today, so this just re-reads the counts
        void OnClientResolved(ClientResult result)
        {
            Refresh();
        }

        // MATCH was pressed: one more ongoing study
        void OnResearchStarted(ResearchSession session)
        {
            Refresh();
        }

        void ToggleCodex()
        {
            if (codex.IsOpen)
            {
                codex.Close();
            }
            else
            {
                firm.Close(); // both use the left side, only one at a time
                codex.Open();
            }
        }

        // the volume sliders. SoundPanel has to be on this GameUI object too (HUD asks for it with RequireComponent,
        // but Unity only adds that automatically when the HUD itself is added)
        void ToggleSound()
        {
            SoundPanel sound = GetComponent<SoundPanel>();
            if (sound) sound.Toggle();
            else Debug.LogWarning("HUD: add the SoundPanel component to the GameUI object for the SOUND button.");
        }

        void ToggleFirm()
        {
            if (firm.IsOpen)
            {
                firm.Close();
            }
            else
            {
                codex.Close();
                firm.Open();
            }
        }

        void Refresh()
        {
            if (moneyText == null) return;   // the UI hasn't loaded yet
            moneyText.text = SummaryUI.Money(money);
            dayText.text = day + "/" + totalDays;
            shownTime = null;   // force the timer label to be rewritten
            ShowTime();
            bestText.text = best.ToString();
            partialText.text = good.ToString();
            wrongText.text = wrong.ToString();
            ongoingText.text = ongoing.ToString();
        }
    }
}
