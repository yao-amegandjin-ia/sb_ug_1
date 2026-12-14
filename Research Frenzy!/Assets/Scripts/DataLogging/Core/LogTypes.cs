namespace DataLogging
{
    /// <summary>Why a session ended. Used as session_end's "reason" and the interrupted lines' "interrupted_by".</summary>
    /// <remarks>
    /// LogTypes - the small shared types the log uses: why a session or day ended, and what's in the save at startup.
    /// </remarks>
    public static class EndReason
    {
        /// <summary>
        /// call GameLog.EndSession(EndReason.SaveAndQuit) from a Save &amp; Quit button
        /// </summary>
        public const string SaveAndQuit = "save_and_quit";
        /// <summary>
        /// Editor Stop button / desktop build closed
        /// </summary>
        public const string AppQuit = "app_quit";
        /// <summary>
        /// WebGL: tab closed, refreshed or navigated away
        /// </summary>
        public const string PageClosed = "page_closed";
        /// <summary>
        /// finished the last day (Leave / Play Again on the final screen)
        /// </summary>
        public const string GameComplete = "game_complete";
    }

    /// <summary>What the player picked on the game over screen. Used as game_over_choice's "choice".</summary>
    public static class GameOverChoice
    {
        /// <summary>Play the day again.</summary>
        public const string RestartDay = "restart_day";
        /// <summary>Start a new game.</summary>
        public const string RestartGame = "restart_game";
    }

    /// <summary>What the player clicked on the final screen. Used as final_screen_action's "action".</summary>
    public static class FinalScreenAction
    {
        /// <summary>Opened the link.</summary>
        public const string Link = "link";
        /// <summary>Pressed Leave.</summary>
        public const string Leave = "leave";
        /// <summary>Pressed Play Again.</summary>
        public const string PlayAgain = "play_again";
    }

    /// <summary>What GameInitializer knows about the save when the game starts.</summary>
    public class SessionInfo
    {
        /// <summary>The seed of this playthrough.</summary>
        public int Seed;
        /// <summary>
        /// "api" or "local"
        /// </summary>
        public string SaveSource;
        /// <summary>The day being played.</summary>
        public int Day;
        /// <summary>Money now.</summary>
        public int Money;
        /// <summary>All money earned so far.</summary>
        public int TotalMoneyEarned;
        /// <summary>How many requests have been answered.</summary>
        public int RequestsAnswered;
        /// <summary>How many upgrade levels are owned.</summary>
        public int UpgradesOwned;
        /// <summary>How many researchers are hired.</summary>
        public int ResearchersHired;
    }
}
