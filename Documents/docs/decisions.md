# Technical decisions

## Bootstrap scene + additive scenes instead of singletons

**Decision:** a `Bootstrap` scene builds `DataManager` and hands it to each scene through `ISceneInitializable.InitializeScene(GameSystems)`. `UI` and `Research_Lab` load additively.

**Why:** the save must load before anything uses it, and the UI must be able to reach the lab without `FindObjectOfType`. One composition root makes the dependency order explicit and keeps scenes free of static state.

**Trade-off:** Play Mode must start in `Bootstrap`. `ForceBootstrapEntry` (Editor only) enforces that.

**Detail:** `UI` loads first and the lab waits until the start screen has drawn, so the lab never flashes before the start screen.

## Plain C# controllers under one MonoBehaviour

**Decision:** `FirmController` keeps all Inspector settings and the day flow; `DayClock`, `ClientController`, `ResearchController` and `MoneyController` are plain classes it creates, configured with `Settings` structs.

**Why:** the rules have nothing to show in the scene. Plain classes have no lifecycle surprises and can be unit-tested. Tuning stays in one Inspector for designers.

**Alternative discarded:** separate MonoBehaviours per controller, which would spread tuning across objects and require scene lookups between them.

**Known cost:** `ClientController.ConnectResearch` passes callbacks both ways with `ResearchController`; merging them into one "client visit" module is the top refactor candidate.

## One landing spot for finished clients

**Decision:** collected, rejected and lost clients all go through `FirmController.FinishClient(ClientResult)`.

**Why:** recording, paying, `Today`, game-summary counts and the `ClientResolved` event can't drift apart. Paying only when `DataManager.RecordStudy` returns true (first answer) stops a repeated request paying twice.

## `DayResult` as the one record of a day

**Decision:** counts (Best, Good, Wrong, Failed, FailShare, Earned) are computed from the list of `ClientResult`s, and `DayResult.IsFailure` is the single failure rule.

**Why:** the HUD, Manage Firm, day summary, game-over check and data log all read the same object, so they always agree.

## Game over rolls back to the start of the day

**Decision:** `DataManager.CaptureDayStart` stores the save as JSON when a day starts; a game over restores it, then saves with `GameOverPending`.

**Why:** reusing the save serializer guarantees the snapshot is complete. `GameOverPending` makes CONTINUE return to the game-over screen instead of skipping the failure.

## Config in `Resources` CSVs

**Decision:** game content is four CSV files in `Assets/Resources/Config`, loaded with `Resources.Load<TextAsset>`.

**Why:** WebGL can't read `StreamingAssets` synchronously; `Resources` is packed into the build and reads instantly. CSV lets non-programmers edit content in Excel or Google Sheets.

**Trade-off:** editing a CSV needs a rebuild.

**Robustness choices:** columns matched by normalized header name, delimiter auto-detected, BOM stripped, forgiving name matching for methods and approaches, and every problem collected into one `ConfigReport` with file and row. A bad row is skipped, never fatal.

**Exception:** starter researchers are edited in the Inspector on `ResearcherGenerator`, not a CSV, because they include a visual look picked from art assets.

## IDs are permanent

Request, methodology and upgrade IDs are stored in saves. They are never reused or renumbered; new content gets new IDs.

## Local save uses the API's JSON shape

**Decision:** `LocalSaveSystem` writes `ApiSaveDto` (snake_case JSON via `SaveDataMapper`) inside a small versioned header.

**Why:** switching to the server is a single Inspector change and saves stay compatible. A save that fails to parse is renamed `save.broken.json` and a new game starts, so a bad file can't block startup.

**Storage split:** `ISaveSystem` decides what to save; `ISaveStorage` decides where (`FileSaveStorage` on disk, `BrowserSaveStorage` in `localStorage` via a `.jslib`), chosen with `#if UNITY_WEBGL`.

## One save, written between days

Saves happen at the day summary, after the mid-game quiz and on game over. Mid-day lab state (clients walking around, running sessions) is never saved, which keeps the format small and resume logic simple: CONTINUE always resumes from the point after a day summary.

## Deterministic randomness

**Decision:** `GameSeed.CreateRandom(streamId[, key])` gives each system its own `System.Random` stream, with the inputs hashed (MurmurHash3 finaliser).

**Why:** a seed reproduces a whole game for testing and research. Separate streams mean drawing one more number in one system does not shift another's results. Hashing avoids the patterned output `System.Random` gives for neighbouring seeds.

## Data logging as JSON Lines with a swappable sink

**Decision:** one `.jsonl` file per session, written through `IDataLogSink`; every event runs inside `GameLog.Safe`.

**Why:** a browser tab can close at any time; with one object per line every written line stays valid. The sink interface lets an API or database sink replace or join the file sink with a one-line change in `GameLog.CreateSink`. Logging can never crash the game.

## UI Toolkit with reload-safe binding

**Decision:** each UI GameObject uses a `PanelRenderer`; elements are looked up in its reload callback (`GameUIPanel` → `GameUIPart.Bind`, `ModalScreen.BindUI`), not in `Start`.

**Why:** the renderer builds the tree on its own schedule and may rebuild it. Binding on reload, and skipping repeat versions, avoids null lookups and double click handlers. Base classes (`GamePanel`, `ModalScreen`, `ShopTab`) keep each screen to its own content.

**Pausing:** panels that pause set `Time.timeScale = 0` with a shared counter so two paused panels can't unpause each other. UI Toolkit runs on real time, so the panel stays interactive.

## Player preferences outside the save

Timer mode (accessibility: Standard, Extended ×1.5, No Limit) and volumes live in `PlayerPrefs` through static `TimerSettings` / `SoundSettings`. They belong to the device and player, not a playthrough, and plain data classes like `ClientData` need to read them without a reference.

## Layered NPC sprites

NPCs are four synced layers (body, pants, shirt, hair) chosen per body type from an `NpcPartLibrary`. A handful of art assets gives many distinct clients and researchers; the look is saved as five integers.
