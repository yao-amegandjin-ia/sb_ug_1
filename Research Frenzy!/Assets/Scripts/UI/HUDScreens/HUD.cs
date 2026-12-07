// HUD - goes on the GameUI object. bottom bar: codex, manage firm, studies, money, day, timer.
// adding this script also adds the other UI scripts it needs (RequireComponent).
// the HUD keeps no counts of its own. best / good / wrong are read from FirmController.Today (the one record of the
// day), and ongoing from FirmController.ActiveResearchCount. FirmController's events only say WHEN to re-read them.
// the day timer lives in FirmController too. the HUD only shows it: Update reads FirmController.TimeLeft.
// the labels are looked up in Bind (called by GameUIPanel when the PanelRenderer has built the UI),
// the game systems are found in Start. either one can run first.

using System;
using Bootstrap;
using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    [RequireComponent(typeof(GameUIPanel), typeof(StartScreen), typeof(DaySummary))]
    [RequireComponent(typeof(CodexPanel), typeof(ManageFirmPanel))]
    public class HUD : MonoBehaviour, IGameUIPart
    {
        // read straight from DataManager, so there is only one money value. DaySummary and ManageFirmPanel still use hud.money
        public int money => dataManager != null ? dataManager.PlayerData.CurrentMoney : 0;
        // read from FirmController, which owns the day. ManageFirmPanel still uses hud.day / hud.totalDays
        public int day => firmRules != null ? firmRules.CurrentDay : 1;
        public int totalDays => firmRules != null ? firmRules.TotalDays : 7;

        // today's studies, read from FirmController.Today. ManageFirmPanel shows these too.
        // wrong counts a wrong methodology and turning away a request that could be researched (like the day summary)
        public int best => Today != null ? Today.Best : 0;
        public int good => Today != null ? Today.Good : 0;
        public int wrong => Today != null ? Today.Wrong + Today.WrongRejects : 0;
        // clients with a researcher right now, or waiting to be collected
        public int ongoing => firmRules != null ? firmRules.ActiveResearchCount : 0;

        DayResult Today => firmRules != null ? firmRules.Today : null;

        private DataManager dataManager;

        int shownSeconds = -1;   // the whole seconds on the timer label, so it's only rewritten when it changes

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

        // called by GameUIPanel once the UI has loaded (and again if it reloads)
        public void Bind(VisualElement root)
        {
            moneyText = root.Q<Label>("money-text");
            dayText = root.Q<Label>("day-text");
            timerText = root.Q<Label>("timer-text");
            bestText = root.Q<Label>("best-count");
            partialText = root.Q<Label>("partial-count");
            wrongText = root.Q<Label>("wrong-count");
            ongoingText = root.Q<Label>("ongoing-count");

            HookButton(root, "codex-button", ToggleCodex);
            HookButton(root, "manage-button", ToggleFirm);
            HookButton(root, "sound-button", () => Debug.Log("TODO: sound on/off"));
            HookButton(root, "settings-button", () => GetComponent<TimerOptionsPanel>()?.Toggle("hud"));
            HookButton(root, "help-button", () => GetComponent<HelpPanel>()?.Open());

            Refresh();
        }

        void Start()
        {
            // the lab scene may not be loaded yet. if it isn't, UIInitializer.SendFirm calls Initialize(firm) later
            if (firmRules == null) Connect(FindAnyObjectByType<FirmController>());
            Refresh();
        }

        // Q<Button>(name).clicked += ... throws a NullReferenceException if the UXML has no button with that name.
        // this says which name is missing instead
        void HookButton(VisualElement root, string buttonName, Action onClick)
        {
            Button button = root.Q<Button>(buttonName);
            if (button != null) button.clicked += onClick;
            else Debug.LogWarning($"HUD: no Button named '{buttonName}' in the GameUI UXML.");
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
            float timeLeft = firmRules != null ? firmRules.TimeLeft : 0f;
            int seconds = Mathf.CeilToInt(timeLeft);

            if (firmRules != null && firmRules.IsClosing) seconds = -2;
            else if (!TimerSettings.TimersRun) seconds = -3;
            if (seconds == shownSeconds) return;   // same text as last frame
            shownSeconds = seconds;
            timerText.text = seconds == -2 ? "CLOSING" : seconds == -3 ? "NO LIMIT" : FormatTime(timeLeft);
        }

        public void Initialize(GameSystems systems)
        {
            dataManager = systems.DataManager;
        }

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

            firmRules.MoneyEarned += OnMoneyChanged;
            firmRules.MoneySpent += OnMoneyChanged;
            firmRules.ClientResolved += OnClientResolved;
            firmRules.ResearchStarted += OnResearchStarted;
            firmRules.DayStarted += OnDayChanged;
            firmRules.DayEnded += OnDayChanged;
            firmRules.DayFailed += OnDayFailed;
            Refresh();
        }

        void Disconnect()
        {
            if (firmRules == null) return;
            firmRules.MoneyEarned -= OnMoneyChanged;
            firmRules.MoneySpent -= OnMoneyChanged;
            firmRules.ClientResolved -= OnClientResolved;
            firmRules.ResearchStarted -= OnResearchStarted;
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

        // FirmController already changed the money (a study, the quiz, an upgrade or a hire), this just updates the label
        void OnMoneyChanged(int amount)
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
            if (codex.IsOpen())
            {
                codex.Close();
            }
            else
            {
                firm.Close(); // both use the left side, only one at a time
                codex.Open();
            }
        }

        void ToggleFirm()
        {
            if (firm.IsOpen())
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
            moneyText.text = "$" + money.ToString("N0");
            dayText.text = day + "/" + totalDays;
            shownSeconds = -1;   // force the timer label to be rewritten
            ShowTime();
            bestText.text = best.ToString();
            partialText.text = good.ToString();
            wrongText.text = wrong.ToString();
            ongoingText.text = ongoing.ToString();
        }

        string FormatTime(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
