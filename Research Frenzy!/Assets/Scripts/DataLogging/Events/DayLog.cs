using System.Collections.Generic;

namespace DataLogging
{
    /// <summary>
    /// The DAY events: a day starting, ending (and why), and the end-of-day save.
    /// Called from FirmController (StartDay, EndDay, SaveGame).
    /// day_result is logged for every day just before day_end (whether it was a game over).
    /// </summary>
    public static class DayLog
    {
        /// <summary>Logs day_start.</summary>
        public static void Started(int day, float dayLength, int clientsPlanned)
        {
            GameLog.Safe(() => GameLog.Emit("day", "day_start", new Dictionary<string, object>
            {
                ["day"] = day,
                ["day_length_seconds"] = LogHelpers.Round(dayLength),
                ["clients_planned"] = clientsPlanned,
                ["timer_mode"] = GameLogic.TimerSettings.LogName(GameLogic.TimerSettings.Mode),
                ["time_multiplier"] = GameLogic.TimerSettings.TimersRun ? GameLogic.TimerSettings.LengthMultiplier : 0f,
            }, force: true));
        }

        /// <summary>
        /// The day's timer ran out with clients still in the firm. Nobody new comes in, and the day ends (day_end,
        /// reason "timer") once the last of them has left.
        /// </summary>
        public static void Closing(int day, int clientsInLab, int clientsNeverCameIn)
        {
            GameLog.Safe(() => GameLog.Emit("day", "day_closing", new Dictionary<string, object>
            {
                ["day"] = day,
                ["clients_in_lab"] = clientsInLab,
                ["clients_never_came_in"] = clientsNeverCameIn,
            }));
        }

        /// <summary>
        /// The day ended. reason is one of DayEndReason. Clients still in the lab are listed (they stay for tomorrow).
        /// With DayEndReason.Failed they're logged as interrupted instead, since a failed day throws them out.
        /// </summary>
        public static void Ended(int day, GameLogic.DayEndReason reason, int money, int totalMoneyEarned)
        {
            GameLog.Safe(() =>
            {
                GameLog.Emit("day", "day_end", new Dictionary<string, object>
                {
                    ["day"] = day,
                    ["reason"] = ReasonText(reason),
                    ["money"] = money,
                    ["total_money_earned"] = totalMoneyEarned,
                    ["clients_still_in_lab"] = ClientVisits.Snapshot(),
                });

                if (reason == GameLogic.DayEndReason.Failed) GameLog.InterruptOpenItems("day_failed");
                GameLog.Flush(true);
            });
        }

        /// <summary>
        /// How the day went, logged for EVERY day just before day_end: every outcome counted, the share that failed,
        /// the game over threshold, and whether it was a game over. Failed requests themselves are logged one by one
        /// already (client_leave, match_answered); this is the day's total and the game over decision.
        /// </summary>
        public static void Result(GameLogic.DayResult result, float failShareForGameOver, bool unhelpedCountAsFailed)
        {
            if (result == null) return;
            GameLog.Safe(() => GameLog.Emit("day", "day_result", new Dictionary<string, object>
            {
                ["day"] = result.Day,
                ["end_reason"] = ReasonText(result.EndReason),
                ["requests_total"] = result.Total,
                ["requests_failed"] = result.Failed,
                ["requests_passed"] = result.Passed,
                ["fail_share"] = System.Math.Round(result.FailShare, 3),
                ["fail_share_for_game_over"] = failShareForGameOver,
                ["best"] = result.Best,
                ["good"] = result.Good,
                ["wrong_method"] = result.Wrong,
                ["correct_rejects"] = result.CorrectRejects,
                ["wrong_rejects"] = result.WrongRejects,
                ["lost"] = result.Lost,
                ["unhelped_at_day_end"] = result.Unhelped,
                ["unhelped_count_as_failed"] = unhelpedCountAsFailed,
                ["game_over"] = result.IsGameOver,
                ["overtime_seconds"] = LogHelpers.Round(result.OvertimeSeconds),
                ["timer_mode"] = GameLogic.TimerSettings.LogName(GameLogic.TimerSettings.Mode),
            }, force: true));
        }

        /// <summary>The end-of-day save finished (or failed).</summary>
        public static void Saved(int day, bool success, string error)
        {
            GameLog.Safe(() => GameLog.Emit("day", "game_saved", new Dictionary<string, object>
            {
                ["day"] = day,
                ["success"] = success,
                ["error"] = error,
            }));
        }

        // the text the log has always used for each reason, so the data stays comparable
        private static string ReasonText(GameLogic.DayEndReason reason)
        {
            switch (reason)
            {
                case GameLogic.DayEndReason.Timer: return "timer";
                case GameLogic.DayEndReason.NoClientsLeft: return "no_clients_left";
                case GameLogic.DayEndReason.Failed: return "failed";
                default: return "other";
            }
        }
    }
}
