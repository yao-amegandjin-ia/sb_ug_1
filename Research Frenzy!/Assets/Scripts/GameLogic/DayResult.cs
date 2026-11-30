// DayResult - how today went, counted while the day is played. FirmController fills one in for every day
// (TallyResult, from its own ClientResolved event) and checks it in EndDay: if at least Fail Share For Game Over
// (0.5 = half) of today's requests failed, it's a game over instead of the shop and day summary.
//
// What counts as a FAILED request is decided in ONE place, IsFailure below, so the game over rule, the game
// summary's "incorrect" count and the data log always agree. Change it there if the design changes.

namespace GameLogic
{
    public class DayResult
    {
        public int Day;
        public string EndReason;   // why the day ended (DayEndReason.Timer / NoClientsLeft), for the log

        // one count per outcome (ClientOutcome in StudyScoring.cs)
        public int Best;
        public int Good;
        public int Wrong;
        public int CorrectRejects;
        public int WrongRejects;
        public int Lost;

        /// <summary>
        /// Clients nobody finished helping when the day ended: still at the entrance, in the waiting room,
        /// following the player, or still in the queue outside. Counted as failed when FirmController's
        /// "Count Unhelped As Failed" is ticked (so a player can't dodge a game over by doing nothing).
        /// Clients sent home with "come back tomorrow" are not today's requests any more, so they aren't counted.
        /// </summary>
        public int Unhelped;
        
        /// <summary>Seconds the day went on after the timer ran out, waiting for the last clients to leave (0 if it didn't).</summary>
        public float OvertimeSeconds;

        /// <summary>True when this day was a game over. Set by FirmController.EndDay.</summary>
        public bool IsGameOver;

        /// <summary>Every request that counts for today.</summary>
        public int Total => Best + Good + Wrong + CorrectRejects + WrongRejects + Lost + Unhelped;

        /// <summary>Requests that went wrong today.</summary>
        public int Failed => Wrong + WrongRejects + Lost + Unhelped;

        /// <summary>Requests that went right (or good enough) today.</summary>
        public int Passed => Total - Failed;

        /// <summary>0 to 1. 0.5 = half of today's requests failed. 0 when there were no requests.</summary>
        public float FailShare => Total > 0 ? (float)Failed / Total : 0f;

        public DayResult(int day)
        {
            Day = day;
        }

        /// <summary>Counts one finished client.</summary>
        public void Add(ClientOutcome outcome)
        {
            switch (outcome)
            {
                case ClientOutcome.Best: Best++; break;
                case ClientOutcome.Good: Good++; break;
                case ClientOutcome.Wrong: Wrong++; break;
                case ClientOutcome.CorrectReject: CorrectRejects++; break;
                case ClientOutcome.WrongReject: WrongRejects++; break;
                case ClientOutcome.Lost: Lost++; break;
            }
        }

        /// <summary>
        /// THE rule for a failed request: a wrong methodology, turning away a request that could be researched,
        /// or the client leaving before they were helped. A GOOD (not best) methodology is not a failure, and
        /// neither is a wrong approach with a best/good methodology (the day summary already marks those).
        /// </summary>
        public static bool IsFailure(ClientOutcome outcome)
        {
            return outcome == ClientOutcome.Wrong ||
                   outcome == ClientOutcome.WrongReject ||
                   outcome == ClientOutcome.Lost;
        }
    }
}
