# API

## Local save format

`LocalSaveSystem` stores the same `ApiSaveDto` inside a header:

```json
{ "version": 1, "seed": 12345, "saved_at_utc": "2026-12-09T18:00:00Z", "data": { /* ApiSaveDto */ } }
```

| Platform | Location |
|---|---|
| Editor | `Assets/LocalSaves/save.json` |
| Desktop | `<persistentDataPath>/Saves/save.json` |
| WebGL | `localStorage["ResearchFrenzy/save.json"]` |

Also written: `mid-game.json`, `post-game.json`, `end-game.json`, and `save.broken.json` when a save can't be parsed.

## C# public API

### Persistence contracts

```csharp
public interface ISaveSystem {
    Awaitable SaveGame(SaveData saveData);
    Awaitable<SaveData> LoadGame();
    Awaitable EndGame(PlayerData finalPlayerState);
    Awaitable SaveQuizData(QuizType quizType, Dictionary<int, int> responses);
    Awaitable DeleteSave();
}

public interface ISaveStorage {
    bool Exists(string name); string Read(string name);
    void Write(string name, string text); void Delete(string name); string Describe();
}

public interface ISceneInitializable { void InitializeScene(GameSystems gameSystems); }

public interface IDataLogSink { void Write(LogEvent e); void Flush(bool force); string Describe(); }
```

## Adding a new save backend

The game doesn't care where saves go. `GameInitializer` picks a save system at startup, hands it to `DataManager`, and every load, save and delete goes through it. To store saves somewhere new (a different server, a platform SDK, a cloud database), write one class and switch to it. No gameplay code changes.

### What the game calls, and when

| Method | Called | Must do |
|---|---|---|
| `LoadGame()` | Once, at startup (`DataManager.CreateAsync`) | Return the saved game, or a new game if there is none. Never return null |
| `SaveGame(SaveData)` | Day summary SAVE & CONTINUE / SAVE & QUIT, and after the mid-game quiz | Store the whole save, replacing the last one |
| `DeleteSave()` | NEW GAME, and when the game is finished | Remove the save, so the next `LoadGame()` starts a new game |
| `SaveQuizData(QuizType, answers)` | Not called yet (see Open items) | Store one quiz's answers: question id → option index |
| `EndGame(PlayerData)` | Not called yet (see Open items) | Store the final player state |
| `Describe()` | At startup | Return a short "where saves go" text for the Console and the data log |

### 1. Write the save system

Add `Assets/Scripts/Bootstrap/MySaveSystem.cs`. The four `/* ... */` spots are where your backend's own calls go: SDK calls, or `UnityWebRequest` for a web service.

```csharp
using System.Collections.Generic;
using GameDataObjects;
using Interfaces;
using Newtonsoft.Json;
using UnityEngine;

namespace Bootstrap
{
    /// <summary>Saves the game to ... </summary>
    public class MySaveSystem : BaseSaveSystem
    {
        private readonly string playerId;
        private readonly int newGameSeed;

        /// <param name="address">Where the backend is (URL, project id...). Stored in apiBaseUrl.</param>
        /// <param name="playerId">Whose save this is.</param>
        /// <param name="newGameSeed">Seed for a brand new game.</param>
        public MySaveSystem(string address, string playerId, int newGameSeed) : base(address)
        {
            this.playerId = playerId;
            this.newGameSeed = newGameSeed;
        }

        /// <inheritdoc/>
        public override string Describe() => "my backend (" + apiBaseUrl + ")";

        /// <inheritdoc/>
        public override async Awaitable<SaveData> LoadGame()
        {
            string json = await /* read this player's save; null if there is none */;

            if (string.IsNullOrEmpty(json))
                return new SaveData { Seed = newGameSeed, Player = new PlayerData { CurrentDay = 1 } };   // new game

            StoredSave stored = JsonConvert.DeserializeObject<StoredSave>(json);
            return SaveDataMapper.FromApiDto(stored.data, stored.seed);   // sets IsFromSave = true
        }

        /// <inheritdoc/>
        public override async Awaitable SaveGame(SaveData saveData)
        {
            string json = JsonConvert.SerializeObject(new StoredSave
            {
                seed = saveData.Seed,
                data = SaveDataMapper.ToApiDto(saveData),
            });
            await /* write json as this player's save, replacing the old one; throw if it fails */;
        }

        /// <inheritdoc/>
        public override async Awaitable DeleteSave()
        {
            await /* remove this player's save */;
        }

        /// <inheritdoc/>
        public override async Awaitable SaveQuizData(QuizType quizType, Dictionary<int, int> responses)
        {
            string json = JsonConvert.SerializeObject(responses);
            await /* store json for this player and quizType */;
        }

        /// <inheritdoc/>
        public override async Awaitable EndGame(PlayerData finalPlayerState)
        {
            string json = JsonConvert.SerializeObject(SaveDataMapper.ToApiPlayer(finalPlayerState));
            await /* store json as this player's final result */;
        }

        // what is stored: the seed plus the save in the game's standard JSON shape
        private class StoredSave
        {
            public int seed;
            public ApiSaveDto data;
        }
    }
}
```

If the backend is a web service, each `/* ... */` becomes a request like this:

```csharp
using (UnityWebRequest req = UnityWebRequest.Put(apiBaseUrl + "/saves/" + playerId, json))
{
    req.method = "PUT";
    req.SetRequestHeader("Content-Type", "application/json");
    await req.SendWebRequest();
    if (req.result != UnityWebRequest.Result.Success)
        throw new System.Exception("save failed: " + req.error);
}
```

Add `using UnityEngine.Networking;` for `UnityWebRequest`. For a read, use `UnityWebRequest.Get` and return `req.downloadHandler.text`, or null on a 404.

### 2. Switch the game to it

In `Assets/Scripts/Bootstrap/GameInitializer.cs`:

1. Add the option to the Inspector choice:

```csharp
public enum SaveBackend
{
    Local,
    Api,
    MyBackend,
}
```

2. In `CreateDataManager`, add a branch above the others:

```csharp
if (saveBackend == SaveBackend.MyBackend)
{
    try
    {
        saveSource = "my_backend";   // shows up in the data log's save_loaded event
        return await DataManager.CreateAsync(new MySaveSystem("<your backend address>", playerId, seed));
    }
    catch (Exception e)
    {
        Debug.LogWarning($"GameInitializer: couldn't load from my backend ({e.Message}). Saving on this device instead.");
    }
}
```

The `catch` makes the game fall back to a local save if your backend is unreachable at startup. If players must never save locally, replace the warning with `throw;`. Startup then stops with an error instead.

3. In the Bootstrap scene, select the `GameInitializer` object and set **Save Backend** to `MyBackend`.

### Rules the new backend must follow

- **Never return null from `LoadGame`.** No save means a new game. `DataManager` throws on null.
- **Store the seed with the save.** A loaded game must get its original seed back, or different clients and researchers appear.
- **Set `IsFromSave` only for a real save.** `SaveDataMapper.FromApiDto` does this. It decides whether the start screen shows CONTINUE.
- **Store the whole `SaveData`.** That's the seed, player, every researcher (hired or not) and the returning clients. Using `SaveDataMapper.ToApiDto` keeps the same JSON shape as the other two backends, so saves can be moved between them.
- **Never block in WebGL.** Everything must be `async`/`await`: no `.Wait()`, no `Thread.Sleep`, no synchronous network calls. A web service on another domain must allow the game's origin (CORS).
- **Throw when a save fails.** The day summary catches it, tells the player, and logs `game_saved` with `success: false`.
- **Keep the mapper in step with new fields.** A field added to `PlayerData` must also go in `ApiPlayerDto` and both directions of `SaveDataMapper`, or it won't be stored.
- **Player id.** `GameInitializer` passes a fixed test id (`_playerId`) today. Replace it with the real logged-in player's id from your platform.


### FirmController (entry point for gameplay)

| Member | Description |
|---|---|
| `Clock`, `Clients`, `Research`, `MoneyController`, `Upgrades`, `Today` | Sub-systems and the current `DayResult` |
| `OnGameStarted(int starter)` | New game with the chosen starter; deletes any old save |
| `ContinueSavedGame()` | Restore the lab from the loaded save (no day started) |
| `NextDay()`, `EndDay(DayEndReason)`, `RestartDay()`, `PrepareRestartGame()` | Day flow |
| `SpawnNextClient()` | Let the next client in if the doors are open |
| `Hire(ResearcherData)` → `bool` | Paid hire into the first free cubicle |
| `GetHireCandidates()`, `HasFreeCubicle()`, `CanAffordHire`, `HireCost`, `HiredResearchers()` | Hiring queries |
| `SaveGame()` → `Awaitable<bool>`, `LastSaveError`, `DeleteSaveInBackground()` | Saving |
| `RecordQuizResults(int, int)`, `MarkMidGameQuizTaken()`, `GetGameSummary()`, `WinGame()` | Quizzes and end of game |
| `CurrentDay`, `TotalDays`, `IsMidDay`, `IsLastDay`, `DayLength`, `WaitingSeats`, `HasSavedGame`, `GameOverPending`, `GameOverCount`, `MidGameQuizTaken` | State |
| `event DayStarted(int)`, `DayEnded(int)`, `DayFailed(DayResult)`, `ClientResolved(ClientResult)` | Events |

### Controllers

| Class | Key members |
|---|---|
| `DayClock` | `TimeLeft`, `Phase`, `IsDayRunning`, `IsClosing`, `DoorsOpen`, `Tick(dt)`, `StartDay`, `StartClosing`, `StartWrapUp`, `EndDay`, `OnTimerModeChanged` |
| `ClientController` | `TakeOnClient`, `CanTakeOn`, `FollowingClient`, `StopFollowing`, `RejectRequest`, `SendToWaitingRoom`, `CanSendToWaitingRoom`, `WaitingSeats`, `WaitingCount`, `SendHomeUntilTomorrow`, `SendAway`, `LetNextClientIn`, `AnyoneInLab`, `InLabCount`, `CountUnhelped`, `ClearForDayEnd` |
| `ResearchController` | `StartResearch(client, researcher, approach, methodId)` → `MatchGrade`, `CanCollect`, `CollectResearch`, `HandleResearchFinished`, `WrapUpForDayEnd`, `UnlockedMethodCount`, `ActiveCount`, `event ResearchStarted` |
| `MoneyController` | `Money`, `CanAfford`, `Earn`, `TrySpend`, `event MoneyChanged(int delta)` |
| `UpgradeController` | `All`, `GetLevel`, `IsMaxed`, `GetNextCost`, `CanBuy`, `TryBuy`, `Total(UpgradeEffect)`, `ExtraDaySeconds`, `ExtraDailyClients`, `ExtraWaitingSeats`, `ExtraPatienceSeconds`, `Refresh`, `event UpgradePurchased`, `event UpgradesChanged` |

### Pure rules

| Class | Members |
|---|---|
| `StudyScoring` | `Grade(request, approach, methodId)` → `MatchGrade`; `Score` → `StudyOutcome` (Best/Good/Wrong); `IsCorrectApproach`; `IsCorrectReject` |
| `ResearchSession` | `DurationFor(researcher, baseSeconds)` = base / speed; `QualityMultiplier` = 1 + bonus × (quality − 1); `RewardFor` (round half up) |
| `ResearcherLevels` | `LevelFor(xp)` (0/2/5/10 XP → levels 1–4), `XpForLevel`, `XpForNextLevel`, `UnlockedMethodsAt(level)`, `MaxLevel` |
| `DayResult` | `Results`, `LevelUps`, `Best`, `Good`, `Wrong`, `CorrectRejects`, `WrongRejects`, `Lost`, `Unhelped`, `Total`, `Failed`, `Passed`, `FailShare`, `Earned`, `IsGameOver`, static `IsFailure(outcome)` |
| `GameSeed` | `Set`, `EnsureInitialized`, `CreateRandom(stream)`, `CreateRandom(stream, key)`, `Shuffle` |
| `TimerSettings` / `SoundSettings` | `Mode`, `LengthMultiplier`, `TimersRun`, `Set`, `event Changed` / `Master`, `Effects`, `Clicks`, `Set`, `event Changed` |

### Data log event types

Fields for each event: [data-logging.md](data-logging.md).


| Category | Types |
|---|---|
| `session` | `session_start`, `save_loaded`, `game_start`, `session_paused`, `session_resumed`, `session_reopened`, `session_end`, `session_interrupted` |
| `day` | `day_start`, `day_closing`, `day_result`, `day_end`, `game_saved` |
| `process` | `client_enter`, `client_greeted`, `client_following`, `client_sent_to_waiting`, `client_reengaged`, `match_screen_opened`, `match_screen_closed`, `client_matched`, `research_finished`, `client_leave`, `client_interrupted`, `client_untracked` |
| `learning` | `question_posted`, `question_answered`, `question_dismissed`, `approach_chosen`, `match_answered` |
| `quiz` | `quiz_start`, `quiz_question_start`, `quiz_question_answer`, `quiz_end`, `quiz_interrupted` |
| `firm` | `researcher_hired`, `researcher_xp`, `researcher_level_up` |
| `game` | `game_over`, `game_over_choice`, `game_won`, `final_screen_action` |
| `settings` | `timer_mode_changed` |

Every line carries the envelope `event_id`, `session_id`, `player_id`, `seq`, `ts_utc`, `t`, `category`, `type`, `day`, `day_time_left`, `build_version`, `schema_version`, `data`.
