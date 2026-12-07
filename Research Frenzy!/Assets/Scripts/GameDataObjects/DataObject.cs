using System.Collections.Generic;

namespace GameDataObjects
{
    /// <summary>
    /// The player's answer to one request: the methodology (step two) and the approach (step one).
    /// MethodId 0 = turned away or lost (no methodology). A save can also hold -1: reserved, not answered yet.
    /// </summary>
    public readonly struct StudyRecord
    {
        public readonly int MethodId;
        public readonly ResearchApproach Approach;

        public StudyRecord(int methodId, ResearchApproach approach)
        {
            MethodId = methodId;
            Approach = approach;
        }

        public bool IsAnswered => MethodId != -1;
    }

    public class PlayerData
    {
        public int CurrentMoney { get; set; }

        public int TotalMoneyEarned { get; set; }
        public int CurrentDay { get; set; }

        // request ID -> what the player answered. One dictionary, so the methodology and the approach of a request
        // can't get out of step. The save file still has them as two lists ("study_results" and "study_approaches"),
        // SaveDataMapper splits and joins them
        public Dictionary<int, StudyRecord> Studies { get; set; } = new();

        public Dictionary<string, int> OwnedUpgrades { get; set; } = new();

        public bool MidGameQuizTaken { get; set; }

        // how many days ended in a game over. Never rolled back by Restart Day, and kept by
        // Restart Game when FirmController's "Keep Game Overs On Restart Game" is ticked.
        public int GameOverCount { get; set; }

        // true while the player is on the game over screen (a game over was saved, and they
        // haven't picked Restart Day / Restart Game yet). CONTINUE on the start screen shows the game over screen again.
        public bool GameOverPending { get; set; }

        // running totals for the game summary. Client requests (DayResult.IsFailure decides
        // which are incorrect) and quiz questions (mid-game + final)
        public int RequestsCorrect { get; set; }
        public int RequestsIncorrect { get; set; }
        public int QuizCorrect { get; set; }
        public int QuizIncorrect { get; set; }
    }
}
