# Glossary

The words the game, the code and these docs use, and what they mean here. Code names are in `code`.

## The game

| Term | Meaning |
|---|---|
| **Firm** | The player's research consulting firm: the lab scene. `FirmController` runs it |
| **Day** | One round of play with a timer. A full game is 7 days (`totalDays`). Day length starts at 180 s and grows 30 s per day |
| **Client** | A visitor with one request. `ClientData` is the data, `Client` the MonoBehaviour that walks around |
| **Request** | A client's problem, one row of `ResearchFrenzyRequests.csv` (`RequestData`). In the data log it is the "question" and its id is `question_id` |
| **Researchable** | Whether a request can be researched at all. If not, the right answer is "We can't help" |
| **Approach** | Step 1 of a match: Quantitative (QN), Qualitative (QL) or Mixed Methods (MM) (`ResearchApproach`). Texts come from `ResearchFrenzyApproaches.csv` |
| **Methodology** | Step 2 of a match: one of the 12 methods in `ResearchFrenzyMethodologies.csv` (Case Study, Survey...). A request has one **best** methodology and may have **good** ones (partial credit) |
| **Match** | Bringing a client to a researcher and picking approach + methodology, then pressing MATCH |
| **Match grade** | How right a match was: approach right or wrong, and methodology best, good or wrong (`MatchGrade`, `StudyOutcome`) |
| **Match table** | The six-cell table of money (or XP) for each match grade, set in the Inspector (`MatchTable`) |
| **Research session** | The time a researcher works after MATCH: 20 s divided by speed (`ResearchSession`) |
| **Collect** | Clicking the client when research is done. Pays the reward and gives the researcher XP |
| **Study / study record** | A request the player answered, saved with the methodology and approach picked (`StudyRecord`, `PlayerData.Studies`) |
| **Correct reject / wrong reject** | Turning away a request that can't / could be researched |
| **Lost** | A client who left because patience ran out, or because there was no seat in the waiting area |
| **Unhelped** | A client nobody finished helping when the day ended |
| **Returning client** | A client told "come back tomorrow". Saved and added to the next day |
| **Patience** | Seconds a client waits before leaving. Upgrades add to it |
| **Entrance wait** | How long a new client waits at the door to be greeted before going to the waiting area by themselves |
| **Waiting area / waiting room** | Seats where clients wait to be greeted again. 3 seats plus upgrades |
| **Closing** | The timer ran out but clients are still in the lab. Nobody new comes in; the day ends when they leave (`DayPhase.Closing`) |
| **Game over** | A day where at least half the requests failed (`failShare` 0.5). The day is rolled back to its start and the player picks Restart Day or Restart Game |
| **Day start snapshot** | The saved state at the start of a day, used for the rollback (`DayStartSnapshot`, `CaptureDayStart`/`RestoreDayStart`) |
| **Day result** | Everything that happened in one day: each client's outcome, level ups, money earned. The one record the HUD, day summary and game over rule read (`DayResult`) |
| **Starter researcher** | The free researcher picked on the start screen. Set up in the Inspector on `ResearcherGenerator` |
| **Hire** | Buying a researcher in the shop ($200) |
| **Cubicle** | A researcher's desk, with a player spot and a client spot (`Cubicle`). A researcher's `Position` is the cubicle number, 0 when not hired |
| **Level / XP** | Researchers gain XP from collected studies. Levels at 0, 2, 5, 10 XP unlock their next methodology (`ResearcherLevels`) |
| **Speed / quality** | Researcher stats, 1 to 3. Speed shortens research, quality raises the reward |
| **Upgrade** | A shop item that adds day seconds (Clock), daily clients (Advertisements), waiting seats (Waiting Area) or patience (Magazines) (`UpgradeDefinition`) |
| **Shop** | Hire and Upgrades tabs, shown before the day summary |
| **Day summary** | The end-of-day screen with each client's result and the rationale for the right answer |
| **Mid-game quiz / post-game quiz** | The quizzes after day 4 and after the last day (`QuizType.MidGame`, `PostGame`), from `ResearchFrenzyQuizzes.csv` |
| **Codex** | The in-game list of methodologies and their descriptions |
| **Timer mode** | Accessibility option: Standard, Extended (x1.5) or No Limit (`TimerSettings`) |
| **Cyclone Commons** | The platform the game is delivered through. Its API and hub link are still open items |

## The code

| Term | Meaning |
|---|---|
| **Bootstrap scene** | The first scene. Builds the shared systems and loads `UI` and `Research_Lab` on top |
| **GameSystems** | The shared systems handed to each scene: `DataManager` and `SceneLoader` |
| **ISceneInitializable** | The one entry point each scene exposes (`FirmController`, `UIInitializer`). `GameInitializer` calls `InitializeScene` on it |
| **DataManager** | Owns the save state and the config CSVs. Everything that changes saved data goes through it |
| **Controllers** | Plain C# classes built by `FirmController`: `DayClock`, `ClientController`, `ResearchController`, `MoneyController`, plus `UpgradeController` |
| **FinishClient** | The single place every finished client lands: records the study, pays, adds to the day result, raises `ClientResolved` |
| **Seed / stream** | One seed per playthrough. `GameSeed.CreateRandom(stream)` gives each system its own repeatable random sequence |
| **Save backend** | `Local` (file in the Editor, localStorage in WebGL) or `Api` (REST server). Set on `GameInitializer` |
| **Save storage** | Where the local save system keeps text: `FileSaveStorage` or `BrowserSaveStorage` (`ISaveStorage`) |
| **DTO** | The snake_case JSON shapes the API and save file use (`ApiSaveDto`...). `SaveDataMapper` converts |
| **Config report** | The list of problems found while reading the CSVs, shown as one Console warning (`ConfigReport`) |
| **Game panel / modal screen** | The two UI base classes: panels in `GameUI.uxml` (`GamePanel`) and client screens with their own `PanelRenderer` (`ModalScreen`) |

## The data log

| Term | Meaning |
|---|---|
| **Session** | One play session from startup to close. One log file |
| **Event** | One line in the log (`LogEvent`) |
| **Envelope** | The fields every event has (`event_id`, `session_id`, `seq`, `ts_utc`...). The event's own fields are in `data` |
| **Visit** | One time a client walks in, with its own `visit_id` |
| **Stage** | Where a visit is: `waiting_at_door`, `greeting`, `waiting_room`, `with_researcher`, `post_research_wait`, `walkout`, `left` |
| **Sink** | Where events are stored (`IDataLogSink`). Today `JsonFileLogSink`; an API sink plugs into `GameLog.CreateSink()` |
| **Interrupted** | A visit, quiz or session cut off before it finished. Logged as `client_interrupted`, `quiz_interrupted` or `session_interrupted` |

See [data-logging.md](data-logging.md) for every event.
