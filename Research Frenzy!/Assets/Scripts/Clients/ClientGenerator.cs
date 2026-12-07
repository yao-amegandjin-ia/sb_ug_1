using System.Collections.Generic;
using Characters;
using GameDataObjects;
using Researchers;
using UnityEngine;
using Random = System.Random;
using GameLogic;

namespace Clients
{
    /// <summary>
    /// This generates the clients for the day. It generates ClientData, which is solely data.
    /// The game object is created with the ClientSpawner.
    /// Results depend on game seed, day number and upgrade bonus.
    /// We track used requests, which are requests that have been answered or ones that are returning.
    ///
    /// This is done by shuffling requestIds using the game seed in a 'deck'.
    /// The start of a round deals the first N requests in the deck that aren't in the used list.
    /// Looks come from the seed and request ID, so returning clients can be built off of those.
    /// </summary>
    public class ClientGenerator : MonoBehaviour
    {
        // Random stream IDs (see GameSeed.CreateRandom). Keep these unique across the project.
        private const int DeckStreamId = 2000;
        private const int ClientStreamId = 2001;   // used with the request ID as the key

        [Header("New clients per day")]
        [Tooltip("New clients on day 1, before upgrades. Returning clients are NOT counted here, they come on top.")]
        [SerializeField, Min(0)] private int startingClients = 3;
        [Tooltip("New clients added for each day after day 1. With 3 and 2: day 1 = 3, day 2 = 5, day 3 = 7...")]
        [SerializeField, Min(0)] private int clientsAddedPerDay = 2;

        [Header("Patience")]
        [Tooltip("Seconds a new client waits in the waiting room before leaving, before upgrades and the timer setting.")]
        [SerializeField, Min(1f)] private float basePatience = 30f;

        /// <summary>
        /// Seconds added to every new client's patience.
        /// FirmController sets this from the UpgradeController, so this script doesn't need to know about upgrades.
        /// </summary>
        public float ExtraPatience { get; set; }

        [Header("Appearance")]
        [Tooltip("The NPC Part Library asset (the same one the Client prefab's NpcAnimator uses). Looks are picked from it.")]
        [SerializeField] private NpcPartLibrary partLibrary;

        private readonly Dictionary<int, RequestData> requestsById = new Dictionary<int, RequestData>();
        private readonly List<int> sortedIds = new List<int>();

        [SerializeField] private List<int> deck;   // request IDs in shuffled order
        private int deckSeed;                      // the seed the deck was built with

        /// <summary>Call once at startup with the requests from the DataManager (RequestList.Requests).</summary>
        public void Initialize(IEnumerable<RequestData> requests)
        {
            requestsById.Clear();
            sortedIds.Clear();
            deck = null;

            if (requests == null)
            {
                Debug.LogError("ClientGenerator: no requests given (did the requests spreadsheet load?).");
                return;
            }

            foreach (RequestData request in requests)
            {
                if (request == null) continue;

                if (requestsById.ContainsKey(request.RequestId))
                {
                    Debug.LogWarning($"ClientGenerator: duplicate RequestId {request.RequestId} ignored.");
                    continue;
                }
                if (request.RequestId <= 0)
                    Debug.LogWarning($"ClientGenerator: RequestId {request.RequestId} is not positive. " +
                                     "Client IDs are the request IDs, and 0 means 'no client' elsewhere. Start IDs at 1.");

                requestsById[request.RequestId] = request;
                sortedIds.Add(request.RequestId);
            }

            // Sorted first so the deck doesn't depend on the order requests appear in the file.
            sortedIds.Sort();
        }

        /// <summary>
        /// Everyone who comes in on a day: the new clients, then the returning clients (from day 2), rebuilt from their
        /// request so they look the same as before. FirmController calls this at the start of each day.
        ///   extraClients      more new clients from upgrades
        ///   usedRequestIds    requests that won't show again (answered, or coming back as a returning client).
        ///                     To get the same clients when a save loads, pass the list from the START of that day
        ///   scriptedStarter   day 1 only: the starter researcher to build the scripted first day around (GenerateFirstDay).
        ///                     Null gives a normal random day 1
        /// </summary>
        public List<ClientData> PlanDay(int day, int extraClients, IEnumerable<int> usedRequestIds,
                                        IEnumerable<ClientData> returningClients, ResearcherData scriptedStarter = null)
        {
            List<ClientData> clients = day == 1 && scriptedStarter != null
                ? GenerateFirstDay(scriptedStarter, extraClients, usedRequestIds)
                : GenerateDay(day, extraClients, usedRequestIds);

            if (day > 1 && returningClients != null)
                foreach (ClientData returning in returningClients)
                {
                    ClientData client = CreateClientForRequest(returning.RequestId);
                    if (client != null) clients.Add(client);
                }
            return clients;
        }

        // the new clients for a normal day, in deck order, skipping used requests
        private List<ClientData> GenerateDay(int day, int upgradeBonus = 0, IEnumerable<int> usedRequestIds = null)
        {
            List<ClientData> result = new List<ClientData>();

            if (day < 1)
            {
                Debug.LogError($"ClientGenerator: day must be 1 or more (got {day}).");
                return result;
            }

            EnsureDeck();
            HashSet<int> used = usedRequestIds != null ? new HashSet<int>(usedRequestIds) : new HashSet<int>();

            int wanted = CalculateClientCount(day, upgradeBonus);
            foreach (int requestId in deck)
            {
                if (result.Count >= wanted) break;
                if (used.Contains(requestId)) continue;
                result.Add(CreateClientForRequest(requestId));
            }

            if (result.Count < wanted)
                Debug.LogWarning($"ClientGenerator: only {result.Count} unused requests left for day {day} (wanted {wanted}).");

            return result;
        }

        /// <summary>
        /// Day 1 of a new game, scripted around the starter the player picked:
        ///   1st client: a request that CAN'T be researched (the right answer is "We can't help")
        ///   2nd and 3rd: requests whose BEST methodology the starter can already use (they start with 2 XP = 2 methods)
        ///   anyone after that (more clients from upgrades, or a bigger Starting Clients): the normal deck order.
        /// Which requests fit is picked in deck order, so it's still random per seed, just from the right kind.
        /// If there aren't enough of a kind (e.g. the starter's methods aren't anyone's best), it says so in the
        /// Console and fills the gap from the deck.
        /// </summary>
        private List<ClientData> GenerateFirstDay(ResearcherData starter, int upgradeBonus = 0, IEnumerable<int> usedRequestIds = null)
        {
            const int answerableWanted = 2;

            EnsureDeck();
            HashSet<int> used = usedRequestIds != null ? new HashSet<int>(usedRequestIds) : new HashSet<int>();
            List<int> picked = new List<int>();

            // 1. the one that can't be researched
            foreach (int requestId in deck)
            {
                if (used.Contains(requestId) || requestsById[requestId].IsResearchable) continue;
                picked.Add(requestId);
                break;
            }
            if (picked.Count == 0)
                Debug.LogWarning("ClientGenerator: no unresearchable request for the first client of day 1. Check the requests spreadsheet.");

            // 2. two the starter can answer with their best method
            int answerable = 0;
            foreach (int requestId in deck)
            {
                if (answerable >= answerableWanted) break;
                RequestData request = requestsById[requestId];
                if (used.Contains(requestId) || picked.Contains(requestId)) continue;
                if (!request.IsResearchable || starter == null || !starter.CanUseMethodology(request.BestMethodologyId)) continue;
                picked.Add(requestId);
                answerable++;
            }
            if (answerable < answerableWanted)
                Debug.LogWarning($"ClientGenerator: only {answerable} request(s) have {starter?.Name}'s unlocked methods as the best answer " +
                                 $"(wanted {answerableWanted}). The rest of day 1 comes from the normal deck.");

            // 3. the rest, in normal deck order
            int wanted = Mathf.Max(CalculateClientCount(1, upgradeBonus), picked.Count);
            foreach (int requestId in deck)
            {
                if (picked.Count >= wanted) break;
                if (used.Contains(requestId) || picked.Contains(requestId)) continue;
                picked.Add(requestId);
            }

            List<ClientData> result = new List<ClientData>();
            foreach (int requestId in picked)
                result.Add(CreateClientForRequest(requestId));
            return result;
        }

        /// <summary>
        /// Builds the client for one request. Always the same result for the same seed and request,
        /// whatever the day. Use this to bring back a returning client, or to rebuild any client
        /// from just their request ID. Returns null if the request doesn't exist.
        /// </summary>
        public ClientData CreateClientForRequest(int requestId)
        {
            if (!requestsById.TryGetValue(requestId, out RequestData request))
            {
                Debug.LogError($"ClientGenerator: no request with ID {requestId}.");
                return null;
            }

            Random rng = GameSeed.CreateRandom(ClientStreamId, requestId);

            // random parts from the library. Same seed + same request = same look, so a returning
            // client (or one rebuilt from a save) looks the same as before. No library = everyone wears part 0
            NpcLook look = partLibrary != null ? partLibrary.RandomLook(rng) : default;
            if (partLibrary == null) Debug.LogWarning("ClientGenerator: no Part Library set, every client gets look 0.");

            ClientData client = new ClientData();
            client.Init(requestId, request, basePatience + ExtraPatience, look);   // client ID = request ID (unique, needs no saving)
            return client;
        }

        /// <summary>
        /// Calculates the client count for a day.
        /// upgrade bonus comes from upgrades.
        /// This does not include returning clients, these are done separately.
        /// Day 3 with 1 upgrade bonus client and 2 returning clients is 7 + 1 + 2 = 10 in total.
        /// </summary>
        public int CalculateClientCount(int day, int upgradeBonus = 0)
        {
            int count = startingClients + clientsAddedPerDay * Mathf.Max(0, day - 1) + upgradeBonus;
            return Mathf.Max(0, count);
        }

        // Shuffles the deck once per seed
        private void EnsureDeck()
        {
            int seed = GameSeed.EnsureInitialized();
            if (deck != null && deckSeed == seed) return;

            deck = new List<int>(sortedIds);
            GameSeed.Shuffle(deck, GameSeed.CreateRandom(DeckStreamId));
            deckSeed = seed;
        }
    }
}
