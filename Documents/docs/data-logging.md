# Data logging

Research Frenzy records what the player does as a stream of events, for research on how players learn. This guide covers every event, where it is fired from, where the files end up, how to read them, and how to send the data to a server instead.

The code is in `Assets/Scripts/DataLogging/`. Code comments call this page "the Data Logging Guide (DATA_LOGGING.md)"; this file replaces that older guide.

## How it works

```
game code ──► ClientLog / AnswerLog / DayLog / QuizLog / ResearcherLog / GameEndLog / SettingsLog
                   │ build a Dictionary of fields
                   ▼
              GameLog.Emit()  ── wraps it in a LogEvent (the envelope) ──►  IDataLogSink
                                                                            │
                                                                            ▼
                                                     JsonFileLogSink (today): DataLogs/session_<id>.jsonl
```

| Piece | File | Job |
|---|---|---|
| `GameLog` | Core/GameLog.cs | Runs the session (start, end, pause), numbers every line, picks the sink in `CreateSink()` |
| `LogEvent` | Core/LogEvent.cs | One line: the envelope fields plus a `data` object |
| `ClientVisits` | Events/ClientVisits.cs | Tracks each client's visit and the stage it is in, so events can say how long a stage took |
| Event classes | Events/*.cs | One static class per topic. Each function is the only place its event is written |
| `IDataLogSink` | Storage/IDataLogSink.cs | Where events go. `CompositeLogSink` sends to several sinks |
| `JsonFileLogSink` | Storage/JsonFileLogSink.cs | The current sink: one JSON Lines file per session |
| `DataLogWebGL` | Storage/DataLogWebGL.cs | C# side of `Assets/Plugins/WebGL/DataLogging.jslib`: IndexedDB sync, tab events, downloads. Does nothing outside WebGL |
| `DataLogRunner` | Core/DataLogRunner.cs | Hidden `DontDestroyOnLoad` object: flushes every frame, ends the session on quit |
| `LoggerState` | Core/LoggerState.cs | `DataLogs/logger_state.json`: player id, open session, quiz attempt counts |
| `PreviousSessionCheck` | Core/PreviousSessionCheck.cs | Writes `session_interrupted` for a session that never ended |
| `LogDownload` + `DataLogDownloadButton` | Storage/LogDownload.cs, UI/HUDScreens | Download button for the logs (needed in WebGL) |

Rules the code follows:

- Logging never breaks the game. Every event function runs inside `GameLog.Safe`, which catches and warns.
- Nothing is logged outside a session. `GameInitializer` starts the session right after the save loads, before the scenes load, so the first client is logged.
- `GameLog.Enabled = false` turns all logging off (for dev playtests that should not be in the data).

## The envelope

Every line has the same outer fields. The event's own fields are in `data`.

| Field | Type | Meaning |
|---|---|---|
| `event_id` | string | Unique id (GUID, no dashes). Use it to drop duplicates |
| `session_id` | string | `yyyyMMdd-HHmmss-xxxxxx` (UTC start time + 6 random hex). One session = one file |
| `player_id` | string | Anonymous GUID kept in `logger_state.json`. Same browser or computer = same id. Clearing site data resets it |
| `seq` | int | 1, 2, 3... within the session. Sort by this |
| `ts_utc` | string | Real clock time, ISO 8601 UTC with milliseconds, e.g. `2026-11-17T22:07:13.481Z` |
| `t` | number | Seconds since the session started (real time, ignores pausing). `-1` on `session_interrupted` |
| `category` | string | `session`, `day`, `process`, `learning`, `quiz`, `firm`, `game` or `settings` |
| `type` | string | The event type (below) |
| `day` | int | Game day. 0 before the lab scene has loaded |
| `day_time_left` | number | Seconds left on the day timer |
| `build_version` | string | `Application.version` (Player Settings > Version) |
| `schema_version` | int | `LogEvent.SchemaVersion`, currently 1. Bump it when a field changes meaning |
| `data` | object | The event's own fields |

All durations are seconds rounded to 3 decimals.

Example line:

```json
{"event_id":"3f2c...","session_id":"20261117-220713-a1b2c3","player_id":"9d0e...","seq":42,"ts_utc":"2026-11-17T22:09:01.120Z","t":107.6,"category":"process","type":"client_matched","day":2,"day_time_left":118.4,"build_version":"0.1","schema_version":1,"data":{"visit_id":7,"client_id":1012,"request_id":14,"client_name":"Ana","visit_number":1,"stage":"with_researcher","previous_stage":"greeting","previous_stage_seconds":21.35,"researcher_id":2,"researcher_speed":1,"researcher_quality":1,"research_seconds":20.0,"expected_reward":100}}
```

## Visits and stages

Each time a client walks in is one **visit** with its own `visit_id`. `visit_number` is 1 the first time that request's client comes in this session, 2 when they return. A visit moves through these stages:

| Stage | Means | Entered by |
|---|---|---|
| `waiting_at_door` | Walked in, waiting to be greeted | `client_enter` |
| `greeting` | The player is talking to them or walking them over | `client_greeted` |
| `waiting_room` | Sent to sit down, waiting to be greeted again | `client_sent_to_waiting` (seat found) |
| `with_researcher` | Matched, research running | `client_matched` |
| `post_research_wait` | Research done, waiting to be collected | `research_finished` |
| `walkout` | Collected, leaving | `client_reengaged` |
| `left` | Gone | `client_leave` |

Every **process** event starts with these fields: `visit_id`, `client_id`, `request_id`, `client_name`, `visit_number`, `stage`. An event that changes the stage also has `previous_stage` and `previous_stage_seconds` (how long the stage that just ended lasted).

A visit ends with exactly one of `client_leave` or `client_interrupted`.

## Events

"Fired from" names the method that calls the log function.

### session

| Type | Fired from | `data` fields |
|---|---|---|
| `session_start` | `GameLog.StartSession` (GameInitializer, after the save loads) | `platform`, `is_editor`, `unity_version`, `seed`, `sessions_started_on_this_device`, `previous_session_interrupted` (old session id or null) |
| `save_loaded` | Right after `session_start` | `save_source` (`"api"` or `"local"`), `loaded_existing_progress`, `day`, `money`, `total_money_earned`, `requests_answered`, `upgrades_owned`, `researchers_hired` |
| `game_start` | `FirmController`: Start Day 1 (new game) or Continue | `new_game`, `starter_researcher_id`, `starter_researcher_name` (null on Continue), `hired_researcher_ids` |
| `session_paused` | WebGL: tab hidden | none. Flushed at once |
| `session_resumed` | WebGL: tab visible again | `paused_seconds` |
| `session_reopened` | WebGL: the browser restored a "closed" page from its cache. The same session carries on | none |
| `session_end` | `GameLog.EndSession(reason)` | `reason`, `session_seconds`, `events_logged` |
| `session_interrupted` | Next startup, for a session with no `session_end` | `reason` (`"no_session_end"`), `last_event_ts`, `last_event_type`, `detected_at_startup`. Written into the old session's file. `ts_utc` is when it was noticed, so use `last_event_ts` as the end time |

`session_end` reasons (`EndReason`): `save_and_quit` (SAVE & QUIT on the day summary, `UIInitializer`), `app_quit` (Editor Stop or desktop build closed, `DataLogRunner.OnApplicationQuit`), `page_closed` (WebGL tab closed, refreshed or navigated away), `game_complete` (Leave or Play Again on the final screen).

### day

| Type | Fired from | `data` fields |
|---|---|---|
| `day_start` | `FirmController` StartDay | `day`, `day_length_seconds`, `clients_planned`, `timer_mode`, `time_multiplier` (0 for no limit) |
| `day_closing` | Timer ran out with clients still in the lab. Nobody new comes in | `day`, `clients_in_lab`, `clients_never_came_in` |
| `day_result` | Every day, just before `day_end` | `day`, `end_reason`, `requests_total`, `requests_failed`, `requests_passed`, `fail_share`, `fail_share_for_game_over`, `best`, `good`, `wrong_method`, `correct_rejects`, `wrong_rejects`, `lost`, `unhelped_at_day_end`, `unhelped_count_as_failed`, `game_over`, `overtime_seconds`, `timer_mode` |
| `day_end` | `FirmController` EndDay | `day`, `reason` (`timer`, `no_clients_left`, `failed`, `other`), `money`, `total_money_earned`, `clients_still_in_lab` (list of `visit_id`, `client_id`, `request_id`, `stage`, `stage_seconds`) |
| `game_saved` | End-of-day save | `day`, `success`, `error` |

`timer_mode` is `standard`, `extended` or `no_limit`.

### process (a client's path through the lab)

| Type | Fired from | Extra `data` fields |
|---|---|---|
| `client_enter` | `ClientController` lets the next client in | `is_returning`, `patience_max` |
| `client_greeted` | `RequestScreen` opens for them | `greet_number`, `patience_left` |
| `client_following` | "We can help with that": follows the player | none |
| `client_sent_to_waiting` | "Please wait", or nobody greeted them at the entrance in time | `seat_found`, `seats_used`, `seats_total`, `sent_by` (`player` or `entrance_timeout`). With no seat, `client_leave` follows |
| `match_screen_opened` | Following client brought to a researcher | `researcher_id`, `researcher_name` |
| `match_screen_closed` | Match screen closed without a match | `researcher_id`, `how` (`no_match` or `close_button`) |
| `client_matched` | MATCH pressed (`ResearchController.StartResearch`, after `match_answered`) | `researcher_id`, `researcher_speed`, `researcher_quality`, `research_seconds`, `expected_reward` |
| `research_finished` | Research session ended | `researcher_id`, `ended_by` (`timer`, `day_end`, `debug_skip_day`), `research_seconds_planned` |
| `client_reengaged` | Player clicked the client to collect, or the game collected at day end | `auto_collected_at_day_end` |
| `client_leave` | End of every visit that isn't interrupted | `leave_reason`, `outcome`, `reward`, `time_in_lab_seconds` |
| `client_interrupted` | The visit was cut off | `interrupted_by`, `stage_seconds`, `time_in_lab_seconds`, `patience_left` |
| `client_untracked` | The log saw a client it never saw enter. A new visit is started for them | none |

`client_leave` values:

| `leave_reason` | `outcome` |
|---|---|
| `study_complete` | `Best`, `Good` or `Wrong` (the methodology grade) |
| `turned_away` | `CorrectReject` or `WrongReject` |
| `return_tomorrow` | `Returning` (they come back next day as a new visit) |
| `patience_ran_out` | `Lost` |
| `no_seat_in_waiting_room` | `Lost` |

`interrupted_by` is a session end reason, `save_loaded`, or `day_failed` (a game over throws everyone out).

### learning (the player's answers)

The "question" is the client's request. `question_id` is the request id from `ResearchFrenzyRequests.csv`. These events share `visit_id` with the process events.

| Type | Fired from | `data` fields |
|---|---|---|
| `question_posted` | `RequestScreen` opens, right after `client_greeted` | `question_id`, `visit_id`, `client_id`, `times_posted`, `question_text` |
| `question_answered` | "We can help" or "We can't help" | `question_id`, `visit_id`, `client_id`, `correct_answer`, `player_response` (both `can_help` / `cannot_help`), `is_correct`, `response_seconds` |
| `question_dismissed` | Request screen closed with X | `question_id`, `visit_id`, `client_id`, `seconds_open` |
| `approach_chosen` | Match step 1: approach picked, NEXT pressed | `question_id`, `visit_id`, `researcher_id`, `player_approach`, `correct_approach`, `is_correct` |
| `match_answered` | MATCH pressed | see below |

`match_answered` fields:

- What was right: `correct_approach` (`Qualitative`, `Quantitative`, `MixedMethods` or `None`), `best_methodology_id`, `best_methodology_name`, `good_methodology_ids`, `possible_correct_researchers` (each: `researcher_id`, `researcher_name`, `fit` `best`/`good`, `methodology_id`, `was_available`, `level`; worked out before the client is assigned, using only each researcher's unlocked methods).
- What the player did: `player_researcher_id`, `player_researcher_name`, `player_approach`, `player_methodology_id`, `player_methodology_name`.
- How right: `approach_correct`, `methodology_grade` (`best`/`good`/`wrong`), `researcher_fit` (`best`/`good`/`none`), `reward`, `seconds_since_question_posted`.
- Always: `question_id`, `visit_id`, `client_id`.

### quiz

Called from `QuizScreen`. `quiz_type` is `mid` or `post`.

| Type | Fired from | `data` fields |
|---|---|---|
| `quiz_start` | Quiz opens | `quiz_type`, `attempt_this_session`, `attempt_all_time`, `question_sequence` (question ids in order shown), `question_count`, `start_ts` |
| `quiz_question_start` | A question appears (its start is the previous question's stop) | `quiz_type`, `attempt_this_session`, `question_id`, `position` (from 1), `start_ts` |
| `quiz_question_answer` | Option picked | `quiz_type`, `attempt_this_session`, `question_id`, `position`, `start_ts`, `stop_ts`, `duration_seconds`, `correct_answer`, `correct_answer_text`, `player_response`, `player_response_text` (letters A, B, C...), `is_correct` |
| `quiz_end` | Last question answered | `quiz_type`, `attempt_this_session`, `attempt_all_time`, `question_sequence`, `start_ts`, `stop_ts`, `duration_seconds`, `score_correct`, `score_total`, `score_percent`, `money_earned` |
| `quiz_interrupted` | Session end, save loaded, failed day, or a quiz opened while another was open (`quiz_restarted`) | `interrupted_by`, `quiz_type`, `attempt_this_session`, `attempt_all_time`, `question_sequence`, `start_ts`, `duration_seconds`, `questions_answered`, `score_correct_so_far`, `current_question_id` |

`attempt_all_time` is counted per device in `logger_state.json`.

### firm

| Type | Fired from | `data` fields |
|---|---|---|
| `researcher_hired` | HIRE in the shop (not the free starter) | `researcher_id`, `researcher_name`, `cubicle`, `cost`, `money_left`, `speed`, `quality`, `level` |
| `researcher_xp` | A study is collected (logged even at 0 XP) | `researcher_id`, `researcher_name`, `client_id`, `question_id`, `xp_gained`, `xp_total`, `level_before`, `level_after` |
| `researcher_level_up` | That XP reached a new level (one line per level) | `researcher_id`, `researcher_name`, `new_level`, `xp_total`, `unlocked_methodology_id`, `unlocked_methodology_name` |

### game

| Type | Fired from | `data` fields |
|---|---|---|
| `game_over` | Day failed, after the rollback to the start of the day | `day`, `requests_total`, `requests_failed`, `fail_share`, `game_over_count` (including this one), `money_after_rollback` |
| `game_over_choice` | Restart Day or Restart Game | `day`, `choice` (`restart_day` / `restart_game`), `game_over_count` |
| `game_won` | Final quiz done | `total_days`, `requests_correct`, `requests_incorrect`, `quiz_correct`, `quiz_incorrect`, `game_over_count`, `score_total_money_earned`, `money_left` |
| `final_screen_action` | A final screen button | `action` (`link`, `leave`, `play_again`), `url` |

A failed day logs, in order: `day_result` (game_over true), `client_interrupted` for anyone still in the lab (`day_failed`), `day_end` (`failed`), `game_over`, `game_saved`, and later `game_over_choice`.

### settings

| Type | Fired from | `data` fields |
|---|---|---|
| `timer_mode_changed` | `TimerOptionsPanel` | `old_mode`, `new_mode`, `time_multiplier`, `opened_from` (`start_screen` / `hud`), `during_day` |

## When the game closes

| Situation | What happens |
|---|---|
| SAVE & QUIT | `session_end` (`save_and_quit`) |
| Leave or Play Again on the final screen | `final_screen_action`, then `session_end` (`game_complete`) |
| Editor Stop / desktop build closed | `DataLogRunner.OnApplicationQuit` writes `session_end` (`app_quit`) |
| WebGL tab hidden | `session_paused`, flushed to IndexedDB at once. This is the most reliable warning a browser gives |
| WebGL tab closed or refreshed | The jslib page event calls `EndSession(page_closed)`. Browsers may kill the page first, so this can be lost |
| Crash, killed tab, power cut | Nothing at the time. The next startup writes `session_interrupted` into the old file |

Before a session ends, every open visit gets `client_interrupted` and an open quiz gets `quiz_interrupted`.

## Where the files are

One file per session: `DataLogs/session_<session_id>.jsonl`, plus `DataLogs/logger_state.json`. The folder is `Application.persistentDataPath/DataLogs`, kept apart from the save.

| Platform | Location |
|---|---|
| Editor, Windows build | `C:\Users\<you>\AppData\LocalLow\<Company>\<Product>\DataLogs` |
| WebGL | Inside the browser's IndexedDB (Unity maps `persistentDataPath` there). The player can't open it |

In WebGL, Unity writes to an in-memory copy first. `JsonFileLogSink.Flush` asks the browser to copy it to IndexedDB (`DataLogWebGL.SyncFiles`): at most every 2 seconds normally, at once for forced flushes (session end, quiz end, tab hidden, day start and result, game events).

### Getting the files out

- Editor or desktop: open the folder above.
- WebGL: the `DataLogDownloadButton` on the GameUI object adds a download button. It downloads `research_frenzy_logs_all.jsonl` (every session on this device) or, with **All Sessions** unticked, `research_frenzy_session_<id>.jsonl`. Untick **Show Button** before giving the game to real players.

### Loading the data

JSON Lines (one object per line) means a file cut off mid-session is still readable up to its last line.

```python
import pandas as pd
df = pd.read_json("research_frenzy_logs_all.jsonl", lines=True)
df = df.sort_values(["session_id", "seq"]).drop_duplicates("event_id")
data = pd.json_normalize(df["data"])          # one column per data field
events = pd.concat([df.drop(columns="data"), data], axis=1)
```

```sql
-- DuckDB
SELECT type, count(*) FROM read_json_auto('DataLogs/*.jsonl') GROUP BY type;
```

## Sending the data to a server

Only one line of game code needs to change. Everything else already goes through `IDataLogSink`.

**1. Write a sink.** Add `Assets/Scripts/DataLogging/Storage/ApiLogSink.cs` implementing `IDataLogSink`:

- `Write(LogEvent e)`: add `e` to a `List<LogEvent>` buffer. Don't send one request per event.
- `Flush(bool force)`: when `force` is true, or enough time or events have built up, POST the buffer as a JSON array (`JsonConvert.SerializeObject(buffer)`, envelope field names already snake_case) with `UnityWebRequest`, for example to `POST /sessions/{session_id}/events`. Clear the buffer only after a 2xx. Use `UnityWebRequest` with `SendWebRequest()` and handle the result in a callback or coroutine; never block the main thread (WebGL can't).
- `Describe()`: return the URL, for the startup Console line.
- Never throw. Catch and `Debug.LogWarning`, like `JsonFileLogSink`.

**2. Plug it in.** In `GameLog.CreateSink()` (Core/GameLog.cs, marked "SWAP POINT"), return the new sink. Keep the files as an offline backup:

```csharp
private static IDataLogSink CreateSink()
{
    return new CompositeLogSink(new JsonFileLogSink(), new ApiLogSink("https://your-server.example/events"));
}
```

**3. Server side.** `event_id` is unique, so the server can ignore an event it already has when a batch is retried. A table that fits the envelope:

```sql
CREATE TABLE events (
  event_id TEXT PRIMARY KEY, session_id TEXT, player_id TEXT, seq INT, ts_utc TIMESTAMPTZ, t DOUBLE PRECISION,
  category TEXT, type TEXT, day INT, day_time_left REAL, build_version TEXT, schema_version INT, data JSONB
);
```

Things to know when you do this:

- **The tab closing.** A request started while the page unloads is often cancelled. Flush on `session_paused` (tab hidden, already a forced flush), and treat the files as the fallback. For the very last batch, `navigator.sendBeacon` from a jslib function is the reliable option in browsers.
- **CORS.** A WebGL build calls the API from the page's origin, so the server must allow it.
- **Player id.** With a login, use the server's player id instead of `logger_state.json`'s. `LoggerState`'s comments say which of its jobs the server can take over (quiz attempt counts, the open-session marker).
- **Interrupted sessions.** The server can mark a session interrupted when it gets no `session_end` after a while, instead of relying on the next startup.
- **Same API as the saves.** The save system's base URL is set on `GameInitializer` (`apiBaseUrl`, placeholder `http://localhost:8080`). 

## Adding an event

1. Add a function to the right class in `Events/` (or a new static class). Wrap the body in `GameLog.Safe(() => ...)`.
2. Build a `Dictionary<string, object>` with snake_case keys and call `GameLog.Emit(category, type, data)`. Pass `force: true` if losing it on a tab close would matter.
3. For client events, start from `ClientVisits.Fields(client, ClientVisits.Get(client))`, and use `ClientVisits.ChangeStage` if the visit moves on.
4. Call it from the game code, with a `// DATA LOG <type>` comment like the existing calls, so they can be found with a search.
5. Add it to this page. If you change what an existing field means, bump `LogEvent.SchemaVersion`.
