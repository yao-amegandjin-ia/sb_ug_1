// DayResult - how today went. This is the ONE record of the day: FirmController adds every finished client
// (TallyResult, from its own ClientResolved event) and every level-up to it, and keeps it as FirmController.Today.
// The HUD, the Manage Firm panel, the day summary, the game over check and the data log all read it, so they
// can never disagree. EndDay checks it: if at least Fail Share For Game Over (0.5 = half) of today's requests
// failed, it's a game over instead of the shop and day summary.
//
// The counts (Best, Good, Wrong...) aren't stored, they're worked out from the Results list each time they're read.
// What counts as a FAILED request is decided in ONE place, IsFailure below, so the game over rule, the game
// summary's "incorrect" count and the data log always agree. Change it there if the design changes.

using System.Collections.Generic;

namespace GameLogic
{
    public class DayResult
    {
        public int Day;
        public string EndReason;   // why the day ended (DayEndReason.Timer / NoClientsLeft), for the log

        private readonly List<ClientResult> results = new List<ClientResult>();
        private readonly List<ResearcherLevelUp> levelUps = new List<ResearcherLevelUp>();

        /// <summary>Every client finished today, in the order they finished (the day summary's cards).</summary>
        public IReadOnlyList<ClientResult> Results => results;

        /// <summary>Every level a researcher reached today (the day summary's level-up cards).</summary>
        public IReadOnlyList<ResearcherLevelUp> LevelUps => levelUps;

        // one count per outcome (ClientOutcome in StudyScoring.cs)
        public int Best => Count(ClientOutcome.Best);
        public int Good => Count(ClientOutcome.Good);
        public int Wrong => Count(ClientOutcome.Wrong);
        public int CorrectRejects => Count(ClientOutcome.CorrectReject);
        public int WrongRejects => Count(ClientOutcome.WrongReject);
        public int Lost => Count(ClientOutcome.Lost);

        /// <summary>Matches where step one (the approach) was right, whatever the methodology.</summary>
        public int RightApproach
        {
            get
            {
                int n = 0;
                foreach (ClientResult r in results)
                    if (r.IsMatch && r.ApproachCorrect) n++;
                return n;
            }
        }

        /// <summary>Money today's clients paid. Every reward in a result was paid, since a request is only answered once.</summary>
        public int Earned
        {
            get
            {
                int total = 0;
                foreach (ClientResult r in results) total += r.Reward;
                return total;
            }
        }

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
        public int Total => results.Count + Unhelped;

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

        /// <summary>Adds one finished client.</summary>
        public void Add(ClientResult result)
        {
            if (result != null) results.Add(result);
        }

        /// <summary>Adds one level a researcher reached.</summary>
        public void Add(ResearcherLevelUp levelUp)
        {
            if (levelUp != null) levelUps.Add(levelUp);
        }

        /// <summary>How many of today's clients ended with this outcome.</summary>
        public int Count(ClientOutcome outcome)
        {
            int n = 0;
            foreach (ClientResult r in results)
                if (r.Outcome == outcome) n++;
            return n;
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
