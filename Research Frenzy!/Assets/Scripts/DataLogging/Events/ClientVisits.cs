using System.Collections.Generic;
using System.Linq;
using Clients;

namespace DataLogging
{
    /// <summary>One client's visit to the lab, from walking in to leaving.</summary>
    internal class ClientVisit
    {
        /// <summary>Unique id of this visit, written on every client event.</summary>
        public int VisitId;
        /// <summary>
        /// 1 the first time this request's client comes in this session, 2 if they return...
        /// </summary>
        public int VisitNumber;
        /// <summary>The stage the client is in now (a VisitStage value).</summary>
        public string Stage;
        /// <summary>Game time the current stage started.</summary>
        public double StageStart;
        /// <summary>Game time the client walked in.</summary>
        public double EnterTime;
        /// <summary>How many times the player has talked to them.</summary>
        public int TimesGreeted;
        /// <summary>Game time their question was posted, or -1.</summary>
        public double QuestionPostedAt = -1;
        /// <summary>
        /// asked to wait with every seat taken. They're about to leave
        /// </summary>
        public bool NoSeat;
    }

    /// <summary>
    /// Keeps track of every client currently in the lab, for the log.
    /// Each time a client walks in is one "visit" with its own visit_id. A visit moves through stages
    /// (waiting at the door, greeting, with the researcher...), and this remembers which stage each one is in
    /// and when it started, so every event can say how long the last stage took.
    /// ClientLog and AnswerLog both use it. It also writes client_interrupted for visits that get cut off.
    /// </summary>
    internal static class ClientVisits
    {
        /// <summary>
        /// the stages of a visit, in order. The guide maps these onto the process steps
        /// </summary>
        public const string WaitingAtDoor = "waiting_at_door";   // entered, waiting to be greeted
        /// <summary>
        /// the player is talking to them / walking them over
        /// </summary>
        public const string Greeting = "greeting";
        /// <summary>
        /// sent to sit down, waiting to be greeted again
        /// </summary>
        public const string WaitingRoom = "waiting_room";
        /// <summary>
        /// matched, the researcher is working
        /// </summary>
        public const string WithResearcher = "with_researcher";
        /// <summary>research done, waiting to be collected</summary>
        public const string PostResearchWait = "post_research_wait";
        /// <summary>
        /// leaving the lab
        /// </summary>
        public const string Walkout = "walkout";
        /// <summary>gone</summary>
        public const string Left = "left";

        // keyed by the ClientData object itself, since the same object stays with the client the whole visit
        private static readonly Dictionary<ClientData, ClientVisit> open = new Dictionary<ClientData, ClientVisit>();
        private static readonly Dictionary<int, int> visitsPerRequest = new Dictionary<int, int>();
        private static int nextVisitId = 1;

        /// <summary>Forgets every open visit. Called when a day starts over.</summary>
        public static void Clear()
        {
            open.Clear();
            visitsPerRequest.Clear();
        }

        /// <summary>A new visit, starting at the door.</summary>
        public static ClientVisit Start(ClientData client)
        {
            visitsPerRequest.TryGetValue(client.RequestId, out int count);
            visitsPerRequest[client.RequestId] = count + 1;

            ClientVisit v = new ClientVisit
            {
                VisitId = nextVisitId++,
                VisitNumber = count + 1,
                Stage = WaitingAtDoor,
                StageStart = LogHelpers.Now,
                EnterTime = LogHelpers.Now,
            };
            open[client] = v;
            return v;
        }

        /// <summary>
        /// This client's visit. If the log never saw them enter (e.g. an interruption cleared the list while
        /// they stayed in the lab), a new visit is started and a client_untracked line says so.
        /// </summary>
        public static ClientVisit Get(ClientData client)
        {
            if (open.TryGetValue(client, out ClientVisit v)) return v;
            v = Start(client);
            GameLog.Emit("process", "client_untracked", Fields(client, v));
            return v;
        }

        /// <summary>The visit is over (the client left).</summary>
        public static void Remove(ClientData client)
        {
            open.Remove(client);
        }

        /// <summary>The fields every process event starts with.</summary>
        public static Dictionary<string, object> Fields(ClientData client, ClientVisit v)
        {
            return new Dictionary<string, object>
            {
                ["visit_id"] = v.VisitId,
                ["client_id"] = client.Id,
                ["request_id"] = client.RequestId,
                ["client_name"] = client.Name,
                ["visit_number"] = v.VisitNumber,
                ["stage"] = v.Stage,
            };
        }

        /// <summary>Moves the visit to a new stage, and adds which stage ended and how long it lasted to data.</summary>
        public static void ChangeStage(Dictionary<string, object> data, ClientVisit v, string newStage)
        {
            data["previous_stage"] = v.Stage;
            data["previous_stage_seconds"] = LogHelpers.Round(LogHelpers.Now - v.StageStart);
            v.Stage = newStage;
            v.StageStart = LogHelpers.Now;
            data["stage"] = newStage;
        }

        /// <summary>Every client still in the lab, for day_end.</summary>
        public static List<object> Snapshot()
        {
            return open.Select(kv => (object)new Dictionary<string, object>
            {
                ["visit_id"] = kv.Value.VisitId,
                ["client_id"] = kv.Key.Id,
                ["request_id"] = kv.Key.RequestId,
                ["stage"] = kv.Value.Stage,
                ["stage_seconds"] = LogHelpers.Round(LogHelpers.Now - kv.Value.StageStart),
            }).ToList();
        }

        /// <summary>Logs client_interrupted for every open visit, then forgets them all.</summary>
        public static void InterruptAll(string reason)
        {
            foreach (KeyValuePair<ClientData, ClientVisit> kv in open.ToList())
            {
                Dictionary<string, object> data = Fields(kv.Key, kv.Value);
                data["interrupted_by"] = reason;
                data["stage_seconds"] = LogHelpers.Round(LogHelpers.Now - kv.Value.StageStart);
                data["time_in_lab_seconds"] = LogHelpers.Round(LogHelpers.Now - kv.Value.EnterTime);
                data["patience_left"] = LogHelpers.Round(kv.Key.Patience);
                GameLog.Emit("process", "client_interrupted", data);
            }
            open.Clear();
        }
    }
}
