using System;
using GameDataObjects;
using UnityEngine;

namespace GameLogic
{
    /// <summary>How well a methodology fits a request (step two): 0 best, 1 good (partial), 2 wrong.</summary>
    public enum StudyOutcome
    {
        Best = 0,
        Good = 1,
        Wrong = 2
    }

    /// <summary>Everything that can happen to a client, for the day summary.</summary>
    public enum ClientOutcome
    {
        Best,
        Good,
        Wrong,
        CorrectReject,   // "We can't help" on a request that can't be researched
        WrongReject,     // "We can't help" on a request that could have been researched
        Lost             // left before the player helped them
    }

    /// <summary>
    /// The grade for one match: was step one (the approach) right, and how good was step two (the methodology).
    /// A struct because it's two small values that always travel together.
    /// </summary>
    public struct MatchGrade
    {
        public bool ApproachCorrect;
        public StudyOutcome Method;

        public MatchGrade(bool approachCorrect, StudyOutcome method)
        {
            ApproachCorrect = approachCorrect;
            Method = method;
        }

        public override string ToString() => $"approach {(ApproachCorrect ? "right" : "wrong")}, method {Method}";
    }

    /// <summary>
    /// A number for each of the six ways a match can go (approach right or wrong x methodology best, good or wrong).
    /// FirmController has two of these: the money a match pays ("Match Rewards") and the XP the researcher gets
    /// ("Match Experience"). [Serializable] makes each show up as a foldout in FirmController's Inspector, so the
    /// numbers can be tuned there without touching code. The defaults are given where FirmController makes them.
    /// </summary>
    [Serializable]
    public class MatchTable
    {
        [Tooltip("Approach right, methodology best")]
        [Min(0)] public int approachRightMethodBest;
        [Tooltip("Approach right, methodology good")]
        [Min(0)] public int approachRightMethodGood;
        [Tooltip("Approach right, methodology incorrect")]
        [Min(0)] public int approachRightMethodWrong;
        [Tooltip("Approach wrong, methodology best")]
        [Min(0)] public int approachWrongMethodBest;
        [Tooltip("Approach wrong, methodology good")]
        [Min(0)] public int approachWrongMethodGood;
        [Tooltip("Approach wrong, methodology incorrect")]
        [Min(0)] public int approachWrongMethodWrong;

        // Unity needs a constructor with no parameters to load the Inspector values
        public MatchTable() { }

        /// <summary>The six numbers in the order of the Inspector: right approach (best, good, wrong), then wrong approach.</summary>
        public MatchTable(int rightBest, int rightGood, int rightWrong, int wrongBest, int wrongGood, int wrongWrong)
        {
            approachRightMethodBest = rightBest;
            approachRightMethodGood = rightGood;
            approachRightMethodWrong = rightWrong;
            approachWrongMethodBest = wrongBest;
            approachWrongMethodGood = wrongGood;
            approachWrongMethodWrong = wrongWrong;
        }

        /// <summary>The number for a graded match.</summary>
        public int For(MatchGrade grade)
        {
            switch (grade.Method)
            {
                case StudyOutcome.Best: return grade.ApproachCorrect ? approachRightMethodBest : approachWrongMethodBest;
                case StudyOutcome.Good: return grade.ApproachCorrect ? approachRightMethodGood : approachWrongMethodGood;
                default: return grade.ApproachCorrect ? approachRightMethodWrong : approachWrongMethodWrong;
            }
        }
    }

    /// <summary>
    /// What happened with one client: their request, what the player picked (approach None and methodology 0
    /// when turned away or lost), the outcome and the money it paid. FirmController sends one of these every
    /// time a client is finished. It carries the data itself, so listeners don't have to dig it out of the save.
    /// </summary>
    public class ClientResult
    {
        public RequestData Request;
        public ResearchApproach Approach;   // step one pick. None for rejects and lost clients
        public bool ApproachCorrect;        // only means something for matches
        public int MethodologyId;
        public ClientOutcome Outcome;
        public int Reward;
        public string ResearcherName;
        public int ExperienceGained;

        public bool IsMatch => Outcome == ClientOutcome.Best || Outcome == ClientOutcome.Good || Outcome == ClientOutcome.Wrong;

        public static ClientOutcome FromStudy(StudyOutcome outcome)
        {
            switch (outcome)
            {
                case StudyOutcome.Best: return ClientOutcome.Best;
                case StudyOutcome.Good: return ClientOutcome.Good;
                default: return ClientOutcome.Wrong;
            }
        }
    }

    /// <summary>
    /// The rules for grading the player's answers. Plain functions with no Unity objects,
    /// so FirmController, a results screen or a test can all use them.
    /// </summary>
    public static class StudyScoring
    {
        /// <summary>Grades both steps of a match at once.</summary>
        public static MatchGrade Grade(RequestData request, ResearchApproach approach, int methodologyId)
        {
            return new MatchGrade(IsCorrectApproach(request, approach), Score(request, methodologyId));
        }

        /// <summary>
        /// Grades step two: the methodology (an ID from the methodologies spreadsheet) the player matched a request with.
        /// </summary>
        public static StudyOutcome Score(RequestData request, int methodologyId)
        {
            if (request == null || !request.IsResearchable || methodologyId <= 0) return StudyOutcome.Wrong;
            if (methodologyId == request.BestMethodologyId) return StudyOutcome.Best;
            if (request.GoodMethodologyIds != null && request.GoodMethodologyIds.Contains(methodologyId)) return StudyOutcome.Good;
            return StudyOutcome.Wrong;
        }

        /// <summary>Step one: true if the player picked the right approach (quantitative / qualitative / mixed).</summary>
        public static bool IsCorrectApproach(RequestData request, ResearchApproach picked)
        {
            return request != null && request.IsResearchable && picked != ResearchApproach.None && picked == request.Approach;
        }

        /// <summary>True when "We can't help" was the right call, because the request can't be researched.</summary>
        public static bool IsCorrectReject(RequestData request)
        {
            return request != null && !request.IsResearchable;
        }
    }
}
