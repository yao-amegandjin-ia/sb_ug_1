// GameOverScreen - goes on the GameUI object (next to HUD, DaySummary, QuizScreen...). Its elements are in GameUI.uxml
// ("game-over-screen"). Opens at the end of a day where at least half of the requests failed, INSTEAD of the shop and
// the day summary (UIInitializer.OnDayFailed). Two buttons: RESTART DAY and RESTART GAME. This only shows things and
// passes the click on; FirmController.RestartDay / PrepareRestartGame do the work.
// The words are on the Inspector, so they can be changed without opening code or UXML.

using System;
using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    public class GameOverScreen : MonoBehaviour, IGameUIPart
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

        VisualElement panel;
        VisualElement tiles;
        Label titleLabel;
        Label messageLabel;
        Label hintLabel;
        Button restartDayButton;
        Button restartGameButton;

        // what's on screen, so a UI reload (Bind again) can show it again
        bool open;
        int shownDay;
        DayResult shownResult;
        int shownGameOvers;

        public bool IsOpen => open;

        // called by GameUIPanel once the UI has loaded (and again if it reloads)
        public void Bind(VisualElement root)
        {
            panel = root.Q("game-over-screen");
            if (panel == null)
            {
                Debug.LogWarning("GameOverScreen: no element named 'game-over-screen' in the GameUI UXML.");
                return;
            }
            tiles = root.Q("game-over-tiles");
            titleLabel = root.Q<Label>("game-over-title");
            messageLabel = root.Q<Label>("game-over-message");
            hintLabel = root.Q<Label>("game-over-hint");

            restartDayButton = root.Q<Button>("game-over-restart-day");
            restartGameButton = root.Q<Button>("game-over-restart-game");
            if (restartDayButton != null) restartDayButton.clicked += RestartDayPressed;
            else Debug.LogWarning("GameOverScreen: no Button named 'game-over-restart-day' in the GameUI UXML.");
            if (restartGameButton != null) restartGameButton.clicked += RestartGamePressed;
            else Debug.LogWarning("GameOverScreen: no Button named 'game-over-restart-game' in the GameUI UXML.");

            if (open) Fill();
        }

        /// <summary>
        /// Opens the screen. result is the day that just failed, or null when it comes back from a save
        /// (then only the day number and the game over count are known).
        /// </summary>
        public void Show(int day, DayResult result, int gameOverCount)
        {
            open = true;
            shownDay = day;
            shownResult = result;
            shownGameOvers = gameOverCount;
            Fill();
        }

        public void Close()
        {
            open = false;
            if (panel != null) panel.AddToClassList("hidden");
        }

        void Fill()
        {
            if (panel == null) return;   // the UI hasn't loaded yet, Bind shows it once it does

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
                    AddTile("FAILED", shownResult.Failed.ToString(), "wrong");
                    AddTile("WENT WELL", shownResult.Passed.ToString(), "best");
                    AddTile("FAILED SHARE", Mathf.RoundToInt(shownResult.FailShare * 100f) + "%", "lost");
                }
                AddTile("GAME OVERS", shownGameOvers.ToString(), "lost");
            }

            panel.RemoveFromClassList("hidden");
        }

        // same tiles as the day summary (summary-tile classes in GameUI.uss)
        void AddTile(string label, string value, string colorClass)
        {
            VisualElement tile = new VisualElement();
            tile.AddToClassList("summary-tile");
            tile.AddToClassList(colorClass);
            Label v = new Label(value);
            v.AddToClassList("tile-value");
            Label l = new Label(label);
            l.AddToClassList("tile-label");
            tile.Add(v);
            tile.Add(l);
            tiles.Add(tile);
        }

        void RestartDayPressed()
        {
            if (!open) return;   // a double click can't restart twice
            Close();
            RestartDayClicked?.Invoke();
        }

        void RestartGamePressed()
        {
            if (!open) return;
            Close();
            RestartGameClicked?.Invoke();
        }
    }
}
