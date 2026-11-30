// LogTypes - the small shared types the log uses: why a session or day ended, and what's in the save at startup.

namespace DataLogging
{
    /// <summary>Why a session ended. Used as session_end's "reason" and the interrupted lines' "interrupted_by".</summary>
    public static class EndReason
    {
        public const string SaveAndQuit = "save_and_quit";   // call GameLog.EndSession(EndReason.SaveAndQuit) from a Save & Quit button
        public const string AppQuit = "app_quit";            // Editor Stop button / desktop build closed
        public const string PageClosed = "page_closed";      // WebGL: tab closed, refreshed or navigated away
        public const string GameComplete = "game_complete";  // finished the last day (Leave / Play Again on the final screen)
    }

    /// <summary>Why a day ended. Used as day_end's "reason".</summary>
    public static class DayEndReason
    {
        public const string Timer = "timer";                     // the day timer ran out
        public const string NoClientsLeft = "no_clients_left";   // every client for the day has come in
        public const string Failed = "failed";                   // GAME OVER: at least half of today's requests failed. Interrupts open clients
    }
    
    /// <summary>What the player picked on the game over screen. Used as game_over_choice's "choice".</summary>
    public static class GameOverChoice
    {
        public const string RestartDay = "restart_day";
        public const string RestartGame = "restart_game";
    }

    /// <summary>What the player clicked on the final screen. Used as final_screen_action's "action".</summary>
    public static class FinalScreenAction
    {
        public const string Link = "link";
        public const string Leave = "leave";
        public const string PlayAgain = "play_again";
    }

    /// <summary>What GameInitializer knows about the save when the game starts.</summary>
    public class SessionInfo
    {
        public int Seed;
        public string SaveSource;          // "api" or "offline"
        public int Day;
        public int Money;
        public int TotalMoneyEarned;
        public int RequestsAnswered;
        public int UpgradesOwned;
        public int ResearchersHired;
    }
}
