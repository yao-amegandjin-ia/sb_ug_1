using System;
using System.Collections.Generic;
using System.Linq;
using Clients;
using DataLogging;
using GameDataObjects;
using UnityEngine;
using Bootstrap;

namespace GameLogic.Controllers
{
    /// <summary>The rules for clients who haven't been matched with a researcher yet. A plain class, FirmController owns it.</summary>
    /// <remarks>
    /// ClientController - everything about clients before they reach a researcher: letting the next one in through the
    /// entrance, the waiting room, the one client who follows the player, "We can't help", "Come back tomorrow",
    /// and clients who leave dissatisfied.
    /// FirmController makes one and the screens reach it as FirmController.Clients (ReferralScreen, RequestScreen).
    ///
    /// It is also the ONE place that listens to a client's events. Every client that comes in is tracked here
    /// (Track), and the client body (Client.cs) no longer calls the firm back: it only walks, animates and handles clicks.
    ///   patience ran out / no seat     -&gt; HandleLeftDissatisfied (here)
    ///   nobody greeted them in time    -&gt; HandleEntranceWaitOver (here)
    ///   research timer ran out         -&gt; passed on to the ResearchController
    ///   the player clicked to collect  -&gt; passed on to the ResearchController
    ///   told to come back tomorrow     -&gt; remembered in the save (DataManager.AddReturningClient)
    /// </remarks>
    public class ClientController
    {
        /// <summary>The numbers ClientController needs from FirmController's Inspector.</summary>
        public struct Settings
        {
            /// <summary>Seconds between one client and the next walking in.</summary>
            public float SecondsBetweenClients;
            /// <summary>How long a client waits at the entrance to be greeted.</summary>
            public float EntranceWaitSeconds;
            /// <summary>Money for turning away a request that can't be researched.</summary>
            public int CorrectRejectReward;
        }

        private readonly DataManager dataManager;
        private readonly ClientSpawner spawner;
        private readonly Settings settings;
        private readonly Func<int> waitingSeats;            // FirmController.WaitingSeats (base + Couch upgrades)
        private readonly Action<ClientResult> finishClient; // FirmController.FinishClient: save, pay, Today, ClientResolved

        // set by FirmController once the ResearchController exists (the desk is made after this, because it needs this)
        private Action<Client> researchFinished;
        private Action<Client> collectClicked;

        // every client in the lab whose events are listened to, by their data (the events only give the data)
        private readonly Dictionary<ClientData, Client> tracked = new();

        private Client following;     // the one client the player is helping right now
        private Client atEntrance;    // the client standing at the entrance (null = free)
        private float sinceLastEntry; // seconds since the last client came in

        /// <summary>Built by FirmController.InitializeScene.</summary>
        public ClientController(DataManager dataManager, ClientSpawner spawner, Settings settings,
                          Func<int> waitingSeats, Action<ClientResult> finishClient)
        {
            this.dataManager = dataManager ?? throw new ArgumentNullException(nameof(dataManager));
            this.spawner = spawner != null ? spawner : throw new ArgumentNullException(nameof(spawner));
            this.settings = settings;
            this.waitingSeats = waitingSeats;
            this.finishClient = finishClient;
        }

        /// <summary>Where a finished research timer and a "collect" click go (the ResearchController). Called once by FirmController.</summary>
        public void ConnectResearch(Action<Client> onResearchFinished, Action<Client> onCollectClicked)
        {
            researchFinished = onResearchFinished;
            collectClicked = onCollectClicked;
        }

        // ---------- the entrance ----------

        /// <summary>A new day: the entrance is free, and the first client comes in straight away.</summary>
        public void StartDay()
        {
            atEntrance = null;
            sinceLastEntry = settings.SecondsBetweenClients;
        }

        /// <summary>
        /// Counts the time since the last client came in. True when the next one may come in: Seconds Between
        /// Clients have passed and the entrance is free. FirmController's Update calls this while the doors are open.
        /// </summary>
        public bool ReadyForNextClient(float deltaTime)
        {
            sinceLastEntry += deltaTime;
            return sinceLastEntry >= settings.SecondsBetweenClients && !EntranceTaken;
        }

        /// <summary>True while a client stands at the entrance waiting to be greeted.</summary>
        public bool EntranceTaken
        {
            get
            {
                // they were helped, sent somewhere, left, or their GameObject is gone: the entrance is free
                if (atEntrance && atEntrance.Data != null && atEntrance.Data.IsAtEntrance) return true;
                atEntrance = null;
                return false;
            }
        }

        /// <summary>
        /// Sends the next client of the day in through the entrance, if there is one and the entrance is free.
        /// FirmController.SpawnNextClient checks the doors are open first.
        /// </summary>
        public void LetNextClientIn()
        {
            if (dataManager.Clients.Count == 0) return;   // everyone for today has come in
            if (EntranceTaken) return;

            ClientData data = TakeNextFromQueue();
            data.StartEntranceWait(settings.EntranceWaitSeconds);
            atEntrance = Admit(data);
            sinceLastEntry = 0f;
        }

        /// <summary>
        /// Debug only (DebugSkipDay): brings everyone still waiting outside into the lab at once,
        /// and returns every client in the lab.
        /// </summary>
        public List<Client> LetEveryoneIn()
        {
            List<Client> clients = spawner.ActiveClients.Where(c => c != null).ToList();
            while (dataManager.Clients.Count > 0)
            {
                Client client = Admit(TakeNextFromQueue());
                if (client != null) clients.Add(client);
            }
            return clients;
        }

        // the first client in today's queue, taken off it so the next call gets the next one
        private ClientData TakeNextFromQueue()
        {
            ClientData data = dataManager.Clients[0];
            dataManager.RemoveDailyClient(0);
            return data;
        }

        // makes the client's body in the lab, logs them coming in, and starts listening to them
        private Client Admit(ClientData data)
        {
            Client client = spawner.Spawn(data);
            ClientLog.Entered(data);   // DATA LOG: client_enter
            Track(client);
            return client;
        }

        // ---------- listening to clients ----------

        private void Track(Client client)
        {
            if (!client || client.Data == null || tracked.ContainsKey(client.Data)) return;
            tracked[client.Data] = client;

            ClientData data = client.Data;
            data.OnStateChanged += OnStateChanged;
            data.OnEntranceWaitOver += OnEntranceWaitOver;
            data.OnLeftDissatisfied += OnLeftDissatisfied;
            data.OnResearchFinished += OnResearchFinished;
            client.CollectClicked += OnCollectClicked;
        }

        private void Untrack(ClientData data)
        {
            if (data == null || !tracked.Remove(data, out Client client)) return;

            data.OnStateChanged -= OnStateChanged;
            data.OnEntranceWaitOver -= OnEntranceWaitOver;
            data.OnLeftDissatisfied -= OnLeftDissatisfied;
            data.OnResearchFinished -= OnResearchFinished;
            if (client != null) client.CollectClicked -= OnCollectClicked;
        }

        /// <summary>Stops listening to every client (the day ended, or the lab is being destroyed).</summary>
        public void UntrackAll()
        {
            foreach (ClientData data in tracked.Keys.ToArray())
                Untrack(data);
        }

        /// <summary>
        /// The client is done here: stop listening to them and remove their body from the lab.
        /// Set their state first (Complete, AskToReturnTomorrow...), because that's what gets saved.
        /// </summary>
        public void SendAway(Client client)
        {
            if (!client) return;
            Untrack(client.Data);
            client.Leave();
        }

        // only used to remember clients who'll come back tomorrow
        private void OnStateChanged(ClientData data)
        {
            if (data.State == ClientState.Returning)
                dataManager.AddReturningClient(data);
        }

        private void OnEntranceWaitOver(ClientData data)
        {
            if (tracked.TryGetValue(data, out Client client) && client != null) HandleEntranceWaitOver(client);
        }

        private void OnLeftDissatisfied(ClientData data)
        {
            if (tracked.TryGetValue(data, out Client client) && client != null) HandleLeftDissatisfied(client);
        }

        private void OnResearchFinished(ClientData data)
        {
            if (tracked.TryGetValue(data, out Client client) && client != null) researchFinished?.Invoke(client);
        }

        private void OnCollectClicked(Client client)
        {
            collectClicked?.Invoke(client);
        }

        // ---------- request screen ----------

        /// <summary>
        /// "We can't help". Pays Correct Reject Reward if the request really can't be researched,
        /// saves the request with methodology 0 (None) and sends the client away.
        /// </summary>
        /// <returns>True if turning it down was correct.</returns>
        public bool RejectRequest(Client client)
        {
            if (!client) return false;

            RequestData request = client.Data.Request;
            bool correct = StudyScoring.IsCorrectReject(request);
            int reward = correct ? settings.CorrectRejectReward : 0;

            Debug.Log($"{client.Data.Name} denied: {(correct ? "correct" : "wrong, this one was researchable")}, +${reward}");
            ClientLog.TurnedAway(client.Data, correct, reward);   // DATA LOG: client_leave (turned_away)

            StopFollowing(client);
            client.Data.Complete();   // "request was rejected"
            SendAway(client);

            finishClient(new ClientResult
            {
                Request = request,
                MethodologyId = MethodLibrary.NoneId,
                Outcome = correct ? ClientOutcome.CorrectReject : ClientOutcome.WrongReject,
                Reward = reward
            });
            return correct;
        }

        // ---------- referral screen ----------

        /// <summary>The client following the player, or null. Only one at a time.</summary>
        public Client FollowingClient => following && following.IsFollowing ? following : null;

        /// <summary>True if the player can take this client on: nobody else is following, or it's this client already.</summary>
        public bool CanTakeOn(Client client)
        {
            return FollowingClient == null || FollowingClient == client;
        }

        /// <summary>
        /// "We can help with that". The client follows the player until they're matched with a researcher.
        /// Only one client can follow at a time.
        /// </summary>
        /// <returns>False if someone else is already following.</returns>
        public bool TakeOnClient(Client client)
        {
            if (!client) return false;
            if (!CanTakeOn(client))
            {
                Debug.Log($"Already helping {FollowingClient.Data.Name}, so {client.Data.Name} can't follow too.");
                return false;
            }

            if (!client.IsFollowing)
            {
                client.FollowPlayer();
                ClientLog.Following(client.Data);   // DATA LOG: client_following
            }
            following = client;
            return true;
        }

        /// <summary>Frees the "one client at a time" slot if this was the client following.</summary>
        public void StopFollowing(Client client)
        {
            if (client == null || client != following) return;
            client.StopFollowing();
            following = null;
        }

        /// <summary>Seats in the waiting area: the base amount plus one per Couch level.</summary>
        public int WaitingSeats => waitingSeats();

        /// <summary>Clients sitting in the waiting area right now.</summary>
        public int WaitingCount => spawner.ActiveClients.Count(c => c != null && c.Data != null && c.Data.State == ClientState.Waiting);

        /// <summary>True if there's a free seat, or this client is already sitting down.</summary>
        public bool CanSendToWaitingRoom(Client client)
        {
            if (!client) return false;
            return client.Data.State == ClientState.Waiting || WaitingCount < WaitingSeats;
        }

        /// <summary>
        /// "Please wait". The client goes to the waiting room, and stops following if they were.
        /// If every seat is taken, it counts as their patience running out: they leave dissatisfied.
        /// </summary>
        /// <returns>True if they sat down, false if they left because the waiting area was full.</returns>
        public bool SendToWaitingRoom(Client client) => SendToWaitingRoom(client, "player");

        // sentBy is only for the data log: "player", or "entrance_timeout" from HandleEntranceWaitOver
        private bool SendToWaitingRoom(Client client, string sentBy)
        {
            if (!client) return false;
            StopFollowing(client);

            if (!CanSendToWaitingRoom(client))
            {
                Debug.Log($"Waiting area is full ({WaitingCount}/{WaitingSeats}), so {client.Data.Name} gave up.");
                ClientLog.SentToWaiting(client.Data, false, WaitingCount, WaitingSeats, sentBy);   // DATA LOG (client_leave follows)
                client.Data.RunOutOfPatience();   // fires OnLeftDissatisfied -> HandleLeftDissatisfied below
                return false;
            }

            client.Data.SendToWaitingRoom();
            ClientLog.SentToWaiting(client.Data, true, WaitingCount, WaitingSeats, sentBy);   // DATA LOG: client_sent_to_waiting
            return true;
        }

        /// <summary>"Come back tomorrow". The client leaves and returns the next day.</summary>
        public void SendHomeUntilTomorrow(Client client)
        {
            if (!client) return;
            StopFollowing(client);
            ClientLog.SentHome(client.Data);   // DATA LOG: client_leave (return_tomorrow)
            client.Data.AskToReturnTomorrow();   // OnStateChanged remembers them for tomorrow
            SendAway(client);
        }

        // Nobody greeted this client at the entrance in time. Same as the player picking "Please wait": they go to the
        // waiting room and their patience starts, or they leave dissatisfied if every seat is taken.
        private void HandleEntranceWaitOver(Client client)
        {
            if (!client || client.Data == null || !client.Data.IsAtEntrance) return;
            Debug.Log($"Nobody greeted {client.Data.Name} for {settings.EntranceWaitSeconds:0}s, so they went to the waiting room.");
            SendToWaitingRoom(client, "entrance_timeout");
        }

        // Every client who leaves dissatisfied ends up here, whatever the reason (the patience timer hit 0, or they
        // were asked to wait with no free seat). For study scoring it counts as a rejection: the request is saved with
        // methodology 0 (None). It pays nothing, even if the request couldn't be researched.
        private void HandleLeftDissatisfied(Client client)
        {
            RequestData request = client.Data.Request;
            Debug.Log($"{client.Data.Name} left dissatisfied. Saved as a rejection, +$0");
            ClientLog.Lost(client.Data);   // DATA LOG: client_leave (patience_ran_out / no_seat_in_waiting_room)

            StopFollowing(client);
            SendAway(client);
            finishClient(new ClientResult { Request = request, MethodologyId = MethodLibrary.NoneId, Outcome = ClientOutcome.Lost });
        }

        // ---------- the end of the day ----------

        /// <summary>True if any client body is still in the lab (at the entrance, waiting, following, with a researcher...).</summary>
        public bool AnyoneInLab => spawner.ActiveClients.Any(c => c != null);

        /// <summary>How many client bodies are in the lab.</summary>
        public int InLabCount => spawner.ActiveClients.Count(c => c != null);

        /// <summary>
        /// Clients nobody finished helping: still in the lab (at the entrance, waiting or following; EndDay already
        /// collected the ones with a researcher) or still in today's queue outside.
        /// </summary>
        public int CountUnhelped()
        {
            int count = dataManager.Clients.Count;
            foreach (Client c in spawner.ActiveClients)
            {
                if (!c || c.Data == null) continue;
                ClientState state = c.Data.State;
                if (state == ClientState.InProcess || state == ClientState.Waiting || state == ClientState.Following)
                    count++;
            }
            return count;
        }

        /// <summary>The day is over: everyone left in the lab goes, and nobody is followed or at the entrance any more.</summary>
        public void ClearForDayEnd()
        {
            StopFollowing(following);
            following = null;
            atEntrance = null;
            UntrackAll();
            spawner.Clear();
        }
    }
}
