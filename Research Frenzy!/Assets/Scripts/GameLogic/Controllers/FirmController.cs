using System;
using System.Collections.Generic;
using System.Linq;
using Bootstrap;
using Clients;
using DataLogging;
using GameLogic.Upgrades;
using Interfaces;
using Researchers;
using UnityEngine;

namespace GameLogic.Controllers
{
    /// <summary>
    /// The game's settings, and the day-to-day progress of the game. It makes and connects the
    /// DayClock, ClientController, ResearchController and MoneyController, which have the rest of the rules.
    /// </summary>
    /// <remarks>
    /// FirmController - goes on the Lab Systems object in the Research_Lab scene (it's the scene's ISceneInitializable).
    /// It holds the game's settings (everything in its Inspector) and connects the pieces that run the game:
    ///   Clock    (DayClock)     the day timer and which part of the day it is (DayPhase)
    ///   Clients  (ClientController)   the entrance, waiting room, following, "We can't help", "Come back tomorrow", lost clients
    ///   Research (ResearchController) MATCH, research sessions, collecting results, researcher XP and levels
    ///   MoneyController   (MoneyController)       every change to the money
    /// The screens only show things and pass on clicks to those pieces (Firm.Clients.TakeOnClient, Firm.Research.StartResearch...).
    /// What's left in this file is the game's progress from day to day:
    ///   a new game / continuing a save -&gt; StartDay -&gt; Update (the timer, letting clients in) -&gt; EndDay
    ///   -&gt; the shop and day summary (DayEnded), or a game over (DayFailed) -&gt; NextDay / RestartDay ... -&gt; the win.
    /// Every finished client ends in FinishClient: the answer is saved and paid for, added to Today (a DayResult, the one
    /// record of the day), counted for the game summary, and then announced with ClientResolved.
    /// EndDay checks Today: if at least Fail Share For Game Over (half) of today's requests failed, the game is rolled back
    /// to how it was when the day started (DataManager.RestoreDayStart), the game over is counted and saved, and DayFailed
    /// fires INSTEAD of DayEnded, so there's no shop and no day summary. The game over screen then calls RestartDay or
    /// PrepareRestartGame.
    /// day 1 of a new game is scripted around the starter: an unresearchable request first, then two the
    /// starter can answer with their best method.
    /// </remarks>
    public class FirmController : MonoBehaviour, ISceneInitializable
    {
        [Header("Rewards")]
        [Tooltip("Money for a match, by whether step one (approach) was right and how good step two (methodology) was.")]
        [SerializeField] private MatchTable matchRewards = new MatchTable(100, 50, 25, 50, 25, 0);
        [Tooltip("\"We can't help\" on a request that can't be researched. Turning away a researchable one pays 0.")]
        [SerializeField] private int correctRejectReward = 50;

        [Header("Researchers")]
        [Tooltip("XP a researcher gets when the player collects a study, by how it was matched. " +
                 "2 XP = level 2, 5 = level 3, 10 = level 4 (ResearcherLevels.cs).")]
        [SerializeField] private MatchTable matchExperience = new MatchTable(2, 1, 0, 1, 1, 0);

        [Tooltip("Money taken when a researcher is hired in the shop. The starting researcher picked on the start screen is free.")]
        [SerializeField, Min(0)] private int hireCost = 200;

        [Header("Research sessions")]
        [Tooltip("Seconds a client spends with a researcher, before speed. Speed divides it: speed 2 = half as long.")]
        [SerializeField, Min(0f)] private float baseResearchSeconds = 20f;
        [Tooltip("Extra money per quality level above 1. 0.25 = quality 1 pays x1, quality 2 x1.25, quality 3 x1.5.")]
        [SerializeField, Min(0f)] private float qualityBonusPerLevel = 0.25f;

        [Header("Day")]
        [Tooltip("Seconds in a day before Clock upgrades.")]
        [SerializeField, Min(1f)] private float baseDayLength = 180f;
        [Tooltip("DAY TIMER GROWTH: seconds added to the day for every day after day 1. 30 = day 1 is Base Day Length, " +
                 "day 2 is +30s, day 3 is +60s... The Clock upgrade is added on top, and EXTENDED TIME multiplies the total.")]
        [SerializeField, Min(0f)] private float extraSecondsPerDay = 30f;
        [Tooltip("Days in a full game. The day summary after the last one is the end of the game.")]
        [SerializeField, Min(1)] private int totalDays = 7;

        [Header("Waiting room")]
        [Tooltip("Clients who can sit in the waiting area before any Couch upgrades.")]
        [SerializeField, Min(0)] private int baseWaitingSeats = 3;

        [Header("Clients coming in")]
        [Tooltip("Seconds between one client walking in and the next. The next one also waits until the entrance is " +
                 "free (the client there was helped, or went to the waiting room).")]
        [SerializeField, Min(0f)] private float secondsBetweenClients = 12f;
        [Tooltip("Seconds a client waits at the entrance to be greeted. Then they go to the waiting room by themselves " +
                 "(and leave dissatisfied if every seat is taken). Their patience only starts in the waiting room.")]
        [SerializeField, Min(0f)] private float entranceWaitSeconds = 15f;


        [Header("Quiz")]
        [Tooltip("The mid-game quiz opens after this day's summary (once per game).")]
        [SerializeField, Min(1)] private int midGameQuizDay = 4;

        [Header("First day")]
        [Tooltip("Ticked: day 1 of a new game starts with a request that can't be researched, then two the starter " +
                 "researcher can answer with their BEST method. Untick to get a normal random day 1 (handy for testing).")]
        [SerializeField] private bool scriptedFirstDay = true;

        [Header("Game over")]
        [Tooltip("Untick to turn game overs off (handy for testing the later days).")]
        [SerializeField] private bool enableGameOver = true;
        [Tooltip("Share of today's requests that must fail for a game over, checked when the day ends. " +
                 "0.5 = half or more. What counts as failed is DayResult.IsFailure (wrong method, wrong reject, client lost).")]
        [SerializeField, Range(0.05f, 1f)] private float failShareForGameOver = 0.5f;
        [Tooltip("Ticked: clients nobody finished helping when the day ended (at the entrance, waiting, following, or " +
                 "still outside) count as failed requests. Unticked: they don't count at all.")]
        [SerializeField] private bool countUnhelpedAsFailed = true;
        [Tooltip("Ticked: Restart Game keeps the game over count, so the game summary at the end shows every game " +
                 "over. Unticked: Restart Game starts the count again from 0.")]
        [SerializeField] private bool keepGameOversOnRestartGame = true;

        [Header("Timer options (accessibility)")]
        [Tooltip("How much longer patience and the day last when the player picks EXTENDED TIME. 1.5 = 50% longer. " +
                 "NO TIME LIMIT turns both timers off. The player picks on the start screen or the HUD's SETTINGS button.")]
        [SerializeField, Range(1f, 4f)] private float extendedTimeMultiplier = 1.5f;

        [Header("Lab scene components")]
        [SerializeField] private ClientGenerator clientGenerator;
        [SerializeField] private ResearcherGenerator researcherGenerator;
        [SerializeField] private ClientSpawner clientSpawner;
        [SerializeField] private ResearcherSpawner researcherSpawner;

        [Header("Sounds")]
        [Tooltip("Plays every sound below. Found on this object if left empty.")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("Money earned from a study.")]
        [SerializeField] private AudioClip earnSound;
        [Tooltip("A day ends normally (before the shop and the day summary). Not on a game over.")]
        [SerializeField] private AudioClip dayEndSound;
        [Tooltip("The day failed: the game over screen opens.")]
        [SerializeField] private AudioClip gameOverSound;
        [Tooltip("The final quiz is done and the game is won.")]
        [SerializeField] private AudioClip gameWonSound;

        /// <summary>A day began (the timer is running). Gives the day number. Today is a fresh DayResult from here.</summary>
        public event Action<int> DayStarted;

        /// <summary>
        /// The day is over: the timer ran out, or there are no clients left today. Gives the day number.
        /// Fires once per day. DaySummary opens on this.
        /// </summary>
        public event Action<int> DayEnded;

        /// <summary>
        /// The day ended in a game over (at least half of its requests failed). Fires INSTEAD of DayEnded, after the
        /// game was rolled back to the start of the day. UIInitializer opens the game over screen on this.
        /// </summary>
        public event Action<DayResult> DayFailed;

        /// <summary>
        /// Any client finished (matched, turned away or lost), with their request and the methodology picked.
        /// It's already in Today when this fires, so listeners (the HUD) can just re-read Today.
        /// </summary>
        public event Action<ClientResult> ClientResolved;

        // ---------- the pieces ----------

        /// <summary>The day timer and the day's phase. Made in Awake, so it's there before the game systems are.</summary>
        public DayClock Clock { get; private set; }

        /// <summary>Clients before they reach a researcher (the request and referral screens use this).</summary>
        public ClientController Clients { get; private set; }

        /// <summary>MATCH, research sessions and researcher XP (the match screen uses this).</summary>
        public ResearchController Research { get; private set; }

        /// <summary>Every change to the money goes through here. The HUD and shop listen to MoneyController.MoneyChanged.</summary>
        public MoneyController MoneyController { get; private set; }

        /// <summary>The upgrades (on this same GameObject). Screens that show upgrades get them from here.</summary>
        public UpgradeController Upgrades => upgrades;

        /// <summary>
        /// How the current day is going (or how the last one went, until the next day starts): every finished client
        /// and level-up, the money they paid, and the counts. Null before the first day of this session.
        /// The HUD, Manage Firm and the day summary all read this, so they always show the same numbers.
        /// </summary>
        public DayResult Today { get; private set; }

        private DataManager dataManager;
        private UpgradeController upgrades;
        private DayStartSnapshot dayStart;       // the game as it was when today started, for Restart Day
        private bool keepGameOversOnNextNewGame; // set by PrepareRestartGame, used once by OnGameStarted

        // ---------- setting up ----------

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (upgrades == null) upgrades = GetComponent<UpgradeController>();
            ResolveLabComponents();

            Clock = new DayClock(() => DayLength);
            TimerSettings.ExtendedMultiplier = extendedTimeMultiplier;
            TimerSettings.Changed += OnTimerModeChanged;
        }

        private void Start()
        {
            Clock.ShowFullDay();   // so the HUD shows the full day before Start is pressed
        }

        /// <inheritdoc/>
        public void InitializeScene(GameSystems gameSystems)
        {
            dataManager = gameSystems.DataManager;

            if (researcherGenerator == null || researcherSpawner == null ||
                clientGenerator == null || clientSpawner == null)
                throw new InvalidOperationException(
                    "FirmController: assign the lab generators and spawners in the Inspector.");

            MoneyController = new MoneyController(dataManager);
            upgrades.Initialize(gameSystems, MoneyController);

            // ClientController first: the ResearchController needs it to stop clients following and send them away
            Clients = new ClientController(dataManager, clientSpawner,
                new ClientController.Settings
                {
                    SecondsBetweenClients = secondsBetweenClients,
                    EntranceWaitSeconds = entranceWaitSeconds,
                    CorrectRejectReward = correctRejectReward
                },
                () => WaitingSeats, FinishClient);

            Research = new ResearchController(
                new ResearchController.Settings
                {
                    Rewards = matchRewards,
                    Experience = matchExperience,
                    BaseResearchSeconds = baseResearchSeconds,
                    QualityBonusPerLevel = qualityBonusPerLevel
                },
                Clients, researcherGenerator, FinishClient, levelUp => Today?.Add(levelUp));

            // a client's research timer, and the player clicking to collect, are passed from ClientController to the desk
            Clients.ConnectResearch(Research.HandleResearchFinished, Research.CollectResearch);

            researcherGenerator.Initialize(dataManager.Researchers);

            // no researchers loaded (a new game): generate the pool to pick a starter from
            if (researcherGenerator.Researchers.Count == 0)
            {
                var researchers = researcherGenerator.Generate();
                dataManager.UpdateResearchers(researchers);
            }
            clientGenerator.Initialize(dataManager.GetRequests());
            ApplyClientUpgrades();
            upgrades.UpgradesChanged += ApplyClientUpgrades;

            GameLog.AttachDayClock(() => CurrentDay, () => Clock.TimeLeft);
        }

        private void ResolveLabComponents()
        {
            // Inspector references also support components on other lab GameObjects.
            // Fall back to GetComponent when they share Lab Systems with this controller.
            if (clientGenerator == null) clientGenerator = GetComponent<ClientGenerator>();
            if (researcherGenerator == null) researcherGenerator = GetComponent<ResearcherGenerator>();
            if (clientSpawner == null) clientSpawner = GetComponent<ClientSpawner>();
            if (researcherSpawner == null) researcherSpawner = GetComponent<ResearcherSpawner>();
        }

        private void ApplyClientUpgrades()
        {
            clientGenerator.ExtraPatience = upgrades.ExtraPatienceSeconds;
        }

        private void OnDestroy()
        {
            if (upgrades != null) upgrades.UpgradesChanged -= ApplyClientUpgrades;
            TimerSettings.Changed -= OnTimerModeChanged;
            Clients?.UntrackAll();
        }

        private void OnTimerModeChanged(TimerMode oldMode, TimerMode newMode)
        {
            Clock.OnTimerModeChanged(oldMode, newMode);
            Debug.Log($"FirmController: timer option is now {newMode}.");
        }

        // ---------- every finished client ----------

        // ClientController (turned away, lost) and ResearchController (collected) call this once per client. The answer is saved,
        // paid for the first time a request is answered, added to Today and the game summary's totals, then announced
        private void FinishClient(ClientResult result)
        {
            if (result.Request != null &&
                dataManager.RecordStudy(result.Request.RequestId, result.Approach, result.MethodologyId) &&
                result.Reward > 0)
            {
                MoneyController.Earn(result.Reward);
                // while EndDay collects the last sessions there's one sound for all of them instead (EndDay)
                if (Clock.Phase != DayPhase.WrappingUp) PlaySound(earnSound, "Earn Sound");
            }

            Today?.Add(result);
            dataManager.RecordRequestResult(!DayResult.IsFailure(result.Outcome));
            ClientResolved?.Invoke(result);
        }

        // the sound slots that are empty, so each one is only warned about once
        private readonly HashSet<string> warnedMissingSounds = new HashSet<string>();

        // the second number is the volume: the Game Sounds slider in the sound panel (the Master slider is on top of it).
        // slotName is the field's name in the Inspector, for the warning when it's empty
        private void PlaySound(AudioClip clip, string slotName)
        {
            if (audioSource && clip)
            {
                audioSource.PlayOneShot(clip, SoundSettings.Effects);
                return;
            }
            if (!warnedMissingSounds.Add(slotName)) return;
            Debug.LogWarning(audioSource
                ? $"FirmController: {slotName} is empty on Lab Systems (Sounds), so nothing played."
                : $"FirmController: no AudioSource on Lab Systems, so {slotName} can't play. Add an AudioSource component.");
        }

        // ---------- hire screen ----------

        /// <summary>Researchers the player can hire right now (everyone not hired yet).</summary>
        public IReadOnlyList<ResearcherData> GetHireCandidates()
        {
            return researcherGenerator.GetUnhired();
        }

        /// <summary>True if there's an empty cubicle. The hire tab greys out HIRE when there isn't.</summary>
        public bool HasFreeCubicle() => FirstFreeCubicle() > 0;

        /// <summary>What hiring one researcher in the shop costs ($200 by default, "Hire Cost" in the Inspector).</summary>
        public int HireCost => hireCost;

        /// <summary>True if the player has at least HireCost. The hire tab greys out HIRE when they don't.</summary>
        public bool CanAffordHire => MoneyController != null && MoneyController.CanAfford(hireCost);

        /// <summary>HIRE in the shop. Checks the money, puts the researcher in the first free cubicle, then takes HireCost.</summary>
        /// <returns>False (and nothing is paid) if the player can't afford it, there's no free cubicle, or they're already hired.</returns>
        public bool Hire(ResearcherData researcher)
        {
            if (researcher == null) return false;
            if (!CanAffordHire)
            {
                Debug.Log($"Hiring {researcher.Name} costs ${hireCost}, but there's only ${MoneyController.Money}.");
                return false;
            }

            // place first, pay second: if placing fails (no desk) nothing has been paid, so nothing needs refunding
            if (HireResearcher(researcher) == null) return false;

            // can't fail: CanAffordHire was checked above and nothing in between spends money.
            // TrySpend fires MoneyChanged, so the HUD and the shop's money label update
            MoneyController.TrySpend(hireCost);
            Debug.Log($"Hired {researcher.Name} for ${hireCost} (${MoneyController.Money} left).");
            ResearcherLog.Hired(researcher, hireCost, MoneyController.Money);   // DATA LOG: researcher_hired
            return true;
        }

        // hires a researcher into the first free cubicle, for FREE. Hire (above) is the paid version for the shop.
        private Researcher HireResearcher(ResearcherData data)
        {
            if (data == null) return null;

            int cubicle = FirstFreeCubicle();
            if (cubicle > 0) return researcherSpawner.Hire(data, cubicle);

            Debug.Log("No free cubicles left.");
            return null;
        }

        // cubicles are numbered from 1. 0 = they're all taken
        private int FirstFreeCubicle()
        {
            for (int cubicle = 1; cubicle <= researcherSpawner.CubicleCount; cubicle++)
                if (researcherSpawner.IsCubicleFree(cubicle)) return cubicle;
            return 0;
        }

        /// <summary>Every hired researcher in the lab, in cubicle order (DebugSkipDay picks from these).</summary>
        public List<Researcher> HiredResearchers()
        {
            List<Researcher> hired = new List<Researcher>();
            for (int cubicle = 1; cubicle <= researcherSpawner.CubicleCount; cubicle++)
            {
                Researcher researcher = researcherSpawner.GetAtCubicle(cubicle);
                if (researcher != null) hired.Add(researcher);
            }
            return hired;
        }

        /// <summary>Seats in the waiting area: the base amount plus one per Couch level.</summary>
        public int WaitingSeats => baseWaitingSeats + upgrades.ExtraWaitingSeats;

        // ---------- SAVE GAME: starting a new game, or carrying on from the save ----------

        /// <summary>True when there's a saved game to carry on (the start screen shows CONTINUE).</summary>
        public bool HasSavedGame => dataManager != null && dataManager.HasSavedGame;

        /// <summary>
        /// START DAY 1 was pressed (StartScreen.GameStarted). Always a NEW game. selectedStarter is the card the
        /// player picked (0 = first row of ResearcherGenerator's Starting Researchers list).
        /// Carrying on a save is ContinueSavedGame (below). If there was a save, it's thrown away here (one save at a time).
        /// </summary>
        public void OnGameStarted(int selectedStarter)
        {
            // start from a clean slate, even if a save was loaded when the game opened.
            // A new seed too, so the new game doesn't get the same clients and researchers as the old one.
            // Without a save the seed from startup is kept (so GameInitializer's Override Seed still works)
            bool hadSave = dataManager.HasSavedGame;
            int seed = hadSave ? Environment.TickCount : dataManager.Seed;
            GameSeed.Set(seed);
            // after Restart Game the game over count can carry over (keepGameOversOnRestartGame)
            dataManager.StartNewGame(seed, keepGameOversOnNextNewGame);
            keepGameOversOnNextNewGame = false;
            if (hadSave) DeleteSaveInBackground();

            researcherSpawner.Clear();
            List<ResearcherData> pool = researcherGenerator.Generate();
            if (pool != null) dataManager.UpdateResearchers(pool);
            upgrades.Refresh();   // StartNewGame emptied the owned upgrades

            ResearcherData starter = researcherGenerator.GetStarter(selectedStarter);
            if (starter == null)
                Debug.LogError($"FirmController: there's no starter number {selectedStarter}. Check ResearcherGenerator's Starting Researchers list.");
            else
                HireResearcher(starter);

            // day 1's clients depend on who was picked, so they're made here
            SetDailyClients(starter);

            // DATA LOG: game_start (new_game true)
            GameLog.GameStarted(true, starter, researcherGenerator.GetHiredResearchers());

            StartDay();
        }

        /// <summary>
        /// CONTINUE was pressed on the start screen. The save was loaded when the game opened, so this only puts it
        /// back in the lab: the hired researchers in their cubicles and the upgrades. It does NOT start a day.
        /// The save was made at a day summary, so UIInitializer carries on from there: the mid-game quiz if
        /// it's due, then NextDay (or the final quiz after the last day).
        /// </summary>
        public void ContinueSavedGame()
        {
            upgrades.Refresh();   // the levels came in with the save, this shows them

            researcherSpawner.Clear();
            researcherSpawner.SpawnHired(researcherGenerator.GetHiredResearchers());

            // DATA LOG: game_start (new_game false)
            GameLog.GameStarted(false, null, researcherGenerator.GetHiredResearchers());
            Debug.Log($"FirmController: carrying on the saved game after day {CurrentDay}.");
        }

        /// <summary>Last error from SaveGame, or null if the last save worked. The day summary shows it.</summary>
        public string LastSaveError { get; private set; }

        /// <summary>
        /// Saves the game: money, day, answers, researchers (hired, XP, cubicle), upgrades and returning clients.
        /// The day summary calls this from SAVE &amp; CONTINUE and SAVE &amp; QUIT. Returns false if it failed
        /// (LastSaveError says why).
        /// </summary>
        public async Awaitable<bool> SaveGame()
        {
            int day = CurrentDay;
            try
            {
                await dataManager.SaveGame();
                LastSaveError = null;
                DayLog.Saved(day, true, null);   // DATA LOG: game_saved
                return true;
            }
            catch (Exception e)
            {
                LastSaveError = e.Message;
                DayLog.Saved(day, false, e.Message);   // DATA LOG: game_saved (failed)
                Debug.LogError("FirmController: the game couldn't be saved.");
                Debug.LogException(e);
                return false;
            }
        }

        private async void SaveInBackground()
        {
            await SaveGame();   // SaveGame catches its own errors and logs game_saved
        }

        /// <summary>Deletes the save (the game is over, or a new game replaced it). Errors only go to the Console.</summary>
        public async void DeleteSaveInBackground()
        {
            try
            {
                await dataManager.DeleteSave();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"FirmController: couldn't delete the old save ({e.Message}).");
            }
        }

        /// <summary>True once the day 4 quiz is done, so carrying on from a save doesn't ask it twice.</summary>
        public bool MidGameQuizTaken => dataManager != null && dataManager.PlayerData.MidGameQuizTaken;

        /// <summary>The mid-game quiz was finished. Remembered in the save (call SaveGame after).</summary>
        public void MarkMidGameQuizTaken() => dataManager.SetMidGameQuizTaken(true);

        // ---------- the day ----------

        /// <summary>
        /// Today's length: the base length, plus Extra Seconds Per Day for each day after day 1, plus the Clock upgrade.
        /// A Clock bought during the day counts from the next day.
        /// </summary>
        public float DayLength => (baseDayLength + DayGrowthSeconds + (upgrades != null ? upgrades.ExtraDaySeconds : 0f)) * TimerSettings.LengthMultiplier;

        // DAY TIMER GROWTH: the seconds today gets for being a later day. 0 on day 1
        private float DayGrowthSeconds => Mathf.Max(0, CurrentDay - 1) * extraSecondsPerDay;

        /// <summary>The day being played, from the save, so it carries over between sessions.</summary>
        public int CurrentDay => dataManager != null ? dataManager.PlayerData.CurrentDay : 1;

        /// <summary>Days in a full game.</summary>
        public int TotalDays => totalDays;

        /// <summary>True on the day the mid-game quiz comes after (Mid Game Quiz Day in the Inspector).</summary>
        public bool IsMidDay => CurrentDay == midGameQuizDay;
        /// <summary>True on the final day.</summary>
        public bool IsLastDay => CurrentDay >= totalDays;

        // today's clients: the scripted day 1 when there's a starter, otherwise the normal shuffled deck,
        // plus yesterday's "come back tomorrow" clients (there are none on day 1)
        // who comes in today. The ClientGenerator decides; this hands it what it needs and stores the result
        private void SetDailyClients(ResearcherData starter = null)
        {
            List<ClientData> clients = clientGenerator.PlanDay(
                dataManager.PlayerData.CurrentDay,
                upgrades.ExtraDailyClients,
                dataManager.GetUsedRequestIds(),
                dataManager.ReturningClients,
                scriptedFirstDay ? starter : null);
            dataManager.UpdateDailyClients(clients, true);
        }

        // starts the timer for the current day, and the first client comes in straight away.
        // Called by OnGameStarted, NextDay and RestartDay
        private void StartDay()
        {
            Clock.StartDay();
            Clients.StartDay();

            Today = new DayResult(CurrentDay);
            dayStart = dataManager.CaptureDayStart();
            Debug.Log($"FirmController: day {CurrentDay} started ({DayLength:0}s).");
            DayLog.Started(CurrentDay, DayLength, dataManager.Clients.Count);   // DATA LOG: day_start
            DayStarted?.Invoke(CurrentDay);

            SpawnNextClient();
        }

        /// <summary>
        /// Sends the next client of the day in through the entrance, if the doors are open and the entrance is free.
        /// Update does this every Seconds Between Clients. The demo "Spawn Client" button calls it too.
        /// </summary>
        public void SpawnNextClient()
        {
            if (Clients == null || !Clock.DoorsOpen) return;
            Clients.LetNextClientIn();
        }

        // the timer. Time.deltaTime is the seconds since the last frame, so this counts down in real seconds
        private void Update()
        {
            if (!Clock.IsDayRunning) return;

            if (Clock.Tick(Time.deltaTime))
            {
                // the time is up. If anyone is still in the firm, the doors close (no new clients)
                // and the day ends once the last one has left
                if (!AnyoneInFirm)
                {
                    EndDay(DayEndReason.Timer);
                    return;
                }
                StartClosing();
            }

            // the next client walks in every Seconds Between Clients, once the entrance is free
            if (Clock.DoorsOpen && Clients.ReadyForNextClient(Time.deltaTime))
                Clients.LetNextClientIn();

            EndDayIfEveryoneIsDone();
        }

        // someone with a researcher, waiting, following, at the entrance or waiting to be collected
        private bool AnyoneInFirm => Research.ActiveCount > 0 || Clients.AnyoneInLab;

        private void StartClosing()
        {
            Clock.StartClosing();
            int inLab = Clients.InLabCount;
            Debug.Log($"FirmController: day {CurrentDay}'s time is up. Waiting for {inLab} client(s) to leave before the day ends.");
            DayLog.Closing(CurrentDay, inLab, dataManager.Clients.Count);   // DATA LOG: day_closing
        }

        // ends the day early when today's list is empty and nobody is left in the lab. After the timer ran out
        // (closing) the clients still outside won't come in, so only the lab counts
        private void EndDayIfEveryoneIsDone()
        {
            if (Research.ActiveCount > 0) return;
            if (!Clock.IsClosing && dataManager.Clients.Count > 0) return;
            if (Clients.AnyoneInLab) return;
            EndDay(Clock.IsClosing ? DayEndReason.Timer : DayEndReason.NoClientsLeft);
        }

        /// <summary>
        /// Ends today: stops the timer, collects the last research sessions, checks for a game over and tells everyone.
        /// Called when the timer runs out and when there are no clients left (and by DebugSkipDay). Does nothing if the
        /// day already ended, so both happening doesn't open the day summary twice.
        /// reason is only for the data log (DayEndReason.Timer or NoClientsLeft; a game over is logged as Failed).
        /// </summary>
        public void EndDay(DayEndReason reason = DayEndReason.Other)
        {
            if (!Clock.IsDayRunning) return;
            float overtime = Clock.StartWrapUp();

            int earnedBeforeWrapUp = Today != null ? Today.Earned : 0;
            Research.WrapUpForDayEnd();

            int day = CurrentDay;
            Debug.Log($"FirmController: day {day} ended.");

            DayResult result = Today ?? (Today = new DayResult(day));   // stays as Today for the day summary
            result.EndReason = reason;
            result.OvertimeSeconds = overtime;
            if (countUnhelpedAsFailed)
            {
                result.Unhelped = Clients.CountUnhelped();
                // they count as incorrect in the game summary too (a game over rolls this back with everything else)
                for (int i = 0; i < result.Unhelped; i++) dataManager.RecordRequestResult(false);
            }
            result.IsGameOver = enableGameOver && result.Total > 0 && result.FailShare >= failShareForGameOver;

            // the day-end sound, plus one earn sound for everything collected at closing. Neither on a game over:
            // HandleGameOver plays the game over sound instead
            if (!result.IsGameOver)
            {
                PlaySound(dayEndSound, "Day End Sound");
                if (result.Earned > earnedBeforeWrapUp) PlaySound(earnSound, "Earn Sound");
            }

            // clean up the clients that may remain in the queue or in the firm
            Clients.ClearForDayEnd();
            dataManager.ClearDailyClients();
            Clock.EndDay();

            // DATA LOG: day_result, then day_end. A game over is logged as reason "failed", which also logs the
            // clients still in the lab as interrupted by the failed day
            DayLog.Result(result, failShareForGameOver, countUnhelpedAsFailed);
            DayLog.Ended(day, result.IsGameOver ? DayEndReason.Failed : reason,
                dataManager.PlayerData.CurrentMoney, dataManager.PlayerData.TotalMoneyEarned);

            if (result.IsGameOver)
            {
                HandleGameOver(result);
                return;
            }
            DayEnded?.Invoke(day);
        }

        /// <summary>
        /// Moves to the next day: day number +1 (saved), a fresh set of clients, the timer starts and the
        /// first client comes in. DaySummary calls this when the player presses Continue.
        /// Also how a saved game carries on (UIInitializer, after ContinueSavedGame).
        /// </summary>
        public void NextDay()
        {
            if (Clock.IsDayRunning) return;   // only between days
            if (IsLastDay)
            {
                Debug.Log("FirmController: that was the last day.");
                return;
            }

            dataManager.AdvanceDay();
            SetDailyClients();   // uses the new day number and skips requests already answered
            StartDay();
        }

        // ---------- GAME OVER ----------

        /// <summary>True when the save is waiting on the game over screen (CONTINUE shows it again).</summary>
        public bool GameOverPending => dataManager != null && dataManager.PlayerData.GameOverPending;

        /// <summary>How many days ended in a game over (saved with the game).</summary>
        public int GameOverCount => dataManager != null ? dataManager.PlayerData.GameOverCount : 0;

        /// <summary>
        /// The day failed. Counts the game over, puts the game back to how it was when the day started, saves that
        /// (with GameOverPending, so closing the game here and pressing CONTINUE brings the game over screen back)
        /// and fires DayFailed for the game over screen.
        /// </summary>
        private void HandleGameOver(DayResult result)
        {
            PlaySound(gameOverSound, "Game Over Sound");
            dataManager.RecordGameOver();
            RollBackToDayStart();
            dataManager.SetGameOverPending(true);
            Debug.Log($"FirmController: GAME OVER on day {result.Day} ({result.Failed} of {result.Total} requests failed). " +
                      $"Game overs so far: {GameOverCount}.");

            GameEndLog.GameOver(result, GameOverCount, dataManager.PlayerData.CurrentMoney);   // DATA LOG: game_over
            SaveInBackground();
            DayFailed?.Invoke(result);
        }

        // the money, answers, XP, hires and upgrades from the failed day are undone. Not the game over count
        private void RollBackToDayStart()
        {
            if (dayStart == null) return;   // no day was started this session (shouldn't happen)
            dataManager.RestoreDayStart(dayStart);

            // the researchers' data objects were rebuilt from the start-of-day snapshot,
            // so their bodies in the cubicles are made again from the new objects
            researcherSpawner.Clear();
            researcherSpawner.SpawnHired(researcherGenerator.GetHiredResearchers());

            // the levels were restored with the rest of the snapshot. Refresh fires UpgradesChanged,
            // so the patience bonus and the upgrade sprites follow too
            upgrades.Refresh();
        }

        /// <summary>
        /// RESTART DAY on the game over screen. Plays the same day again with the same clients (the game was
        /// already rolled back in HandleGameOver). If the game over came from a save (CONTINUE) there are no
        /// clients remembered, so the day gets a fresh set, the same way NextDay makes one.
        /// </summary>
        public void RestartDay()
        {
            if (Clock.IsDayRunning) return;
            GameEndLog.Choice(CurrentDay, GameOverChoice.RestartDay, GameOverCount);   // DATA LOG: game_over_choice
            dataManager.SetGameOverPending(false);

            if (dayStart != null && dayStart.Day == CurrentDay && dayStart.RequestIds.Count > 0)
            {
                List<ClientData> clients = new List<ClientData>();
                foreach (int requestId in dayStart.RequestIds)
                {
                    ClientData client = clientGenerator.CreateClientForRequest(requestId);   // patience bonus included
                    if (client != null) clients.Add(client);
                }
                dataManager.UpdateDailyClients(clients, true);
            }
            else
            {
                // day 1 is scripted around the starter, who is the only one hired on day 1
                ResearcherData starter = CurrentDay == 1 ? researcherGenerator.GetHiredResearchers().FirstOrDefault() : null;
                SetDailyClients(starter);
            }

            StartDay();
        }

        /// <summary>
        /// RESTART GAME on the game over screen. UIInitializer then shows the start screen's researcher pick,
        /// and START DAY 1 runs OnGameStarted as usual (which deletes the save and keeps the game over count).
        /// </summary>
        public void PrepareRestartGame()
        {
            GameEndLog.Choice(CurrentDay, GameOverChoice.RestartGame, GameOverCount);   // DATA LOG: game_over_choice
            dataManager.SetGameOverPending(false);
            keepGameOversOnNextNewGame = keepGameOversOnRestartGame;
        }

        // ---------- WIN SCREENS ----------

        /// <summary>A quiz was finished: its right / wrong answers go into the game summary's totals (saved).</summary>
        public void RecordQuizResults(int correct, int incorrect)
        {
            dataManager.RecordQuizResults(correct, incorrect);
        }

        /// <summary>Everything the game summary screen shows, from the save data.</summary>
        public GameSummary GetGameSummary()
        {
            PlayerDataReadonly p = dataManager.PlayerData;
            return new GameSummary
            {
                RequestsCorrect = p.RequestsCorrect,
                RequestsIncorrect = p.RequestsIncorrect,
                QuizCorrect = p.QuizCorrect,
                QuizIncorrect = p.QuizIncorrect,
                GameOvers = p.GameOverCount,
                TotalMoneyEarned = p.TotalMoneyEarned,
                MoneyLeft = p.CurrentMoney
            };
        }

        /// <summary>The final quiz is done: the game is won. Logs game_won and returns the summary to show.</summary>
        public GameSummary WinGame()
        {
            PlaySound(gameWonSound, "Game Won Sound");

            GameSummary summary = GetGameSummary();
            Debug.Log($"FirmController: game won. Score ${summary.TotalMoneyEarned}, {summary.GameOvers} game over(s).");
            GameEndLog.GameWon(summary, totalDays);   // DATA LOG: game_won
            return summary;
        }
    }
}
