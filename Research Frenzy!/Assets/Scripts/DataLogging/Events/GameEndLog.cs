using System.Collections.Generic;
using GameLogic;

namespace DataLogging
{
    /// <summary>
    /// The events for how a game ends: a game over (and what the player picked after it), winning,
    /// and the buttons on the final screen. Called from FirmController (game over, restart, win) and UIInitializer
    /// (final screen). Each one is listed in the Data Logging Guide (DATA_LOGGING.md).
    /// </summary>
    /// <remarks>
    /// A failed day logs, in order:
    ///   day_result (game_over true)  -&gt;  client_interrupted for anyone still in the lab (interrupted_by "day_failed")
    ///   -&gt; day_end (reason "failed")  -&gt;  game_over  -&gt;  game_saved  -&gt;  later: game_over_choice
    /// </remarks>
    public static class GameEndLog
    {
        /// <summary>
        /// The day ended in a game over. Logged after the game was rolled back to the start of the day,
        /// so money_after_rollback is what the player has when they restart the day.
        /// </summary>
        public static void GameOver(DayResult result, int gameOverCount, int moneyAfterRollback)
        {
            if (result == null) return;
            GameLog.Safe(() => GameLog.Emit("game", "game_over", new Dictionary<string, object>
            {
                ["day"] = result.Day,
                ["requests_total"] = result.Total,
                ["requests_failed"] = result.Failed,
                ["fail_share"] = System.Math.Round(result.FailShare, 3),
                ["game_over_count"] = gameOverCount,   // including this one
                ["money_after_rollback"] = moneyAfterRollback,
            }, force: true));
        }

        /// <summary>The player picked Restart Day or Restart Game (GameOverChoice) on the game over screen.</summary>
        public static void Choice(int day, string choice, int gameOverCount)
        {
            GameLog.Safe(() => GameLog.Emit("game", "game_over_choice", new Dictionary<string, object>
            {
                ["day"] = day,
                ["choice"] = choice,
                ["game_over_count"] = gameOverCount,
            }, force: true));
        }

        /// <summary>The final quiz is done and the game is won. Everything on the game summary screen.</summary>
        public static void GameWon(GameSummary summary, int totalDays)
        {
            if (summary == null) return;
            GameLog.Safe(() => GameLog.Emit("game", "game_won", new Dictionary<string, object>
            {
                ["total_days"] = totalDays,
                ["requests_correct"] = summary.RequestsCorrect,
                ["requests_incorrect"] = summary.RequestsIncorrect,
                ["quiz_correct"] = summary.QuizCorrect,
                ["quiz_incorrect"] = summary.QuizIncorrect,
                ["game_over_count"] = summary.GameOvers,
                ["score_total_money_earned"] = summary.TotalMoneyEarned,
                ["money_left"] = summary.MoneyLeft,
            }, force: true));
        }

        /// <summary>A button on the final screen (FinalScreenAction). url is the link that was opened, if any.</summary>
        public static void FinalScreen(string action, string url)
        {
            GameLog.Safe(() => GameLog.Emit("game", "final_screen_action", new Dictionary<string, object>
            {
                ["action"] = action,
                ["url"] = url,
            }, force: true));
        }
    }
}
