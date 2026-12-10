using System.Collections.Generic;

namespace GameDataObjects
{
    /// <summary>
    /// The player's answer to one request: the methodology (step two) and the approach (step one).
    /// MethodId 0 = turned away or lost (no methodology). A save can also hold -1: reserved, not answered yet.
    /// </summary>
    public readonly struct StudyRecord
    {
        /// <summary>The methodology picked, or -1 when not answered.</summary>
        public readonly int MethodId;
        /// <summary>The approach picked.</summary>
        public readonly ResearchApproach Approach;

        /// <summary>Records the player's answer to one request.</summary>
        public StudyRecord(int methodId, ResearchApproach approach)
        {
            MethodId = methodId;
            Approach = approach;
        }

        /// <summary>True if a methodology was picked.</summary>
        public bool IsAnswered => MethodId != -1;
    }

    /// <summary>The player's saved progress. DataManager owns the instance; everything else reads it through PlayerDataReadonly.</summary>
    public class PlayerData
    {
        /// <summary>Money now.</summary>
        public int CurrentMoney { get; set; }

        /// <summary>All money earned this game.</summary>
        public int TotalMoneyEarned { get; set; }
        /// <summary>The day being played, from 1.</summary>
        public int CurrentDay { get; set; }

        /// <summary>
        /// request ID -&gt; what the player answered. One dictionary, so the methodology and the approach of a request
        /// can't get out of step. The save file still has them as two lists ("study_results" and "study_approaches"),
        /// SaveDataMapper splits and joins them
        /// </summary>
        public Dictionary<int, StudyRecord> Studies { get; set; } = new();

        /// <summary>Upgrade level, by upgrade id.</summary>
        public Dictionary<string, int> OwnedUpgrades { get; set; } = new();

        /// <summary>True once the mid-game quiz is done.</summary>
        public bool MidGameQuizTaken { get; set; }

        /// <summary>
        /// how many days ended in a game over. Never rolled back by Restart Day, and kept by
        /// Restart Game when FirmController's "Keep Game Overs On Restart Game" is ticked.
        /// </summary>
        public int GameOverCount { get; set; }

        /// <summary>
        /// true while the player is on the game over screen (a game over was saved, and they
        /// haven't picked Restart Day / Restart Game yet). CONTINUE on the start screen shows the game over screen again.
        /// </summary>
        public bool GameOverPending { get; set; }

        /// <summary>
        /// running totals for the game summary. Client requests (DayResult.IsFailure decides
        /// which are incorrect) and quiz questions (mid-game + final)
        /// </summary>
        public int RequestsCorrect { get; set; }
        /// <summary>Requests handled wrongly.</summary>
        public int RequestsIncorrect { get; set; }
        /// <summary>Quiz answers right.</summary>
        public int QuizCorrect { get; set; }
        /// <summary>Quiz answers wrong.</summary>
        public int QuizIncorrect { get; set; }
    }
}
