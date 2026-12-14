using System;
using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. Its elements are in GameUI.uxml ("game-summary-screen").
    /// Opens after the final quiz (UIInitializer.OnQuizFinished): client requests right / wrong, quiz questions
    /// right / wrong, how many game overs, and the score at the bottom (all the money earned in the game).
    /// CONTINUE goes to the final screen (Closed -&gt; UIInitializer -&gt; FinalScreen.Open).
    /// </summary>
    public class GameSummaryScreen : GamePanel
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "GAME SUMMARY";
        [Tooltip("{0} = the number of days in the game.")]
        [SerializeField, TextArea(2, 4)] private string message = "You made it through all {0} days!";
        [SerializeField] private string scoreLabel = "SCORE: TOTAL MONEY EARNED";
        [SerializeField] private string continueText = "CONTINUE";

        /// <summary>CONTINUE was pressed. UIInitializer opens the final screen.</summary>
        public event Action Closed;

        VisualElement requestTiles;
        VisualElement quizTiles;
        Label titleLabel;
        Label messageLabel;
        Label scoreLabelText;
        Label scoreText;
        Button continueButton;

        GameSummary shown = new GameSummary();
        int shownDays;

        /// <inheritdoc/>
        protected override string PanelName => "game-summary-screen";

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            requestTiles = Find<VisualElement>("game-summary-requests");
            quizTiles = Find<VisualElement>("game-summary-quiz");
            titleLabel = Find<Label>("game-summary-title");
            messageLabel = Find<Label>("game-summary-message");
            scoreLabelText = Find<Label>("game-summary-score-label");
            scoreText = Find<Label>("game-summary-score");
            continueButton = HookButton("game-summary-continue", ContinuePressed);
        }

        /// <summary>Shows the end-of-game summary.</summary>
        public void Show(GameSummary summary, int totalDays)
        {
            shown = summary ?? new GameSummary();
            shownDays = totalDays;
            Show();
        }

        /// <inheritdoc/>
        protected override void OnShown()
        {
            if (titleLabel != null) titleLabel.text = title;
            if (messageLabel != null) messageLabel.text = string.Format(message, shownDays);
            if (scoreLabelText != null) scoreLabelText.text = scoreLabel;
            if (scoreText != null) scoreText.text = SummaryUI.Money(shown.TotalMoneyEarned);
            if (continueButton != null) continueButton.text = continueText;

            if (requestTiles != null)
            {
                requestTiles.Clear();
                requestTiles.Add(SummaryUI.Tile("CORRECT", shown.RequestsCorrect.ToString(), "best"));
                requestTiles.Add(SummaryUI.Tile("INCORRECT", shown.RequestsIncorrect.ToString(), "wrong"));
                requestTiles.Add(SummaryUI.Tile("GAME OVERS", shown.GameOvers.ToString(), "lost"));
            }
            if (quizTiles != null)
            {
                quizTiles.Clear();
                quizTiles.Add(SummaryUI.Tile("CORRECT", shown.QuizCorrect.ToString(), "best"));
                quizTiles.Add(SummaryUI.Tile("INCORRECT", shown.QuizIncorrect.ToString(), "wrong"));
            }
        }

        void ContinuePressed()
        {
            if (!IsOpen) return;   // a double click can't fire Closed twice
            Close();
            Closed?.Invoke();
        }
    }
}
