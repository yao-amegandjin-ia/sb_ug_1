using System;
using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object (next to HUD, DaySummary, QuizScreen...). Its elements are in GameUI.uxml
    /// ("game-over-screen"). Opens at the end of a day where at least half of the requests failed, INSTEAD of the shop and
    /// the day summary (UIInitializer.OnDayFailed). Two buttons: RESTART DAY and RESTART GAME. This only shows things and
    /// passes the click on; FirmController.RestartDay / PrepareRestartGame do the work.
    /// The words are on the Inspector, so they can be changed without opening code or UXML.
    /// </summary>
    public class GameOverScreen : GamePanel
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "GAME OVER";
        [Tooltip("{0} = failed requests, {1} = all of today's requests, {2} = the day number.")]
        [SerializeField, TextArea(2, 5)] private string message =
            "{0} of your {1} requests on day {2} went wrong, so the firm had to close for the day.";
        [Tooltip("Shown when the game over screen comes back from a save (CONTINUE), when the day's numbers aren't known. {0} = the day number.")]
        [SerializeField, TextArea(2, 5)] private string messageFromSave =
            "Day {0} ended in a game over last time you played.";
        [SerializeField, TextArea(2, 5)] private string hint =
            "RESTART DAY plays the day again from the start. RESTART GAME goes back to day 1 with a new researcher.";
        [SerializeField] private string restartDayText = "RESTART DAY";
        [SerializeField] private string restartGameText = "RESTART GAME";

        /// <summary>RESTART DAY was pressed. UIInitializer calls FirmController.RestartDay.</summary>
        public event Action RestartDayClicked;

        /// <summary>RESTART GAME was pressed. UIInitializer resets the firm and shows the start screen's researcher pick.</summary>
        public event Action RestartGameClicked;

        VisualElement tiles;
        Label titleLabel;
        Label messageLabel;
        Label hintLabel;
        Button restartDayButton;
        Button restartGameButton;

        // what's on screen, so a UI reload (Bind again) can show it again
        int shownDay;
        DayResult shownResult;
        int shownGameOvers;

        /// <inheritdoc/>
        protected override string PanelName => "game-over-screen";

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            tiles = Find<VisualElement>("game-over-tiles");
            titleLabel = Find<Label>("game-over-title");
            messageLabel = Find<Label>("game-over-message");
            hintLabel = Find<Label>("game-over-hint");
            restartDayButton = HookButton("game-over-restart-day", RestartDayPressed);
            restartGameButton = HookButton("game-over-restart-game", RestartGamePressed);
        }

        /// <summary>
        /// Opens the screen. result is the day that just failed, or null when it comes back from a save
        /// (then only the day number and the game over count are known).
        /// </summary>
        public void Show(int day, DayResult result, int gameOverCount)
        {
            shownDay = day;
            shownResult = result;
            shownGameOvers = gameOverCount;
            Show();
        }

        /// <inheritdoc/>
        protected override void OnShown()
        {
            if (titleLabel != null) titleLabel.text = title;
            if (messageLabel != null)
                messageLabel.text = shownResult != null
                    ? string.Format(message, shownResult.Failed, shownResult.Total, shownDay)
                    : string.Format(messageFromSave, shownDay);
            if (hintLabel != null) hintLabel.text = hint;
            if (restartDayButton != null) { restartDayButton.text = restartDayText; restartDayButton.SetEnabled(true); }
            if (restartGameButton != null) { restartGameButton.text = restartGameText; restartGameButton.SetEnabled(true); }

            if (tiles != null)
            {
                tiles.Clear();
                if (shownResult != null)
                {
                    tiles.Add(SummaryUI.Tile("FAILED", shownResult.Failed.ToString(), "wrong"));
                    tiles.Add(SummaryUI.Tile("WENT WELL", shownResult.Passed.ToString(), "best"));
                    tiles.Add(SummaryUI.Tile("FAILED SHARE", Mathf.RoundToInt(shownResult.FailShare * 100f) + "%", "lost"));
                }
                tiles.Add(SummaryUI.Tile("GAME OVERS", shownGameOvers.ToString(), "lost"));
            }
        }

        void RestartDayPressed()
        {
            if (!IsOpen) return;   // a double click can't restart twice
            Close();
            RestartDayClicked?.Invoke();
        }

        void RestartGamePressed()
        {
            if (!IsOpen) return;
            Close();
            RestartGameClicked?.Invoke();
        }
    }
}
