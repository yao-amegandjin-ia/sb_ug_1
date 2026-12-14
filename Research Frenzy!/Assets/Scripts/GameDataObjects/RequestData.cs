using System;
using System.Collections.Generic;

namespace GameDataObjects
{
    /// <summary>
    /// Step one of a match: the broad kind of research.
    /// None means "no answer", which is what requests that can't be researched have.
    /// </summary>
    public enum ResearchApproach
    {
        None,
        Quantitative,
        Qualitative,
        Mixed
    }

    /// <summary>
    /// One client request, as read from requests.csv by RequestConfig.
    /// Methodologies are stored by their ID from methodologies.csv (not an enum),
    /// so new methodologies can be added in the file without changing code.
    /// </summary>
    [Serializable]
    public class RequestData
    {
        /// <summary>Request id from the CSV.</summary>
        public int RequestId;

        /// <summary>
        /// name of the client who brings the request
        /// </summary>
        public string Name;

        /// <summary>What the client asks, shown on the request screen.</summary>
        public string ProblemText;

        /// <summary>
        /// false = the right answer is "We can't help"
        /// </summary>
        public bool IsResearchable;

        /// <summary>
        /// step one answer: quantitative, qualitative or mixed
        /// </summary>
        public ResearchApproach Approach;

        /// <summary>
        /// step two answer: the methodology ID that scores best. 0 = none
        /// </summary>
        public int BestMethodologyId;

        /// <summary>
        /// methodology IDs that get partial credit. Usually two but could be more, so a List
        /// </summary>
        public List<int> GoodMethodologyIds = new List<int>();

        /// <summary>
        /// why the best method is best. shown to the player in DaySummary
        /// </summary>
        public string Rationale;
    }

    /// <summary>Wrapper so JsonUtility (and the Inspector) can handle the list.</summary>
    [Serializable]
    public class RequestList
    {
        /// <summary>Every request.</summary>
        public List<RequestData> Requests = new List<RequestData>();
    }
}