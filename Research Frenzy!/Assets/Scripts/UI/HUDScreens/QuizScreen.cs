using System;
using System.Collections.Generic;
using DataLogging;
using GameDataObjects;
using GameLogic.Controllers;
using Interfaces;
using UnityEngine;
using UnityEngine.UIElements;
using GameLogic;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. mid game and post game quiz, questions from QuizLibrary
    /// (Resources/Config/ResearchFrenzyQuizzes.csv, read at startup).
    /// same questions every time, order is shuffled with the game seed. results only show at the end.
    /// TODO: sending the answers with SaveQuizData
    /// </summary>
    public class QuizScreen : GamePanel
    {
        /// <summary>Money for each right answer.</summary>
        public int correctReward = 50;
        /// <summary>Shows the demo buttons on the quiz. Untick for real players.</summary>
        public bool showDemoButtons = true;

        /// <summary>
        /// fires when the player presses Continue on the results (which quiz, every answer in the order they saw them).
        /// UIInitializer records the results, saves and moves the game on
        /// </summary>
        public event Action<QuizType, List<QuizAnswer>> Finished;

        /// <summary>
        /// the results of the last quiz, in the order the player saw them
        /// </summary>
        public List<QuizAnswer> answers = new List<QuizAnswer>();

        const int QuizStreamId = 3000;   // for GameSeed, so shuffling the quiz doesn't change the clients or researchers

        List<QuizQuestion> questions = new List<QuizQuestion>();
        QuizType type;
        int current = -1;        // the question on screen, -1 when no question is showing
        bool showingResults;
        float questionStart;     // when the current question showed up

        VisualElement modal;
        VisualElement questionPage;
        VisualElement resultsPage;
        VisualElement options;
        VisualElement tiles;
        ScrollView list;
        Label title;
        Label progress;
        Label questionText;
        Label earnedText;
        Label totalText;
        HUD hud;
        FirmController firmRules;   // handed in by UIInitializer.SendFirm, for the quiz reward

        /// <inheritdoc/>
        protected override string PanelName => "quiz-screen";

        /// <summary>UIInitializer.SendFirm calls this once the lab scene is up.</summary>
        public void Initialize(FirmController firmController)
        {
            firmRules = firmController;
        }

        void Awake()
        {
            hud = GetComponent<HUD>();
        }

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            modal = Find<VisualElement>("quiz-modal");
            questionPage = Find<VisualElement>("quiz-question-page");
            resultsPage = Find<VisualElement>("quiz-results-page");
            options = Find<VisualElement>("quiz-options");
            tiles = Find<VisualElement>("quiz-tiles");
            list = Find<ScrollView>("quiz-list");
            title = Find<Label>("quiz-title");
            progress = Find<Label>("quiz-progress");
            questionText = Find<Label>("quiz-question");
            earnedText = Find<Label>("quiz-earned");
            totalText = Find<Label>("quiz-total");
            HookButton("quiz-continue", ContinueClicked);

            if (showDemoButtons)
            {
                AddDemoButton(root, "Mid Quiz", 88, MidQuizClicked);
                AddDemoButton(root, "Post Quiz", 124, PostQuizClicked);
            }
        }

        // same look and spot as the Spawn Client / Upgrades demo buttons, just under them
        void AddDemoButton(VisualElement root, string text, int top, Action onClick)
        {
            Button button = new Button(onClick);
            button.text = text;
            button.style.position = Position.Absolute;
            button.style.top = top;
            button.style.right = 16;
            root.Add(button);
        }

        void MidQuizClicked()
        {
            Open(QuizType.MidGame);
        }

        void PostQuizClicked()
        {
            Open(QuizType.PostGame);
        }

        /// <summary>Starts the given quiz.</summary>
        public void Open(QuizType quizType)
        {
            questions = QuizLibrary.For(quizType);
            if (questions.Count == 0)
            {
                Debug.LogWarning("QuizScreen: no " + quizType + " questions in " + Config.QuizConfig.FileName);
                return;
            }

            type = quizType;
            GameSeed.Shuffle(questions, GameSeed.CreateRandom(QuizStreamId, (int)type));
            answers.Clear();
            current = 0;
            showingResults = false;

            // both of these use the left side and would sit behind the quiz
            GetComponent<CodexPanel>()?.Close();
            GetComponent<ManageFirmPanel>()?.Close();

            questionStart = Time.unscaledTime;
            QuizLog.Started(type, questions);   // DATA LOG: quiz_start (with the question order) + the first quiz_question_start
            Show();
        }

        /// <summary>
        /// opening, or the UI reloading while a quiz is open: the question on screen, or the results
        /// </summary>
        protected override void OnShown()
        {
            title.text = type == QuizType.MidGame ? "QUICK CHECK-IN" : "FINAL QUIZ";
            if (showingResults) ShowResults();
            else if (current >= 0) ShowQuestion();
        }

        /// <summary>
        /// closed (Continue, or the day ended while it was open): no question is on screen any more
        /// </summary>
        protected override void OnHidden()
        {
            current = -1;
            showingResults = false;
        }

        // --- answering ---

        void ShowQuestion()
        {
            QuizQuestion q = questions[current];

            modal.RemoveFromClassList("summary-modal");
            questionPage.RemoveFromClassList("hidden");
            resultsPage.AddToClassList("hidden");

            progress.text = (current + 1) + " / " + questions.Count;
            questionText.text = q.question;

            options.Clear();
            for (int i = 0; i < q.options.Count; i++)
            {
                int index = i;   // copy it, otherwise every button would use the last i
                Button button = new Button(() => OptionClicked(index));
                button.text = Letter(i) + ".   " + q.options[i];
                button.AddToClassList("quiz-option");
                options.Add(button);
            }
        }

        void OptionClicked(int picked)
        {
            if (current < 0 || current >= questions.Count || showingResults) return;

            QuizAnswer answer = new QuizAnswer();
            answer.question = questions[current];
            answer.picked = picked;
            answer.seconds = Time.unscaledTime - questionStart;
            answers.Add(answer);
            QuizLog.QuestionAnswered(answer.question, current, picked);   // DATA LOG: quiz_question_answer

            current++;
            questionStart = Time.unscaledTime;
            if (current < questions.Count)
            {
                QuizLog.QuestionShown(questions[current], current);   // DATA LOG: quiz_question_start (= previous question's stop time)
                ShowQuestion();
            }
            else FinishQuiz();
        }

        void FinishQuiz()
        {
            if (showingResults) return;

            showingResults = true;
            current = -1;
            Debug.Log(type + " quiz done: " + CorrectCount() + "/" + answers.Count + " right in " + FormatTime(TotalTime()));
            foreach (QuizAnswer a in answers)
                Debug.Log("  question " + a.question.id + ": picked " + Letter(a.picked) + (a.IsCorrect() ? " (right)" : " (wrong)") + ", " + a.seconds.ToString("0.0") + "s");

            int earned = CorrectCount() * correctReward;
            QuizLog.Finished(earned);   // DATA LOG: quiz_end
            if (earned > 0)
            {
                if (firmRules != null) firmRules.MoneyController.Earn(earned);
                else Debug.LogWarning("QuizScreen: no FirmController yet, so the quiz money wasn't added. Is the Research_Lab scene loaded?");
            }

            // TODO: send {question id: picked} with SaveQuizData

            ShowResults();
        }

        // --- results ---

        void ShowResults()
        {
            modal.AddToClassList("summary-modal");
            questionPage.AddToClassList("hidden");
            resultsPage.RemoveFromClassList("hidden");

            int right = CorrectCount();
            progress.text = right + " / " + answers.Count + " CORRECT";

            tiles.Clear();
            tiles.Add(SummaryUI.Tile("CORRECT", right.ToString(), "best"));
            tiles.Add(SummaryUI.Tile("INCORRECT", (answers.Count - right).ToString(), "wrong"));
            tiles.Add(SummaryUI.Tile("TOTAL TIME", FormatTime(TotalTime()), "good"));

            list.Clear();
            for (int i = 0; i < answers.Count; i++)
                list.Add(BuildCard(i + 1, answers[i]));

            earnedText.text = SummaryUI.Money(right * correctReward);
            totalText.text = SummaryUI.Money(hud != null ? hud.money : 0);
        }

        // one question: number, time, right/wrong, the question, what they picked, and the right answer if they missed it
        VisualElement BuildCard(int number, QuizAnswer answer)
        {
            QuizQuestion q = answer.question;

            VisualElement card = SummaryUI.Card("QUESTION " + number, "quiz-card-right", out VisualElement right);
            right.Add(SummaryUI.Text(answer.seconds.ToString("0.0") + "s", "quiz-time"));
            right.Add(SummaryUI.Tag(answer.IsCorrect() ? "CORRECT" : "INCORRECT", answer.IsCorrect() ? "best" : "wrong"));
            card.Add(SummaryUI.Text(q.question, "study-problem"));

            card.Add(SummaryUI.AnswerRow("YOUR ANSWER", OptionText(q, answer.picked)));
            if (!answer.IsCorrect())
                card.Add(SummaryUI.AnswerRow("RIGHT ANSWER", OptionText(q, q.answer)));

            return card;
        }

        string OptionText(QuizQuestion q, int index)
        {
            if (index < 0 || index >= q.options.Count) return "?";
            return Letter(index) + ".  " + q.options[index];
        }

        void ContinueClicked()
        {
            if (!showingResults) return;
            Close();
            Finished?.Invoke(type, answers);
        }

        // --- helpers ---

        /// <summary>Right answers in the current quiz.</summary>
        public int CorrectCount()
        {
            int n = 0;
            foreach (QuizAnswer a in answers)
                if (a.IsCorrect()) n++;
            return n;
        }

        /// <summary>Seconds spent on the current quiz.</summary>
        public float TotalTime()
        {
            float total = 0;
            foreach (QuizAnswer a in answers)
                total += a.seconds;
            return total;
        }

        string Letter(int index)
        {
            return ((char)('A' + index)).ToString();
        }

        static string FormatTime(float seconds) => SummaryUI.FormatTime(Mathf.RoundToInt(seconds));
    }
}
