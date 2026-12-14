using System;
using System.Collections.Generic;
using GameDataObjects;
using Researchers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object (the one with the PanelRenderer and GameUIPanel).
    /// page 1 is the research link (intro), page 2 is picking the starting researcher.
    /// when the player hits Start Day 1 the start screen hides and GameStarted fires.
    /// page 1 has LEAVE, CONTINUE (only when there's a save: loads it, ContinueRequested fires)
    /// and NEW GAME (goes to page 2).
    /// </summary>
    public class StartScreen : GamePanel
    {
        [Header("Start screen text - intro page")]
        [SerializeField] private string introTitle = "RESEARCH FRENZY";
        [SerializeField, TextArea(1, 3)] private string introTagline =
            "You run the lab. Figure out what kind of research each client needs.";
        [SerializeField, TextArea(4, 12)] private string introText =
            "Clients walk into your research firm with a problem they need solved. Read each request, decide which research " +
            "method fits, and send them to a researcher who knows that method.\n\nYou have 7 days. Good matches earn money, " +
            "which you can spend between days to hire researchers and upgrade the lab. Along the way you'll learn what " +
            "13 different kinds of research are used for.";
        [SerializeField] private string leaveButtonText = "LEAVE";
        [SerializeField] private string continueButtonText = "CONTINUE";
        [SerializeField] private string newGameButtonText = "NEW GAME";
        [SerializeField] private string timerOptionsButtonText = "TIMER OPTIONS";

        [Header("Start screen text - researcher pick page")]
        [SerializeField] private string pickTitle = "CHOOSE YOUR FIRST RESEARCHER";
        [SerializeField, TextArea(1, 3)] private string pickTagline =
            "One is picked for you already. You can hire more between days.";
        [SerializeField, TextArea(1, 3)] private string newGameWarningText =
            "Starting a new game deletes your saved game.";
        [SerializeField] private string startButtonText = "START DAY 1";

        /// <summary>
        /// which card is picked, 0 = the first entry in Starting Researchers
        /// </summary>
        public int selectedStarter = 0;

        /// <summary>START DAY 1 on the pick page: a NEW game with this starter (0 = first card). FirmController listens.</summary>
        public event Action<int> GameStarted;

        /// <summary>CONTINUE on page 1: carry on the saved game. UIInitializer listens.</summary>
        public event Action ContinueRequested;

        VisualElement introPage;
        VisualElement pickPage;
        VisualElement[] cards = new VisualElement[0];
        VisualElement cardRow;
        ResearcherGenerator generator;
        bool showPickPage;   // which page opens: false = the intro, true = the researcher pick (RESTART GAME)

        // set by UIInitializer once the save has loaded (ShowSaveOptions). The UI can load before that,
        // so they're remembered and applied again whenever Bind runs
        bool hasSave;
        string saveInfoText = "";
        Button continueButton;
        Label continueInfo;
        Label newGameWarning;

        /// <inheritdoc/>
        protected override string PanelName => "start-screen";

        // the game opens on the start screen. Once a game starts it closes, so a UI reload in the middle of the
        // game doesn't bring it back
        void Awake()
        {
            Show();
        }

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            introPage = Find<VisualElement>("intro-page");
            pickPage = Find<VisualElement>("pick-page");

            HookButton("leave-button", LeaveClicked);
            continueButton = HookButton("continue-button", ContinueSavedClicked);
            HookButton("new-game-button", NewGameClicked);
            HookButton("start-button", StartClicked);
            HookButton("timer-options-button", () => GetComponent<TimerOptionsPanel>()?.Open("start_screen"));
            HookButton("help-start-button", () => GetComponent<HelpPanel>()?.Open());

            continueInfo = Find<Label>("continue-info");
            newGameWarning = Find<Label>("new-game-warning");
            cardRow = Find<VisualElement>("starter-cards");
            ApplySaveOptions();
            ApplyText();
        }

        /// <summary>
        /// opening (or the UI reloading while it's open): the researcher cards, and the right page
        /// </summary>
        protected override void OnShown()
        {
            BuildCards();
            ShowPage(showPickPage);
        }

        void ShowPage(bool pick)
        {
            introPage?.EnableInClassList("hidden", pick);
            pickPage?.EnableInClassList("hidden", !pick);
        }

        void ApplyText()
        {
            if (Root == null) return;
            SetLabel(introPage, "start-title", introTitle);
            SetLabel(introPage, "start-tagline", introTagline);
            SetLabel(introPage, "start-text", introText);
            SetLabel(pickPage, "start-title", pickTitle);
            SetLabel(pickPage, "start-tagline", pickTagline);

            SetText(Root.Q<Button>("leave-button"), leaveButtonText);
            SetText(Root.Q<Button>("continue-button"), continueButtonText);
            SetText(Root.Q<Button>("new-game-button"), newGameButtonText);
            SetText(Root.Q<Button>("timer-options-button"), timerOptionsButtonText);
            SetText(Root.Q<Button>("start-button"), startButtonText);
            SetText(newGameWarning, newGameWarningText);
        }

        static void SetLabel(VisualElement page, string className, string text)
        {
            SetText(page?.Q<Label>(className: className), text);
        }

        static void SetText(TextElement element, string text)
        {
            if (element == null || string.IsNullOrEmpty(text)) return;
            element.text = text.Replace("\\n", "\n");
        }

        void OnValidate()
        {
            if (Application.isPlaying) ApplyText();
        }

        void NewGameClicked()
        {
            BuildCards();
            ShowPage(true);
        }

        /// <summary>
        /// RESTART GAME on the game over screen: the start screen comes back on the researcher pick page, with no
        /// CONTINUE and no "deletes your save" warning. START DAY 1 then starts a new game as usual (GameStarted).
        /// </summary>
        public void ShowNewGame()
        {
            ShowSaveOptions(false, "");
            showPickPage = true;
            Show();
            showPickPage = false;   // the next time it opens (a reload of the game), it's the intro again
        }

        void ContinueSavedClicked()
        {
            if (!hasSave) return;
            Debug.Log("Continuing the saved game");
            Close();
            ContinueRequested?.Invoke();
        }

        /// <summary>
        /// Shows or hides CONTINUE. UIInitializer calls this once the save has loaded.
        /// info is the small line under the buttons, e.g. "Saved after day 3 of 7".
        /// </summary>
        public void ShowSaveOptions(bool saveExists, string info)
        {
            hasSave = saveExists;
            saveInfoText = info ?? "";
            ApplySaveOptions();
        }

        void ApplySaveOptions()
        {
            if (continueButton != null) continueButton.EnableInClassList("hidden", !hasSave);
            if (continueInfo != null)
            {
                continueInfo.text = saveInfoText;
                continueInfo.EnableInClassList("hidden", !hasSave);
            }
            // "Starting a new game deletes your saved game" on the pick page, only when there is one
            if (newGameWarning != null) newGameWarning.EnableInClassList("hidden", !hasSave);
        }

        void LeaveClicked()
        {
            // TODO: go back to the Cyclone Commons hub once we have their API
            Debug.Log("Leave clicked - would go back to Cyclone Commons hub");
        }

        void SelectStarter(int index)
        {
            selectedStarter = index;
            for (int i = 0; i < cards.Length; i++)
            {
                if (i == index)
                    cards[i].AddToClassList("selected");
                else
                    cards[i].RemoveFromClassList("selected");
            }
        }

        IReadOnlyList<StarterResearcher> Starters()
        {
            if (generator == null) generator = FindAnyObjectByType<ResearcherGenerator>();
            return generator != null ? generator.StartingResearchers : Array.Empty<StarterResearcher>();
        }

        void BuildCards()
        {
            if (cardRow == null) return;
            cardRow.Clear();
            IReadOnlyList<StarterResearcher> starters = Starters();
            cards = new VisualElement[starters.Count];
            for (int i = 0; i < starters.Count; i++)
            {
                int index = i; // copy so each card keeps its own number
                Button card = new Button(() => SelectStarter(index));
                card.AddToClassList("starter-card");
                if (starters[i] != null) BuildCard(card, starters[i]);
                cardRow.Add(card);
                cards[i] = card;
            }

            SelectStarter(Mathf.Clamp(selectedStarter, 0, Mathf.Max(0, starters.Count - 1)));
        }

        void BuildCard(VisualElement card, StarterResearcher starter)
        {
            List<int> methodIds = starter.GetMethodologyIds();
            int startLevel = ResearcherLevels.LevelFor(generator != null ? generator.StarterExperience : 0);
            Label name = new Label(starter.name);
            name.AddToClassList("starter-name");
            Label level = new Label("Level " + startLevel);
            level.AddToClassList("starter-level");
            card.Add(name);
            card.Add(level);

            Label stats = new Label($"SPEED {starter.speed}/3  ·  QUALITY {starter.quality}/3");
            stats.AddToClassList("starter-stats");
            card.Add(stats);

            // level 1's method: the one they can use from day 1
            card.Add(MethodRow(methodIds.Count > 0 ? methodIds[0] : MethodLibrary.NoneId, null));

            // levels 2-4: greyed out with the level they unlock at. Only the ones typed in the Inspector;
            // if fewer than 4 are typed, the rest are picked at random when the game starts and aren't shown here
            for (int i = 1; i < methodIds.Count; i++)
                card.Add(MethodRow(methodIds[i], i < startLevel ? null : "LV " + (i + 1)));

            Label tag = new Label("SELECTED");
            tag.AddToClassList("selected-tag");
            card.Add(tag);
        }

        VisualElement MethodRow(int methodId, string lockedLabel)
        {
            VisualElement methodRow = new VisualElement();
            methodRow.AddToClassList("starter-method");

            if (lockedLabel != null)
            {
                methodRow.AddToClassList("locked");
                Label lv = new Label(lockedLabel);
                lv.AddToClassList("starter-unlock-level");
                methodRow.Add(lv);
            }

            Label badge = new Label(methodId.ToString());
            badge.AddToClassList("method-badge");
            Label methodName = new Label(MethodLibrary.GetName(methodId));
            methodName.AddToClassList("starter-method-name");
            methodRow.Add(badge);
            methodRow.Add(methodName);

            // greyed out in code too, so it reads as "not yet" even before the USS is added
            if (lockedLabel != null) methodRow.style.opacity = 0.45f;
            return methodRow;
        }

        void StartClicked()
        {
            Debug.Log("Starting day 1 with " + GetStarterName());
            Close();
            GameStarted?.Invoke(selectedStarter);
        }

        /// <summary>Name of the starter picked, or "Unknown".</summary>
        public string GetStarterName()
        {
            StarterResearcher starter = StarterAt(selectedStarter);
            return starter != null ? starter.name : "Unknown";
        }

        StarterResearcher StarterAt(int index)
        {
            IReadOnlyList<StarterResearcher> starters = Starters();
            return index >= 0 && index < starters.Count ? starters[index] : null;
        }

        /// <summary>Methodology id of the starter picked.</summary>
        public int GetStarterMethod()
        {
            return StarterMethodId(selectedStarter);
        }

        int StarterMethodId(int index)
        {
            StarterResearcher starter = StarterAt(index);
            List<int> ids = starter != null ? starter.GetMethodologyIds() : null;
            return ids != null && ids.Count > 0 ? ids[0] : MethodLibrary.NoneId;
        }
    }
}
