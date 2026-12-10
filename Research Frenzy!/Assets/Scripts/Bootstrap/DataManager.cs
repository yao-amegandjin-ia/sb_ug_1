using Clients;
using Config;
using GameDataObjects;
using Interfaces;
using Newtonsoft.Json;
using Researchers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

namespace Bootstrap
{
    /// <summary>
    /// This class handles the creation of data objects on game startup.
    /// </summary>
    public class DataManager
    {
        /// <summary>The seed for this playthrough. It comes from the save, so a loaded game replays the same random choices.</summary>
        public int Seed => state.Seed;
        private SaveData state = new SaveData();
        private List<ClientData> dailyClients = new List<ClientData>();

        private IReadOnlyList<ResearcherData> researchers;

        private IReadOnlyList<ClientData> returningClients;

        private readonly RequestList Requests;

        /// <summary>Read-only view of the player's money, day, studies, upgrades and quiz counts. Change them through the DataManager methods.</summary>
        public PlayerDataReadonly PlayerData { get; private set; }

        /// <summary>
        /// Arrows make so cannot change reference!
        /// </summary>
        public IReadOnlyList<ResearcherData> Researchers => researchers;
        /// <summary>Today's clients that haven't walked in yet. ClientController takes them from the front of this list.</summary>
        public IReadOnlyList<ClientData> Clients => dailyClients;
        /// <summary>Clients sent away with "come back tomorrow". They are added to the front of the next day's list and saved with the game.</summary>
        public IReadOnlyList<ClientData> ReturningClients => returningClients;

        private readonly BaseSaveSystem saveSystem;

        /// <summary>
        /// True when there's a save to carry on: one was loaded at startup, or the game has been saved since.
        /// False after a new game deletes it, until the next save. The start screen shows CONTINUE when it's true.
        /// </summary>
        public bool HasSavedGame { get; private set; }

        /// <summary>Where saves go, for the Console and the data log ("browser localStorage", a folder, the API...).</summary>
        public string SaveLocation => saveSystem.Describe();

        /// <summary>
        /// Includes request ids of study results and ids of any returning clients!
        /// </summary>
        public List<int> GetUsedRequestIds()
        {
            var returningids = returningClients.Select(c => c.RequestId).ToList();
            returningids.AddRange(PlayerData.Studies.Keys);
            return returningids;
        }

        private DataManager(BaseSaveSystem saveSystem)
        {
            this.saveSystem = saveSystem;
            Requests = InitializeRequestData();   // the config spreadsheets, packed in the build, so this is instant
        }

        private void BindData()
        {
            PlayerData = new PlayerDataReadonly(state.Player);
            researchers = state.Researchers.AsReadOnly();
            returningClients = state.Clients.AsReadOnly();
        }

        /// <summary>Loads the save (or a new game) through the given save system and returns a ready DataManager. The config CSVs are read in the constructor. A day below 1 is corrected to 1.</summary>
        public static async Awaitable<DataManager> CreateAsync(BaseSaveSystem saveSystem)
        {
            var instance = new DataManager(saveSystem);
            var saveData = await saveSystem.LoadGame();
            if (saveData == null) throw new InvalidOperationException("Save system returned null state.");

            if (saveData.Player.CurrentDay < 1)
            {
                saveData.Player.CurrentDay = 1;
            }

            instance.state = saveData;
            instance.HasSavedGame = saveData.IsFromSave; 
            instance.BindData();
            return instance;
        }

        /// <summary>Marks a client to come back tomorrow. Does nothing if that client is already on the list.</summary>
        public void AddReturningClient(ClientData client)
        {
            if (ReturningClients.Any(id => client.Id == id.Id))
            {
                return; //Client already coming back tomorrow
            }
            state.Clients.Add(client);
        }

        /// <summary>
        /// Clears and updates the researchers from the new list.
        /// </summary>
        public void UpdateResearchers(List<ResearcherData> researchers)
        {
            state.Researchers.Clear();
            foreach(var r in researchers)
            {
                if (r == null) throw new ArgumentNullException(nameof(r));
                if (Researchers.Any(re => re.Id == r.Id))
                    throw new ArgumentException("Researcher ID already exists.", nameof(r));
                state.Researchers.Add(r);
            }
        }
        /// <summary>
        /// Clears and updates the daily clients from the new list.
        /// </summary>
        public void UpdateDailyClients(List<ClientData> clients, bool includesReturning)
        {
            dailyClients.Clear();
            //Clear the returning clients state if they've been added to daily clients
            if (includesReturning)
            {
                state.Clients.Clear();
            }

            foreach(var c in clients)
            {
                if (c == null) throw new ArgumentNullException(nameof(c));
                if (Clients.Any(cl => cl.Id == c.Id))
                    throw new ArgumentException("Client ID already exists.", nameof(c));
                dailyClients.Add(c);
            }
        }

        /// <summary>Empties today's client list.</summary>
        public void ClearDailyClients()
        {
            dailyClients.Clear();
        }
        /// <summary>Removes one client from today's list by its index.</summary>
        public void RemoveDailyClient(int index)
        {
            dailyClients.RemoveAt(index);
        }

        /// <summary>Adds one to the current day. Called when a day ends without a game over.</summary>
        public void AdvanceDay()
        {
            state.Player.CurrentDay = checked(state.Player.CurrentDay + 1);
        }

        /// <summary>
        /// Saves the DataManager's SaveData object.
        /// </summary>
        public async Awaitable SaveGame()
        {
            await saveSystem.SaveGame(state);
            HasSavedGame = true;
        }

        /// <summary>
        /// Wipes the game back to a fresh day 1 with a new seed (NEW GAME on the start screen).
        /// The player gets a brand new PlayerData, so every stat starts from its default without listing them here.
        /// The researcher and client lists are cleared IN PLACE instead, because ResearcherGenerator holds a read-only
        /// view of that exact list. Doesn't touch the save on disk: FirmController deletes that.
        /// </summary>
        public void StartNewGame(int seed, bool keepGameOverCount = false)
        {
            state.Seed = seed;

            int gameOvers = keepGameOverCount ? state.Player.GameOverCount : 0;
            SetPlayer(new PlayerData { CurrentDay = 1, GameOverCount = gameOvers });

            state.Researchers.Clear();   // FirmController generates a fresh pool next
            state.Clients.Clear();       // no one is returning tomorrow
            dailyClients.Clear();
        }

        /// <summary>
        /// Swaps in a whole new PlayerData. PlayerDataReadonly wraps one PlayerData object (and its dictionaries),
        /// so it's rebuilt around the new one. Nothing keeps the old wrapper: scripts read DataManager.PlayerData each time.
        /// </summary>
        private void SetPlayer(PlayerData player)
        {
            state.Player = player;
            PlayerData = new PlayerDataReadonly(player);
        }

        /// <summary>
        /// Sets one upgrade's level (upgrade id -> level). Level 0 removes it, so the save only lists upgrades
        /// that were bought. UpgradeController calls this when an upgrade is bought.
        /// </summary>
        public void SetUpgradeLevel(string upgradeId, int level)
        {
            if (string.IsNullOrEmpty(upgradeId)) throw new ArgumentException("An upgrade needs an id.", nameof(upgradeId));
            if (level > 0) state.Player.OwnedUpgrades[upgradeId] = level;
            else state.Player.OwnedUpgrades.Remove(upgradeId);
        }

        /// <summary>The day 4 quiz was finished (or not). Saved with the game.</summary>
        public void SetMidGameQuizTaken(bool taken)
        {
            state.Player.MidGameQuizTaken = taken;
        }

        /// <summary>One client request finished. Counted for the game summary (DayResult.IsFailure decides which way).</summary>
        public void RecordRequestResult(bool correct)
        {
            if (correct) state.Player.RequestsCorrect++;
            else state.Player.RequestsIncorrect++;
        }

        /// <summary>A quiz was finished: adds its right and wrong answers to the game summary's totals.</summary>
        public void RecordQuizResults(int correct, int incorrect)
        {
            state.Player.QuizCorrect += Mathf.Max(0, correct);
            state.Player.QuizIncorrect += Mathf.Max(0, incorrect);
        }

        /// <summary>A day ended in a game over. Adds one to the count (a restore never takes it back).</summary>
        public void RecordGameOver()
        {
            state.Player.GameOverCount++;
        }

        /// <summary>True while the game over screen is waiting for Restart Day / Restart Game. Saved with the game.</summary>
        public void SetGameOverPending(bool pending)
        {
            state.Player.GameOverPending = pending;
        }

        /// <summary>
        /// Remembers everything a day can change, the moment the day starts (FirmController.StartDay calls this).
        /// The snapshot IS a save, kept in memory as JSON: the same mapper and the same JSON the save file uses.
        /// So anything that gets saved is also restored by Restart Day, with no list of fields to keep up to date.
        /// Turning it into JSON text also makes it a true copy: nothing the day changes can reach it.
        /// </summary>
        public DayStartSnapshot CaptureDayStart()
        {
            return new DayStartSnapshot
            {
                Day = state.Player.CurrentDay,
                SaveJson = JsonConvert.SerializeObject(SaveDataMapper.ToApiDto(state)),
                RequestIds = dailyClients.Where(c => c != null).Select(c => c.RequestId).ToList(),
            };
        }

        /// <summary>
        /// Puts the game back to how it was when the day started (a game over), by loading the snapshot like a save.
        /// The game over count and GameOverPending are kept as they are now, so the game over itself isn't undone.
        /// Researchers and returning clients are copied back IN PLACE (ResearcherGenerator holds a view of that list).
        /// After this, FirmController respawns the researchers (their data objects are new) and refreshes the upgrades.
        /// </summary>
        public void RestoreDayStart(DayStartSnapshot snapshot)
        {
            if (snapshot == null) return;

            // a fresh object from the JSON every time, so a second game over on the same day can restore again
            SaveData saved = SaveDataMapper.FromApiDto(JsonConvert.DeserializeObject<ApiSaveDto>(snapshot.SaveJson), state.Seed);

            saved.Player.GameOverCount = state.Player.GameOverCount;
            saved.Player.GameOverPending = state.Player.GameOverPending;
            SetPlayer(saved.Player);

            UpdateResearchers(saved.Researchers);

            state.Clients.Clear();
            state.Clients.AddRange(saved.Clients);
            dailyClients.Clear();
        }

        /// <summary>Deletes the save. There's nothing to CONTINUE afterwards.</summary>
        public async Awaitable DeleteSave()
        {
            HasSavedGame = false;
            await saveSystem.DeleteSave();
        }

        /// <summary>Every request from ResearchFrenzyRequests.csv.</summary>
        public IReadOnlyList<RequestData> GetRequests() => Requests.Requests;

        // --- money. Only GameLogic.MoneyController calls these, so every change goes through one place and fires one event ---

        /// <summary>Adds earned money. It counts toward the total earned (the score) too.</summary>
        public void AddMoney(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            state.Player.CurrentMoney = checked(state.Player.CurrentMoney + amount);
            state.Player.TotalMoneyEarned = checked(state.Player.TotalMoneyEarned + amount);
        }

        /// <summary>Takes money for a purchase. MoneyController.TrySpend has already checked there's enough.</summary>
        public void SpendMoney(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > state.Player.CurrentMoney) throw new InvalidOperationException("Not enough money. Use MoneyController.TrySpend.");
            state.Player.CurrentMoney -= amount;
        }

        /// <summary>
        /// Saves the player's answer for a request: the methodology (step two) and the approach (step one).
        /// The request won't come back as a returning client after this. Pays nothing: the caller decides that.
        /// </summary>
        /// <returns>True the first time this request is answered (so it's worth paying for), false if it was answered before.</returns>
        public bool RecordStudy(int requestId, ResearchApproach approach, int methodologyId)
        {
            if (methodologyId < 0) throw new ArgumentOutOfRangeException(nameof(methodologyId));

            bool answeredBefore = state.Player.Studies.TryGetValue(requestId, out StudyRecord before) && before.IsAnswered;

            // the latest answer is always kept, even when it isn't paid for again
            state.Player.Studies[requestId] = new StudyRecord(methodologyId, approach);
            state.Clients.RemoveAll(c => c.RequestId == requestId);
            return !answeredBefore;
        }

        /// <summary>Everything that was wrong in the config spreadsheets this time (empty if all good).</summary>
        public ConfigReport ConfigReport { get; private set; }

        /// <summary>
        /// Reads the config spreadsheets in Assets/Resources/Config:
        /// methodologies.csv first (requests name their methods, so the names must be known), then requests.csv,
        /// then the approaches and the quiz questions. Every spreadsheet is read here, once, at startup, and any
        /// problems in any of them come out as one warning.
        /// </summary>
        private RequestList InitializeRequestData()
        {
            ConfigReport = new ConfigReport();
            var requests = new RequestList();

            // 1. methodologies (MethodLibrary keeps them for the whole game)
            MethodLibrary.LoadFromConfigFolder(ConfigReport);

            // 2. requests, with method names turned into methodology IDs
            string requestsText = ConfigFiles.Read(RequestConfig.FileName, ConfigReport);
            if (requestsText != null)
                requests.Requests = RequestConfig.Parse(requestsText, MethodLibrary.GetAll(), ConfigReport);

            // 3. the approach text (codex + match screen) and 4. the quiz questions
            ApproachLibrary.Load(ConfigReport);
            QuizLibrary.Load(ConfigReport);

            Debug.Log($"DataManager: loaded {MethodLibrary.GetAll().Count} methodologies, {requests.Requests.Count} requests, " +
                      $"the approaches and the quizzes from {ConfigFiles.Folder}");
            ConfigFiles.Log(ConfigReport);   // one warning listing every problem, with file and row
            return requests;
        }
    }

    /// <summary>Live read-only player data. </summary>
    public sealed class PlayerDataReadonly
    {
        private readonly PlayerData player;
        /// <summary>Money the player has right now.</summary>
        public int CurrentMoney => player.CurrentMoney;
        /// <summary>All money earned this game, before spending.</summary>
        public int TotalMoneyEarned => player.TotalMoneyEarned;
        /// <summary>The day being played, starting at 1.</summary>
        public int CurrentDay => player.CurrentDay;
        /// <summary>True once the mid-game quiz has been answered, so it isn't shown again after a load.</summary>
        public bool MidGameQuizTaken => player.MidGameQuizTaken;
        /// <summary>How many days have ended in a game over.</summary>
        public int GameOverCount => player.GameOverCount;
        /// <summary>True if the game was saved or closed on the game over screen. The start screen sends the player back to that choice.</summary>
        public bool GameOverPending => player.GameOverPending;
        /// <summary>Requests handled correctly (good matches and correct rejections).</summary>
        public int RequestsCorrect => player.RequestsCorrect;
        /// <summary>Requests handled wrongly (wrong matches and wrong rejections).</summary>
        public int RequestsIncorrect => player.RequestsIncorrect;
        /// <summary>Quiz questions answered correctly, both quizzes together.</summary>
        public int QuizCorrect => player.QuizCorrect;
        /// <summary>Quiz questions answered wrongly, both quizzes together.</summary>
        public int QuizIncorrect => player.QuizIncorrect;
        /// <summary>Every request the player has answered, by request id, with the methodology and approach they picked.</summary>
        public IReadOnlyDictionary<int, StudyRecord> Studies { get; }
        /// <summary>Upgrade levels owned, by upgrade id (as a string, for JSON).</summary>
        public IReadOnlyDictionary<string, int> OwnedUpgrades { get; }

        internal PlayerDataReadonly(PlayerData player)
        {
            this.player = player;
            Studies = new ReadOnlyDictionary<int, StudyRecord>(player.Studies);
            OwnedUpgrades = new ReadOnlyDictionary<string, int>(player.OwnedUpgrades);
        }
    }

    /// <summary>
    /// The game as it was when a day started (DataManager.CaptureDayStart). Restart Day puts it back (RestoreDayStart).
    /// SaveJson is the whole save in the same JSON format the save file uses.
    /// RequestIds are the day's clients, so the replay has the same ones.
    /// </summary>
    public class DayStartSnapshot
    {
        /// <summary>The day the snapshot was taken at.</summary>
        public int Day;
        /// <summary>The whole save, as the same JSON the save file uses.</summary>
        public string SaveJson;
        /// <summary>The request ids of the day's planned clients, so a restarted day gets the same clients.</summary>
        public List<int> RequestIds;
    }
}
