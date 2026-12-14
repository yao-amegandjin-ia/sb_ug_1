using System.Collections.Generic;
using Researchers;

namespace GameLogic
{
    /// <summary>Why a day ended. FirmController.EndDay is given one; the data log writes it as day_end's "reason".</summary>
    public enum DayEndReason
    {
        /// <summary>
        /// anything else (EndDay called without a reason)
        /// </summary>
        Other,
        /// <summary>
        /// the day timer ran out
        /// </summary>
        Timer,
        /// <summary>
        /// every client for the day has come in and left
        /// </summary>
        NoClientsLeft,
        /// <summary>
        /// GAME OVER: at least half of today's requests failed. Interrupts open clients in the log
        /// </summary>
        Failed
    }

    /// <summary>
    /// One level up. FirmController adds it to Today (a DayResult), and DaySummary lists these at the end of the day.
    /// If a researcher jumps two levels at once, one of these is added for each level.
    /// </summary>
    public class ResearcherLevelUp
    {
        /// <summary>Who levelled up.</summary>
        public ResearcherData Researcher;
        /// <summary>Their new level.</summary>
        public int NewLevel;
        /// <summary>
        /// the methodology this level unlocked, 0 if they don't know one for this slot
        /// </summary>
        public int UnlockedMethodologyId;
    }

    /// <summary>
    /// How today went. This is the ONE record of the day: FirmController adds every finished client
    /// (FinishClient) and every level-up (from the ResearchController) to it, and keeps it as FirmController.Today.
    /// The HUD, the Manage Firm panel, the day summary, the game over check and the data log all read it, so they
    /// can never disagree. EndDay checks it: if at least Fail Share For Game Over (0.5 = half) of today's requests
    /// failed, it's a game over instead of the shop and day summary.
    /// </summary>
    /// <remarks>
    /// The counts (Best, Good, Wrong...) aren't stored, they're worked out from the Results list each time they're read.
    /// What counts as a FAILED request is decided in ONE place, IsFailure below, so the game over rule, the game
    /// summary's "incorrect" count and the data log always agree. Change it there if the design changes.
    /// </remarks>
    public class DayResult
    {
        /// <summary>The day these results are for.</summary>
        public int Day;
        /// <summary>
        /// why the day ended (Timer or NoClientsLeft), for the log
        /// </summary>
        public DayEndReason EndReason;

        private readonly List<ClientResult> results = new List<ClientResult>();
        private readonly List<ResearcherLevelUp> levelUps = new List<ResearcherLevelUp>();

        /// <summary>Every client finished today, in the order they finished (the day summary's cards).</summary>
        public IReadOnlyList<ClientResult> Results => results;

        /// <summary>Every level a researcher reached today (the day summary's level-up cards).</summary>
        public IReadOnlyList<ResearcherLevelUp> LevelUps => levelUps;

        /// <summary>
        /// one count per outcome (ClientOutcome in StudyScoring.cs)
        /// </summary>
        public int Best => Count(ClientOutcome.Best);
        /// <summary>Clients with a good match.</summary>
        public int Good => Count(ClientOutcome.Good);
        /// <summary>Clients with a wrong match.</summary>
        public int Wrong => Count(ClientOutcome.Wrong);
        /// <summary>Requests rightly turned away.</summary>
        public int CorrectRejects => Count(ClientOutcome.CorrectReject);
        /// <summary>Requests wrongly turned away.</summary>
        public int WrongRejects => Count(ClientOutcome.WrongReject);
        /// <summary>Clients who ran out of patience.</summary>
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

        /// <summary>Starts an empty result for the day.</summary>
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
