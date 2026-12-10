using System;
using GameDataObjects;
using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// UIInitializer shows it when the day ends, after the end-of-day shop (Show(day)).
    /// SAVE &amp; CONTINUE fires Closed, and UIInitializer asks FirmController for the next day.
    /// top: how many of each result today. middle: every client from today, what the player answered
    /// (approach + methodology), what it paid, the best answer and why (the Rationale column of the requests
    /// spreadsheet). bottom: money and Continue.
    /// it keeps no list of its own: everything comes from FirmController.Today (a DayResult), which holds every client
    /// from today (request, methodology picked, outcome, reward), the level-ups, and the money earned.
    /// SAVE &amp; CONTINUE and SAVE &amp; QUIT both save first
    /// (FirmController.SaveGame). If saving fails the error shows above the buttons, and the continue button turns into
    /// CONTINUE WITHOUT SAVING so the player is never stuck.
    /// </summary>
    public class DaySummary : GamePanel
    {
        /// <summary>SAVE &amp; CONTINUE was pressed (and saved, or the player chose to skip saving). UIInitializer starts the next day.</summary>
        public event Action<int> Closed;

        /// <summary>SAVE &amp; QUIT was pressed and the save worked. UIInitializer goes back to the start screen.</summary>
        public event Action<int> QuitRequested;

        VisualElement tiles;
        ScrollView list;
        Label title;
        Label earnedText;
        Label totalText;
        HUD hud;
        FirmController firmRules;
        int shownDay = -1;    // the day on screen, -1 when it's closed

        Button continueButton;
        Button quitButton;
        Label saveStatus;
        bool saving;        // true while a save is running, so a double click doesn't save twice
        bool saveFailed;    // the last save failed: continue without saving is allowed

        /// <inheritdoc/>
        protected override string PanelName => "day-summary";

        void Awake()
        {
            hud = GetComponent<HUD>();
        }

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            tiles = Find<VisualElement>("summary-tiles");
            list = Find<ScrollView>("summary-list");
            title = Find<Label>("summary-title");
            earnedText = Find<Label>("summary-earned");
            totalText = Find<Label>("summary-total");
            continueButton = HookButton("summary-continue", ContinueClicked);
            quitButton = HookButton("summary-save-quit", SaveAndQuitClicked);
            saveStatus = Find<Label>("summary-save-status");
            ResetSaveButtons();
        }

        /// <summary>Remembers the FirmController (for Today and saving). Called by HUD.Initialize(firm) once the lab scene is up.</summary>
        public void Initialize(FirmController firm)
        {
            firmRules = firm;
        }

        // --- the screen ---

        /// <summary>Shows the summary for this day.</summary>
        public void Show(int day)
        {
            shownDay = day;
            GetComponent<CodexPanel>()?.Close();
            GetComponent<ManageFirmPanel>()?.Close();
            ResetSaveButtons();
            Show();
        }

        /// <inheritdoc/>
        protected override void OnShown()
        {
            title.text = "DAY " + shownDay + " COMPLETE";

            // the day that just ended. Empty if there's no lab (testing the UI on its own)
            DayResult today = firmRules != null && firmRules.Today != null ? firmRules.Today : new DayResult(shownDay);

            tiles.Clear();
            tiles.Add(SummaryUI.Tile("BEST", today.Best.ToString(), "best"));
            tiles.Add(SummaryUI.Tile("GOOD", today.Good.ToString(), "good"));
            tiles.Add(SummaryUI.Tile("INCORRECT", (today.Wrong + today.WrongRejects).ToString(), "wrong"));
            tiles.Add(SummaryUI.Tile("RIGHT APPROACH", today.RightApproach.ToString(), "good"));
            tiles.Add(SummaryUI.Tile("CORRECT REJECTS", today.CorrectRejects.ToString(), "best"));
            tiles.Add(SummaryUI.Tile("CLIENTS LOST", today.Lost.ToString(), "lost"));

            list.Clear();

            foreach (ResearcherLevelUp levelUp in today.LevelUps)
                list.Add(BuildLevelUpCard(levelUp));

            if (today.Results.Count == 0)
                list.Add(SummaryUI.Text("No clients today.", "summary-empty"));
            foreach (ClientResult entry in today.Results)
                list.Add(BuildCard(entry));

            earnedText.text = SummaryUI.Money(today.Earned);
            totalText.text = SummaryUI.Money(hud.money);
        }

        /// <summary>
        /// closed (by a button, or by UIInitializer): forget the day, so a late click can't fire Closed
        /// </summary>
        protected override void OnHidden()
        {
            shownDay = -1;
        }

        // one client: name + result tags + money, the request, what the player answered, the best answer, and why
        VisualElement BuildCard(ClientResult entry)
        {
            RequestData request = entry.Request;

            string clientName = request != null && !string.IsNullOrEmpty(request.Name) ? request.Name : "Client";

            // right side of the top row: [APPROACH RIGHT/WRONG] [BEST/GOOD/...] +$50
            VisualElement card = SummaryUI.Card(clientName, "study-tags", out VisualElement tags);
            if (entry.IsMatch)
                tags.Add(SummaryUI.Tag(entry.ApproachCorrect ? "RIGHT APPROACH" : "WRONG APPROACH", entry.ApproachCorrect ? "best" : "wrong"));
            tags.Add(SummaryUI.Tag(TagText(entry.Outcome), TagClass(entry.Outcome)));
            tags.Add(SummaryUI.Text("+" + SummaryUI.Money(entry.Reward), "study-reward"));
            if (entry.IsMatch)
            {
                Label xp = SummaryUI.Text("+" + entry.ExperienceGained + " XP" +
                                          (string.IsNullOrEmpty(entry.ResearcherName) ? "" : "  ·  " + entry.ResearcherName), "study-xp");
                if (entry.ExperienceGained == 0) xp.AddToClassList("none");
                tags.Add(xp);
            }

            if (request != null)
                card.Add(SummaryUI.Text(request.ProblemText, "study-problem"));

            card.Add(SummaryUI.AnswerRow("YOUR ANSWER", YourAnswer(entry), entry.MethodologyId));

            // when both steps were right, the best answer is the same as theirs, so it's not repeated
            bool gotItRight = (entry.Outcome == ClientOutcome.Best && entry.ApproachCorrect) || entry.Outcome == ClientOutcome.CorrectReject;
            if (!gotItRight && request != null)
            {
                int bestId = request.IsResearchable ? request.BestMethodologyId : MethodLibrary.NoneId;
                card.Add(SummaryUI.AnswerRow("BEST ANSWER", BestAnswer(request), bestId));
            }

            if (request != null && !string.IsNullOrEmpty(request.Rationale))
                card.Add(SummaryUI.Text("WHY: " + request.Rationale, "study-why"));

            return card;
        }

        VisualElement BuildLevelUpCard(ResearcherLevelUp levelUp)
        {
            string name = levelUp.Researcher != null ? levelUp.Researcher.Name : "Researcher";
            VisualElement card = SummaryUI.Card(name, "study-tags", out VisualElement tags);
            card.AddToClassList("levelup-card");
            tags.Add(SummaryUI.Tag("LEVEL " + levelUp.NewLevel, "best"));

            string text = levelUp.UnlockedMethodologyId > 0
                ? "Can now use " + MethodLibrary.GetName(levelUp.UnlockedMethodologyId)
                : "Reached level " + levelUp.NewLevel;
            card.Add(SummaryUI.AnswerRow("LEVEL UP", text, levelUp.UnlockedMethodologyId));
            return card;
        }

        string YourAnswer(ClientResult entry)
        {
            switch (entry.Outcome)
            {
                case ClientOutcome.Lost: return "They left before you helped them";
                case ClientOutcome.CorrectReject:
                case ClientOutcome.WrongReject: return "We can't help";
                default:
                    // e.g. "Qualitative: Field Research", the same shape as the best answer below
                    string method = MethodLibrary.GetName(entry.MethodologyId);
                    return entry.Approach != ResearchApproach.None ? entry.Approach + ": " + method : method;
            }
        }

        // e.g. "Qualitative: Field Research". the approach (step one of matching) comes first
        string BestAnswer(RequestData request)
        {
            if (!request.IsResearchable) return "We can't help, this can't be researched";

            string method = MethodLibrary.GetName(request.BestMethodologyId);
            return request.Approach != ResearchApproach.None ? request.Approach + ": " + method : method;
        }

        string TagText(ClientOutcome outcome)
        {
            switch (outcome)
            {
                case ClientOutcome.Best: return "BEST METHOD";
                case ClientOutcome.Good: return "GOOD METHOD";
                case ClientOutcome.Wrong: return "WRONG METHOD";
                case ClientOutcome.CorrectReject: return "CORRECT REJECT";
                case ClientOutcome.Lost: return "LEFT";
                default: return "INCORRECT";
            }
        }

        string TagClass(ClientOutcome outcome)
        {
            switch (outcome)
            {
                case ClientOutcome.Best:
                case ClientOutcome.CorrectReject: return "best";
                case ClientOutcome.Good: return "good";
                case ClientOutcome.Lost: return "lost";
                default: return "wrong";
            }
        }

        // SAVE & CONTINUE. After a failed save the button reads CONTINUE WITHOUT SAVING and skips the save
        async void ContinueClicked()
        {
            if (shownDay < 0 || saving) return;
            if (!saveFailed && !await Save()) return;

            int day = shownDay;
            Close();
            Closed?.Invoke(day);
        }

        // SAVE & QUIT. Only quits if the save worked, so progress is never lost by quitting
        async void SaveAndQuitClicked()
        {
            if (shownDay < 0 || saving) return;
            if (!await Save()) return;

            int day = shownDay;
            Close();
            QuitRequested?.Invoke(day);
        }

        // "async" + "await": the function pauses at the await until the save is done, without freezing the game,
        // then carries on. The buttons are greyed out in between so they can't be pressed twice.
        async Awaitable<bool> Save()
        {
            if (firmRules == null) return true;   // no lab loaded (testing the UI on its own): nothing to save

            saving = true;
            SetButtonsEnabled(false);
            SetStatus("Saving...", false);

            bool ok = await firmRules.SaveGame();

            saving = false;
            SetButtonsEnabled(true);
            if (ok)
            {
                saveFailed = false;
                SetStatus("", false);
            }
            else
            {
                saveFailed = true;
                SetStatus("Couldn't save: " + firmRules.LastSaveError, true);
                if (continueButton != null) continueButton.text = "CONTINUE WITHOUT SAVING";
            }
            return ok;
        }

        // back to normal each time the summary opens
        void ResetSaveButtons()
        {
            saving = false;
            saveFailed = false;
            SetButtonsEnabled(true);
            SetStatus("", false);
            if (continueButton != null) continueButton.text = "SAVE & CONTINUE";
            if (quitButton != null) quitButton.text = "SAVE & QUIT";
        }

        void SetButtonsEnabled(bool enabled)
        {
            continueButton?.SetEnabled(enabled);
            quitButton?.SetEnabled(enabled);
        }

        void SetStatus(string text, bool isError)
        {
            if (saveStatus == null) return;
            saveStatus.text = text;
            saveStatus.EnableInClassList("hidden", string.IsNullOrEmpty(text));
            saveStatus.EnableInClassList("error", isError);
        }
    }
}
