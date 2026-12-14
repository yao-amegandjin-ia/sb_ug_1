# Architecture

## General design

The game is three Unity scenes loaded additively at startup, plus a set of plain C# objects that hold the rules.

| Scene | Owns | Entry component |
|---|---|---|
| `Bootstrap` | Everything that outlives a scene: the seed, the save (`DataManager`), the data log session | `GameInitializer` |
| `Research_Lab` | The game rules, the lab's characters and cubicles | `FirmController` (on **Lab Systems**), an `ISceneInitializable` |
| `UI` | Every screen; no rules | `UIInitializer` (on **UIRoot**), an `ISceneInitializable` |

```
Bootstrap scene                Research_Lab scene                 UI scene
GameInitializer ──(1)──────▶  FirmController ──────(2)────────▶ UIInitializer
  │                            ├─ DayClock          ◀──(3)──▶    GameUI panels (HUD, summary, quiz…)
  ▼                            ├─ ClientController  ◀──(3)──▶    ModalScreen popups (request, match…)
DataManager                    ├─ ResearchController             ShopScreen (Upgrades, Hire tabs)
  │                            ├─ MoneyController
  ▼                            └─ UpgradeController
Save system (Local or API)
GameLog (static data log)

(1) InitializeScene(GameSystems) on both scenes   (2) UIInitializer.SendFirm(firm)
(3) screens call controller methods and subscribe to controller events
```

## Main components

| Component | Kind | Responsibility |
|---|---|---|
| `GameInitializer` | MonoBehaviour | Sets the seed, picks the save backend, creates `DataManager`, starts the log, loads the scenes, wires them |
| `SceneLoader` | class | Loads `UI`, waits (max 300 frames) for `GameUIPanel.IsReady` so the start screen is drawn first, then loads `Research_Lab` and makes it active |
| `GameSystems` | class | Container passed to every scene: `DataManager`, `SceneLoader` |
| `DataManager` | class | The only owner of `SaveData`. Reads all config CSVs once. Exposes a read-only view (`PlayerDataReadonly`) |
| `FirmController` | MonoBehaviour | All Inspector tuning, the day-to-day flow (start, update, end, next, restart, win), hiring, saving |
| `DayClock` | class | Day timer and `DayPhase` (`NotStarted → Running → Closing → WrappingUp → Ended`) |
| `ClientController` | class | Clients before a researcher: arrivals, entrance, waiting room, following, reject, come back tomorrow, lost |
| `ResearchController` | class | MATCH grading and pricing, research sessions, collecting, researcher XP and level-ups |
| `MoneyController` | class | The only path for money changes; `MoneyChanged(delta)` |
| `UpgradeController` | MonoBehaviour | Upgrade purchases and their summed effects (`Total(UpgradeEffect)`) |
| `UIInitializer` | MonoBehaviour | Screen order between days; subscribes UI to firm events |
| `GameLog` + event classes | static | Research data log |

## System flow

### Startup

1. `GameInitializer.Awake` sets `GameSeed` (Inspector override or random).
2. `GameInitializer.Start` builds `SaveSystem` (API) or `LocalSaveSystem`; API failure falls back to local.
3. `DataManager.CreateAsync` loads the save (or a fresh day 1) and parses `Resources/Config/*.csv`.
4. `GameLog.StartSession` opens the session's log file.
5. `SceneLoader.AddScenes` loads `UI`, then `Research_Lab`.
6. `FirmController.InitializeScene` creates the controllers and generators; `UIInitializer.InitializeScene` binds screens; `UIInitializer.SendFirm(firm)` connects them.
7. Any exception is logged in red and the scenes are not left half-wired.

### A day

```
OnGameStarted / ContinueSavedGame
  → StartDay        (clock starts, Today = new DayResult, day-start snapshot taken)
  → Update          (DayClock.Tick, let next client in every secondsBetweenClients)
  → EndDay          (wrap up sessions, count unhelped, decide game over)
      ├─ DayEnded   → UIInitializer: shop → day summary (save) → [mid quiz after day 4] → NextDay
      └─ DayFailed  → rollback to day start → game over screen → RestartDay / Restart Game
  … after day 7: summary → final quiz → WinGame → game summary → final screen
```

### A client

```
enter (entrance) ─▶ greeted ─▶ RequestScreen
   ├─ Deny ─▶ ClientController.RejectRequest ─▶ FinishClient
   └─ Accept ─▶ ReferralScreen
         ├─ help ─▶ TakeOnClient (follows player) ─▶ click researcher ─▶ MethodMatchScreen
         │            ─▶ ResearchController.StartResearch ─▶ timer ─▶ ResearchDone ─▶ player collects ─▶ FinishClient
         ├─ wait ─▶ SendToWaitingRoom (patience drains here; full room = leaves)
         └─ tomorrow ─▶ SendHomeUntilTomorrow (saved as a returning client)
patience runs out ─▶ Lost ─▶ FinishClient
```

Every finished client lands in `FirmController.FinishClient(ClientResult)`: record the answer (`DataManager.RecordStudy`, true only the first time), pay once (`MoneyController.Earn`), add to `Today`, count for the game summary, raise `ClientResolved`.

## Patterns

- **Composition root:** `GameInitializer` + `ISceneInitializable` replaces singletons and `FindObjectOfType`. Scenes get dependencies handed in.
- **Coordinator + plain-class services:** `FirmController` is the only MonoBehaviour with rules; the controllers are plain C# so they carry no scene state and can be tested.
- **Data/body split:** `ClientData` / `ResearcherData` are serializable state; `Client` / `Researcher` are scene bodies. A client can be generated, saved or returning without existing in the scene.
- **Events out, calls in:** screens call controller methods; controllers announce changes with C# events. Controllers never open screens.
- **Single source of truth:** money and progress live only in `SaveData`; `DayResult` is the one record of a day; `DayResult.IsFailure` is the one rule for a failed request.
- **Adapter for persistence:** `ISaveSystem` (what) over `ISaveStorage` (where), with `SaveDataMapper` converting to the API DTO shape.
- **Sink for logging:** `IDataLogSink` decouples event creation from storage.

## Data storage

There is no database in the client. Persistence is:

| Data | Store |
|---|---|
| Game save | `save.json` via `FileSaveStorage` (Editor/desktop) or `localStorage` (WebGL) or another storage implementing `ISaveStorage`|
| Player preferences (timer mode, volumes) | `PlayerPrefs` |
| Research data log | `persistentDataPath/DataLogs/session_<id>.jsonl` (IndexedDB in WebGL) |
| Game content | `Resources/Config/*.csv`, packed in the build |

