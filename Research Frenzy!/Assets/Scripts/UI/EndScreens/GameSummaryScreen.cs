// GameSummaryScreen - goes on the GameUI object. Its elements are in GameUI.uxml ("game-summary-screen").
// Opens after the final quiz (UIInitializer.OnQuizFinished): client requests right / wrong, quiz questions
// right / wrong, how many game overs, and the score at the bottom (all the money earned in the game).
// CONTINUE goes to the final screen (Closed -> UIInitializer -> FinalScreen.Show).

using System;
using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    public class GameSummaryScreen : MonoBehaviour, IGameUIPart
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "GAME SUMMARY";
        [Tooltip("{0} = the number of days in the game.")]
        [SerializeField, TextArea(2, 4)] private string message = "You made it through all {0} days!";
        [SerializeField] private string scoreLabel = "SCORE: TOTAL MONEY EARNED";
        [SerializeField] private string continueText = "CONTINUE";

        /// <summary>CONTINUE was pressed. UIInitializer opens the final screen.</summary>
        public event Action Closed;

        VisualElement panel;
        VisualElement requestTiles;
        VisualElement quizTiles;
        Label titleLabel;
        Label messageLabel;
        Label scoreLabelText;
        Label scoreText;
        Button continueButton;

        GameSummary shown;   // null when closed
        int shownDays;

        public void Bind(VisualElement root)
        {
            panel = root.Q("game-summary-screen");
            if (panel == null)
            {
                Debug.LogWarning("GameSummaryScreen: no element named 'game-summary-screen' in the GameUI UXML.");
                return;
            }
            requestTiles = root.Q("game-summary-requests");
            quizTiles = root.Q("game-summary-quiz");
            titleLabel = root.Q<Label>("game-summary-title");
            messageLabel = root.Q<Label>("game-summary-message");
            scoreLabelText = root.Q<Label>("game-summary-score-label");
            scoreText = root.Q<Label>("game-summary-score");
            continueButton = root.Q<Button>("game-summary-continue");
            if (continueButton != null) continueButton.clicked += ContinuePressed;
            else Debug.LogWarning("GameSummaryScreen: no Button named 'game-summary-continue' in the GameUI UXML.");

            if (shown != null) Fill();
        }

        public void Show(GameSummary summary, int totalDays)
        {
            shown = summary ?? new GameSummary();
            shownDays = totalDays;
            Fill();
        }

        void Fill()
        {
            if (panel == null) return;

            if (titleLabel != null) titleLabel.text = title;
            if (messageLabel != null) messageLabel.text = string.Format(message, shownDays);
            if (scoreLabelText != null) scoreLabelText.text = scoreLabel;
            if (scoreText != null) scoreText.text = "$" + shown.TotalMoneyEarned.ToString("N0");
            if (continueButton != null) continueButton.text = continueText;

            if (requestTiles != null)
            {
                requestTiles.Clear();
                AddTile(requestTiles, "CORRECT", shown.RequestsCorrect, "best");
                AddTile(requestTiles, "INCORRECT", shown.RequestsIncorrect, "wrong");
                AddTile(requestTiles, "GAME OVERS", shown.GameOvers, "lost");
            }
            if (quizTiles != null)
            {
                quizTiles.Clear();
                AddTile(quizTiles, "CORRECT", shown.QuizCorrect, "best");
                AddTile(quizTiles, "INCORRECT", shown.QuizIncorrect, "wrong");
            }

            panel.RemoveFromClassList("hidden");
        }

        void AddTile(VisualElement row, string label, int value, string colorClass)
        {
            VisualElement tile = new VisualElement();
            tile.AddToClassList("summary-tile");
            tile.AddToClassList(colorClass);
            Label v = new Label(value.ToString());
            v.AddToClassList("tile-value");
            Label l = new Label(label);
            l.AddToClassList("tile-label");
            tile.Add(v);
            tile.Add(l);
            row.Add(tile);
        }

        void ContinuePressed()
        {
            if (shown == null) return;
            shown = null;
            if (panel != null) panel.AddToClassList("hidden");
            Closed?.Invoke();
        }
    }
}
