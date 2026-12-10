using Bootstrap;
using GameLogic;
using Interfaces;
using System.Collections.Generic;
using UI.ClientScreens;
using UI.HUDScreens;
using UnityEngine;
using UnityEngine.SceneManagement;
using DataLogging;
using GameDataObjects;
using GameLogic.Controllers;

namespace UI
{
    /// <summary>
    /// Goes on the UIRoot object in the UI scene.
    /// the bootstrap SceneLoader looks for one ISceneInitializable per scene and calls InitializeScene on it,
    /// so this is where the UI gets access to the game systems (data manager etc).
    ///   day ends -&gt; shop (upgrades + hire) -&gt; DAY SUMMARY button -&gt; day summary -&gt; Continue -&gt; (day 4: mid-game quiz) -&gt; next day.
    /// The shop's close button opens the summary (ShopScreen.ClosedAtDayEnd -&gt; OnShopClosedAtDayEnd).
    /// After the last day there's no shop: the summary opens straight away, then the final quiz.
    /// the summary's SAVE &amp; CONTINUE / SAVE &amp; QUIT save the game first. A save is made AT the day summary,
    /// so CONTINUE on the start screen carries on from that point: AfterDaySummary below, the same as pressing
    /// SAVE &amp; CONTINUE. SAVE &amp; QUIT reloads the game, which brings back the start screen.
    /// GAME OVER: a failed day (FirmController.DayFailed) opens the game over screen instead of the shop and summary.
    ///   RESTART DAY -&gt; FirmController.RestartDay. RESTART GAME -&gt; the start screen's researcher pick -&gt; a new game.
    ///   CONTINUE on the start screen goes back to the game over screen if the save was made there.
    /// </summary>
    public class UIInitializer : MonoBehaviour, ISceneInitializable
    {
        [SerializeField] private ModalScreen[] screensToClose;
        private DaySummary daySummary;
        private ManageFirmPanel manageFirm;
        private GameOverScreen gameOver;
        private GameSummaryScreen gameSummary;
        private FinalScreen finalScreen;

        private QuizScreen quiz;
        /// <summary>The GameUI object.</summary>
        public GameObject UI;
        /// <summary>The shop object.</summary>
        public GameObject shopUI;

        private FirmController connectedFirm;
        private HUD hud;

        private ShopScreen shop;
        private StartScreen startScreen;
        private GameSystems systems;
        private int summaryDay = -1;   // the day whose summary opens when the shop closes, -1 = none

        /// <summary>
        /// the persistent systems, once the bootstrap has handed them over. null before that
        /// </summary>
        public GameSystems Systems => systems;

        /// <inheritdoc/>
        public void InitializeScene(GameSystems gameSystems)
        {
            systems = gameSystems;
            Debug.Log("UI scene initialized");
            daySummary = UI.GetComponent<DaySummary>();
            quiz = UI.GetComponent<QuizScreen>();
            hud = UI.GetComponent<HUD>();
            shop = shopUI.GetComponent<ShopScreen>();
            startScreen = UI.GetComponent<StartScreen>();
            manageFirm = UI.GetComponent<ManageFirmPanel>();
            gameOver = UI.GetComponent<GameOverScreen>();
            gameSummary = UI.GetComponent<GameSummaryScreen>();
            finalScreen = UI.GetComponent<FinalScreen>();
            if (gameOver == null || gameSummary == null || finalScreen == null)
                Debug.LogWarning("UIInitializer: add GameOverScreen, GameSummaryScreen and FinalScreen to the GameUI object.");
            hud.Initialize(gameSystems);
            shop.Initialize(gameSystems);
            manageFirm.Initialize(gameSystems.DataManager);
        }

        /// <summary>
        /// the lab scene's FirmController, once it's loaded. All the UI events are subscribed here
        /// </summary>
        public void SendFirm(FirmController firm)
        {
            DisconnectFirm();

            connectedFirm = firm;

            // every screen gets the firm here, once, instead of searching the scenes for it
            shop.Initialize(firm);
            hud.Initialize(firm);   // the day summary too
            manageFirm.Initialize(firm);
            quiz.Initialize(firm);
            TimerOptionsPanel timerOptions = UI.GetComponent<TimerOptionsPanel>();
            if (timerOptions != null) timerOptions.Initialize(firm);
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (ModalScreen screen in root.GetComponentsInChildren<ModalScreen>(true))
                    screen.Connect(firm);

            if (connectedFirm == null) return;

            startScreen.GameStarted += connectedFirm.OnGameStarted;
            startScreen.ContinueRequested += OnContinueRequested;
            connectedFirm.DayEnded += OnDayEnded;
            daySummary.Closed += OnSummaryClosed;
            daySummary.QuitRequested += OnSaveAndQuit;
            quiz.Finished += OnQuizFinished;
            shop.ClosedAtDayEnd += OnShopClosedAtDayEnd;
            connectedFirm.DayFailed += OnDayFailed;
            if (gameOver != null)
            {
                gameOver.RestartDayClicked += OnRestartDay;
                gameOver.RestartGameClicked += OnRestartGame;
            }
            if (gameSummary != null) gameSummary.Closed += OnGameSummaryClosed;
            if (finalScreen != null)
            {
                finalScreen.LinkClicked += OnFinalLinkClicked;
                finalScreen.LeaveClicked += OnFinalLeave;
                finalScreen.PlayAgainClicked += OnPlayAgain;
            }

            // the save loaded before the scenes did, so the start screen can now show CONTINUE
            startScreen.ShowSaveOptions(connectedFirm.HasSavedGame,
                $"Saved after day {connectedFirm.CurrentDay} of {connectedFirm.TotalDays}");
        }

        // CONTINUE on the start screen. The researchers and upgrades go back in the lab, then the game carries on
        // from the day summary where it was saved
        private void OnContinueRequested()
        {
            if (connectedFirm == null) return;
            connectedFirm.ContinueSavedGame();

            if (connectedFirm.GameOverPending)
            {
                gameOver?.Show(connectedFirm.CurrentDay, null, connectedFirm.GameOverCount);
                return;
            }
            AfterDaySummary();
        }

        // Closes the data log session, then reloads the Bootstrap scene, which
        // loads the save again and shows the start screen (with CONTINUE). Reloading is the same in the Editor, a desktop
        // build and WebGL: a browser game can't close its own tab, so "quit" means back to the start screen.
        private void OnSaveAndQuit(int day)
        {
            GameLog.EndSession(EndReason.SaveAndQuit);   // DATA LOG: session_end (save_and_quit)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        }

        // async, because the mid-game quiz saves before the next day starts
        private async void OnQuizFinished(QuizType type, List<QuizAnswer> answers)
        {
            if (connectedFirm == null) return;
            int correct = 0;
            foreach (QuizAnswer answer in answers)
                if (answer != null && answer.IsCorrect()) correct++;
            connectedFirm.RecordQuizResults(correct, answers.Count - correct);

            if (type == QuizType.MidGame)
            {
                // remembered in the save, so carrying on from the day 4 save doesn't ask the quiz again.
                // await: the save has to finish BEFORE NextDay changes the day number
                connectedFirm.MarkMidGameQuizTaken();
                await connectedFirm.SaveGame();
                connectedFirm.NextDay();
            }
            else
            {
                // end of the game
                connectedFirm.DeleteSaveInBackground();

                GameSummary summary = connectedFirm.WinGame();   // DATA LOG: game_won
                if (gameSummary != null) gameSummary.Show(summary, connectedFirm.TotalDays);
                else finalScreen?.Open();
            }
        }

        private void OnSummaryClosed(int day)
        {
            AfterDaySummary();
        }

        // what comes after a day summary. Used by SAVE & CONTINUE and by
        // CONTINUE on the start screen (a save is always made at a day summary)
        private void AfterDaySummary()
        {
            if (connectedFirm == null) return;

            if (connectedFirm.IsMidDay && !connectedFirm.MidGameQuizTaken)
            {
                Debug.Log("Mid Day - place mid survey");
                quiz.Open(QuizType.MidGame);
            }
            else if (connectedFirm.IsLastDay)
            {
                // TODO: final survey + leaderboard go here
                Debug.Log("Last day done - final survey would go here");
                quiz.Open(QuizType.PostGame);
            }
            else
            {
                connectedFirm.NextDay();
            }
        }

        private void OnDayEnded(int day)
        {
            CloseOpenScreens();

            if (connectedFirm == null || connectedFirm.IsLastDay || shop == null)
            {
                daySummary.Show(day);   // Show this after everything else has closed.
                return;
            }
            summaryDay = day;
            shop.OpenAtDayEnd(day);
        }

        // the day failed: close whatever is open (same as a normal day end), but no shop and no day summary
        private void OnDayFailed(DayResult result)
        {
            CloseOpenScreens();
            if (shop != null && shop.IsOpen) shop.Close();
            summaryDay = -1;

            gameOver?.Show(result.Day, result, connectedFirm != null ? connectedFirm.GameOverCount : 0);
        }

        // the popups, and every GameUI panel that's open (codex, manage firm, the quiz...)
        private void CloseOpenScreens()
        {
            foreach (ModalScreen screen in screensToClose)
            {
                if (screen != null)
                    screen.Close();
            }
            foreach (GamePanel panel in UI.GetComponents<GamePanel>())
                panel.Close();   // does nothing to a panel that's already closed
        }

        private void OnRestartDay()
        {
            connectedFirm?.RestartDay();
        }

        // back to the researcher pick. START DAY 1 then runs FirmController.OnGameStarted, like any new game
        private void OnRestartGame()
        {
            if (connectedFirm == null) return;
            connectedFirm.PrepareRestartGame();
            startScreen.ShowNewGame();
        }

        private void OnGameSummaryClosed()
        {
            finalScreen?.Open();
        }

        private void OnFinalLinkClicked(string url)
        {
            GameEndLog.FinalScreen(FinalScreenAction.Link, url);   // DATA LOG: final_screen_action (link)
        }

        // LEAVE: opens the Leave URL if one is set on FinalScreen, then quits (desktop) or goes back to the title
        // screen (WebGL and the Editor, where the game can't close itself)
        private void OnFinalLeave()
        {
            string url = finalScreen != null ? finalScreen.LeaveUrl : "";
            GameEndLog.FinalScreen(FinalScreenAction.Leave, url);   // DATA LOG: final_screen_action (leave)
            GameLog.EndSession(EndReason.GameComplete);              // DATA LOG: session_end (game_complete)

            if (!string.IsNullOrWhiteSpace(url)) Application.OpenURL(url.Trim());
#if !UNITY_EDITOR && !UNITY_WEBGL
            Application.Quit();
#else
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
#endif
        }

        private void OnPlayAgain()
        {
            GameEndLog.FinalScreen(FinalScreenAction.PlayAgain, null);   // DATA LOG: final_screen_action (play_again)
            GameLog.EndSession(EndReason.GameComplete);                   // DATA LOG: session_end (game_complete)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        }

        private void OnShopClosedAtDayEnd()
        {
            if (summaryDay < 0) return;
            int day = summaryDay;
            summaryDay = -1;
            daySummary.Show(day);
        }

        private void DisconnectFirm()
        {
            if (connectedFirm == null) return;

            if (startScreen != null)
            {
                startScreen.GameStarted -= connectedFirm.OnGameStarted;
                startScreen.ContinueRequested -= OnContinueRequested;
            }

            if (daySummary != null)
            {
                daySummary.Closed -= OnSummaryClosed;
                daySummary.QuitRequested -= OnSaveAndQuit;
            }

            if (quiz != null)
                quiz.Finished -= OnQuizFinished;

            if (shop != null)
                shop.ClosedAtDayEnd -= OnShopClosedAtDayEnd;

            connectedFirm.DayFailed -= OnDayFailed;
            if (gameOver != null)
            {
                gameOver.RestartDayClicked -= OnRestartDay;
                gameOver.RestartGameClicked -= OnRestartGame;
            }
            if (gameSummary != null) gameSummary.Closed -= OnGameSummaryClosed;
            if (finalScreen != null)
            {
                finalScreen.LinkClicked -= OnFinalLinkClicked;
                finalScreen.LeaveClicked -= OnFinalLeave;
                finalScreen.PlayAgainClicked -= OnPlayAgain;
            }

            connectedFirm.DayEnded -= OnDayEnded;
            connectedFirm = null;
        }

        private void OnDestroy()
        {
            DisconnectFirm();
        }
    }
}
