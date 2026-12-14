using GameDataObjects;
using Researchers;
using UnityEngine;
using Clients;

namespace GameLogic
{
    /// <summary>
    /// One research session: who, what was picked, how it was graded and what it will pay.
    /// A plain class (not a MonoBehaviour), it's only data that the ResearchController holds on to.
    /// </summary>
    /// <remarks>
    /// ResearchSession - one client working with one researcher, from MATCH until the player collects the result.
    /// ResearchController keeps one of these per client that is with a researcher (or waiting to be collected).
    /// The grade and the money are worked out when MATCH is pressed and kept here, so collecting later just pays
    /// what was already decided. The timer itself lives in ClientData (like the patience timer) and is ticked by Client.
    ///   speed   -&gt; Duration: higher speed = shorter session
    ///   quality -&gt; Reward:   higher quality = more money
    /// Speed uses ResearcherData.GetAdjustedDuration.
    /// Quality is NOT a straight multiplier: each level above 1 adds a bonus,
    /// set on FirmController as "Quality Bonus Per Level" (0.25): quality 1 = x1, 2 = x1.25, 3 = x1.5.
    /// </remarks>
    public class ResearchSession
    {
        /// <summary>
        /// the body in the lab (the client stands next to the researcher)
        /// </summary>
        public Client Client;
        /// <summary>
        /// the researcher's body. Can become null if they're removed
        /// </summary>
        public Researcher Researcher;
        /// <summary>
        /// kept separately so the data is still there if the body is gone
        /// </summary>
        public ResearcherData ResearcherData;
        /// <summary>
        /// step one pick
        /// </summary>
        public ResearchApproach Approach;
        /// <summary>
        /// step two pick
        /// </summary>
        public int MethodologyId;
        /// <summary>
        /// graded at MATCH time
        /// </summary>
        public MatchGrade Grade;
        /// <summary>
        /// from the Match Rewards table, before quality
        /// </summary>
        public int BaseReward;
        /// <summary>
        /// after quality. 0 stays 0, so a wrong match still pays nothing
        /// </summary>
        public int Reward;
        /// <summary>
        /// seconds, after speed
        /// </summary>
        public float Duration;
        /// <summary>XP the researcher gets when it's collected.</summary>
        public int Experience;

        /// <summary>
        /// How long a session with this researcher lasts. baseSeconds is FirmController's "Base Research Seconds" (20).
        /// ResearcherData.GetAdjustedDuration divides by speed: speed 1 = 20s, speed 2 = 10s, speed 3 = about 6.7s.
        /// </summary>
        public static float DurationFor(ResearcherData researcher, float baseSeconds)
        {
            return researcher != null ? researcher.GetAdjustedDuration(baseSeconds) : baseSeconds;
        }

        /// <summary>
        /// How much the researcher's quality multiplies the money: 1 + bonusPerLevel for every level above 1.
        /// With bonusPerLevel 0.25: quality 1 = 1, quality 2 = 1.25, quality 3 = 1.5.
        /// </summary>
        public static float QualityMultiplier(ResearcherData researcher, float bonusPerLevel)
        {
            int quality = researcher != null ? researcher.Quality : 1;
            return 1f + bonusPerLevel * Mathf.Max(0, quality - 1);
        }

        /// <summary>
        /// The money for a match after quality, rounded to whole dollars. $100 at quality 2 = $125, at quality 3 = $150.
        /// 0 stays 0, so a wrong match still pays nothing.
        /// </summary>
        public static int RewardFor(int baseReward, float qualityMultiplier)
        {
            if (baseReward <= 0) return 0;
            // FloorToInt(x + 0.5) always rounds .5 up ($62.50 -> $63). Mathf.RoundToInt would round .5 to the nearest even number
            return Mathf.FloorToInt(baseReward * qualityMultiplier + 0.5f);
        }
    }
}
