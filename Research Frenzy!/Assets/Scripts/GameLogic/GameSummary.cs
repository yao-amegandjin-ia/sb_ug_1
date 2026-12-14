namespace GameLogic
{
    /// <summary>
    /// The numbers on the game summary screen after the final quiz. FirmController.GetGameSummary()
    /// fills one in from the save data, so it's the same whether the game was played in one sitting or carried on
    /// from a save. A plain class with no Unity objects, so the screen, the data log and a test can all use it.
    /// </summary>
    public class GameSummary
    {
        /// <summary>Client requests answered right over the whole game </summary>
        public int RequestsCorrect;
        /// <summary>Client requests that failed over the whole game. Days that ended in a game over were replayed,
        /// so only the replay's answers count here (the game over itself is counted in GameOvers).</summary>
        public int RequestsIncorrect;

        /// <summary>Questions answered right in the mid-game quiz + the final quiz.</summary>
        public int QuizCorrect;
        /// <summary>Questions answered wrong in both quizzes.</summary>
        public int QuizIncorrect;

        /// <summary>How many times a day ended in a game over.</summary>
        public int GameOvers;

        /// <summary>Every dollar earned over the game (studies, rejects, quizzes), before anything was spent. The score.</summary>
        public int TotalMoneyEarned;

        /// <summary>Money left at the end, after upgrades and hires.</summary>
        public int MoneyLeft;
    }
}