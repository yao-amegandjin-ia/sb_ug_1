using System;
using System.Collections.Generic;
using System.Linq;
using Clients;
using DataLogging;
using GameDataObjects;
using Researchers;
using UnityEngine;

namespace GameLogic.Controllers
{
    /// <summary>Research sessions and researcher XP. A plain class, FirmController owns it.</summary>
    /// <remarks>
    /// ResearchController - everything from MATCH until the client leaves with their result:
    /// grading the match, the research session and its timer, collecting the result, and the researcher's XP and levels.
    /// FirmController makes one, and the match screen reaches it as FirmController.Research.
    ///   MATCH            -&gt; StartResearch: grade both steps, work out the money and XP, start the session
    ///   timer runs out   -&gt; HandleResearchFinished (ClientController passes the client's event on): the client waits to be collected
    ///   player clicks    -&gt; CollectResearch: pay (through FirmController.FinishClient), give the XP, the client leaves
    ///   the day ends     -&gt; WrapUpForDayEnd: every session still going is finished and collected for the player
    /// </remarks>
    public class ResearchController
    {
        /// <summary>The numbers ResearchController needs from FirmController's Inspector.</summary>
        public struct Settings
        {
            /// <summary>Money for each match grade.</summary>
            public MatchTable Rewards;
            /// <summary>XP for each match grade.</summary>
            public MatchTable Experience;
            /// <summary>Research time at speed level 0.</summary>
            public float BaseResearchSeconds;
            /// <summary>Extra reward share per quality level.</summary>
            public float QualityBonusPerLevel;
        }

        private readonly Settings settings;
        private readonly ClientController clients;
        private readonly ResearcherGenerator researcherGenerator;   // only for the data log (who else could have done it)
        private readonly Action<ClientResult> finishClient;         // FirmController.FinishClient
        private readonly Action<ResearcherLevelUp> leveledUp;       // FirmController adds it to Today

        // every client with a researcher or waiting to be collected, keyed by their data
        private readonly Dictionary<ClientData, ResearchSession> sessions = new();

        // why a session is being ended before its timer ("day_end" or "debug_skip_day"). null = the timer ran out.
        // Only set inside FinishEarly, for the data log
        private string endedEarlyBy;

        /// <summary>MATCH was pressed and a research session started (the HUD's ONGOING goes up).</summary>
        public event Action<ResearchSession> ResearchStarted;

        /// <summary>Built by FirmController.InitializeScene.</summary>
        public ResearchController(Settings settings, ClientController clients, ResearcherGenerator researcherGenerator,
                            Action<ClientResult> finishClient, Action<ResearcherLevelUp> leveledUp)
        {
            this.settings = settings;
            this.clients = clients ?? throw new ArgumentNullException(nameof(clients));
            this.researcherGenerator = researcherGenerator;
            this.finishClient = finishClient;
            this.leveledUp = leveledUp;
        }

        /// <summary>Clients with a researcher right now, or waiting to be collected (the HUD's ONGOING).</summary>
        public int ActiveCount => sessions.Count;

        /// <summary>How many of this researcher's methods can be used: one per level. The match screen greys out the rest.</summary>
        public int UnlockedMethodCount(ResearcherData researcher)
        {
            return researcher != null ? researcher.UnlockedMethodCount : 0;
        }

        // ---------- MATCH ----------

        /// <summary>
        /// MATCH. Grades both steps (the approach, then the methodology), works out the money (Match Rewards table,
        /// then the researcher's quality) and starts a research session. The researcher and the client are busy
        /// until the timer ends; the length is Base Research Seconds shortened by the researcher's speed.
        /// </summary>
        public MatchGrade StartResearch(Client client, Researcher researcher, ResearchApproach approach, int methodologyId)
        {
            if (!client || !researcher) return new MatchGrade(false, StudyOutcome.Wrong);

            ResearcherData researcherData = researcher.Data;

            if (!researcherData.CanUseMethodology(methodologyId))
            {
                Debug.LogWarning($"{researcherData.Name} hasn't unlocked {MethodLibrary.GetName(methodologyId)} yet (level {researcherData.Level}).");
                return new MatchGrade(false, StudyOutcome.Wrong);
            }

            RequestData request = client.Data.Request;
            MatchGrade grade = StudyScoring.Grade(request, approach, methodologyId);   // methodology IDs come from the methodologies spreadsheet
            int baseReward = settings.Rewards.For(grade);
            int experience = settings.Experience.For(grade);

            float duration = ResearchSession.DurationFor(researcherData, settings.BaseResearchSeconds);
            float qualityMultiplier = ResearchSession.QualityMultiplier(researcherData, settings.QualityBonusPerLevel);   // 1 / 1.25 / 1.5 by default
            int reward = ResearchSession.RewardFor(baseReward, qualityMultiplier);

            // DATA LOG: worked out before the client is assigned
            List<object> possibleResearchers = AnswerLog.FindCorrectResearchers(request, researcherGenerator.GetHiredResearchers());

            // the researcher is now Busy until the player collects the result (CollectResearch).
            if (!researcherData.AssignClient(client.Data.Id))
            {
                Debug.LogWarning($"{researcherData.Name} couldn't take {client.Data.Name} (state: {researcherData.CurrentState}).");
                return grade;
            }

            ResearchSession session = new ResearchSession
            {
                Client = client,
                Researcher = researcher,
                ResearcherData = researcherData,
                Approach = approach,
                MethodologyId = methodologyId,
                Grade = grade,
                BaseReward = baseReward,
                Reward = reward,
                Duration = duration,
                Experience = experience
            };
            sessions[client.Data] = session;

            Debug.Log($"{client.Data.Name} matched with {researcherData.Name}: {approach} / {MethodLibrary.GetName(methodologyId)} ({grade}). " +
                      $"Research takes {duration:0.#}s, pays ${reward} (base ${baseReward} x {qualityMultiplier:0.##} for quality {researcherData.Quality}), " +
                      $"+{experience} XP.");

            // DATA LOG: match_answered (AnswerLog), then client_matched (ClientLog: greeting stops / researcher starts)
            AnswerLog.MatchAnswered(client.Data, researcherData, approach, methodologyId, grade, reward, possibleResearchers);
            ClientLog.Matched(client.Data, researcherData, grade, reward, duration);

            // the client stops following and stays by the researcher.
            // StopFollowing also frees the "one client at a time" slot, so the player can take on the next client
            clients.StopFollowing(client);
            client.Data.StartResearch(researcherData.Id, methodologyId, duration);   // state -> Assisted, the timer starts
            // walk over and stand beside the researcher for the session. This has to come AFTER
            // StartResearch: the state change to Assisted clears the client's walk target (Client.OnStateChanged)
            client.WalkToResearcher(researcher);

            ResearchStarted?.Invoke(session);
            return grade;
        }

        // ---------- the timer ran out ----------

        /// <summary>
        /// The research timer ran out (ClientController passes on the client's OnResearchFinished).
        /// The client waits for the player to collect the result. The researcher stays Busy until then.
        /// </summary>
        public void HandleResearchFinished(Client client)
        {
            if (!client || !sessions.TryGetValue(client.Data, out ResearchSession session)) return;

            Debug.Log($"{session.ResearcherData.Name} finished with {client.Data.Name}. Click the client to collect.");

            // DATA LOG: research_finished (researcher stops / post-research wait starts).
            // endedBy is "timer" normally, "day_end" when EndDay cut the session short, "debug_skip_day" from DebugSkipDay
            ClientLog.ResearchFinished(client.Data, session.ResearcherData, endedEarlyBy ?? "timer");

            // the "done" sound only when the timer really ran out, not for every session cut short at the end of the day
            if (endedEarlyBy == null) client.PlayResearchDoneSound();
        }

        // ends a session before its timer. HandleResearchFinished runs inside FinishResearch (through its event)
        private void FinishEarly(Client client, string endedBy)
        {
            endedEarlyBy = endedBy;
            try
            {
                client.Data.FinishResearch();
            }
            finally
            {
                endedEarlyBy = null;
            }
        }

        // ---------- collecting ----------

        /// <summary>True when this client's research is done and the player can collect it.</summary>
        public bool CanCollect(Client client)
        {
            return client && client.Data.IsReadyToCollect && sessions.ContainsKey(client.Data);
        }

        /// <summary>
        /// The player clicked a client whose research is done: pays the reward worked out at MATCH (0 if the match
        /// was wrong), saves {request ID : methodology ID}, frees the researcher, and the client leaves.
        /// </summary>
        public void CollectResearch(Client client) => Collect(client, autoCollected: false);

        // autoCollected is only for the data log: true when the game collected it for the player (day end, skip day)
        private void Collect(Client client, bool autoCollected)
        {
            if (!CanCollect(client)) return;

            ResearchSession session = sessions[client.Data];
            sessions.Remove(client.Data);

            GiveExperience(session, client.Data);
            Debug.Log($"Collected {client.Data.Name}'s research: +${session.Reward}, {session.ResearcherData.Name} +{session.Experience} XP " +
                      $"(now {session.ResearcherData.Experience} XP, level {session.ResearcherData.Level}).");

            ClientLog.Reengaged(client.Data, autoCollected);
            ClientLog.StudyCollected(client.Data, session.Grade, session.Reward);

            RequestData request = client.Data.Request;
            client.Data.Complete();
            clients.SendAway(client);

            finishClient(new ClientResult
            {
                Request = request,
                Approach = session.Approach,
                ApproachCorrect = session.Grade.ApproachCorrect,
                MethodologyId = session.MethodologyId,
                Outcome = ClientResult.FromStudy(session.Grade.Method),
                Reward = session.Reward,
                ResearcherName = session.ResearcherData.Name,
                ExperienceGained = session.Experience
            });
        }

        /// <summary>
        /// Frees the researcher (Busy -> Available) and gives them the XP worked out at MATCH, in one call
        /// (ResearcherData.FinishAssignment). Then, if the XP pushed them past 2 / 5 / 10, logs each new level and reports it.
        /// </summary>
        private void GiveExperience(ResearchSession session, ClientData client)
        {
            ResearcherData researcher = session.ResearcherData;
            int levelBefore = researcher.Level;

            researcher.FinishAssignment(session.Experience);

            ResearcherLog.ExperienceGained(researcher, client, session.Experience, levelBefore);   // DATA LOG: researcher_xp

            // a loop, not an if: with bigger XP numbers in the Inspector someone could jump from level 1 to 3 at once
            for (int level = levelBefore + 1; level <= researcher.Level; level++)
            {
                int unlocked = researcher.MethodologyUnlockedAt(level);
                Debug.Log($"{researcher.Name} reached level {level} and can now use {MethodLibrary.GetName(unlocked)}.");
                ResearcherLog.LeveledUp(researcher, level, unlocked);   // DATA LOG: researcher_level_up
                leveledUp?.Invoke(new ResearcherLevelUp   // the day summary lists these
                {
                    Researcher = researcher,
                    NewLevel = level,
                    UnlockedMethodologyId = unlocked
                });
            }
        }

        // ---------- shortcuts ----------

        /// <summary>Debug only (DebugSkipDay): starts a session, then finishes and collects it straight away.</summary>
        public void ResearchInstantly(Client client, Researcher researcher, ResearchApproach approach, int methodologyId)
        {
            StartResearch(client, researcher, approach, methodologyId);
            if (!client || !client.Data.IsInResearch) return;   // the researcher couldn't take them
            FinishEarly(client, "debug_skip_day");
            Collect(client, autoCollected: true);   // frees the researcher for the next skipped client
        }

        /// <summary>
        /// Called by EndDay. Any session still running is finished early, and every finished one is collected for
        /// the player, so the money is in today's summary and no researcher stays Busy into the next day.
        /// </summary>
        public void WrapUpForDayEnd()
        {
            // copy the list first: collecting removes from the dictionary, and C# doesn't allow that mid-loop
            foreach (KeyValuePair<ClientData, ResearchSession> entry in sessions.ToList())
            {
                ResearchSession session = entry.Value;
                if (!session.Client)   // the body was destroyed some other way. just free the researcher
                {
                    // the study was still done, so they still get the XP
                    GiveExperience(session, entry.Key);
                    sessions.Remove(entry.Key);
                    continue;
                }
                if (session.Client.Data.IsInResearch)
                    FinishEarly(session.Client, "day_end");
                Collect(session.Client, autoCollected: true);
            }
        }
    }
}
