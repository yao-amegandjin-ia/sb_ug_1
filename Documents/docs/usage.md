# Usage guide

For designers, testers and developers playing or tuning the game. Assumes the project opens and runs ([installation.md](installation.md)).

## Playing a game

1. **Start screen.** Pick one starter researcher card and press **START DAY 1** (new game; replaces any save). **CONTINUE** appears when a save exists and resumes after the last day summary. Timer options (Standard, Extended, No Limit) are available here and from the HUD.
2. **Clients arrive** every 12 s (one at a time at the entrance). Click a client to talk to them; the player walks over and the request opens.
3. **Request screen.** **Deny** ("We can't help") is correct only if the request can't be researched (+$50). **Accept** opens the referral screen.
4. **Referral screen.**
   - **Help:** the client follows the player (one follower at a time).
   - **Wait:** the client sits in the waiting room. Patience only drains there; if every seat is taken they leave unhappy.
   - **Tomorrow:** the client leaves and returns next day.
5. **Match.** Walk the follower to a researcher and click the researcher. Pick the **approach**, then a **methodology**. Only as many of the researcher's methods as their level are usable.
6. **Research.** The session runs `20 s / speed`. Click the client when the ready icon shows to collect the money; the researcher gains XP.
7. **Day end.** When the timer runs out the doors close; the day ends when the last client leaves (or earlier if nobody is left). Then the **shop** (upgrades, hire for $200) → **day summary** (results, rationale for each request, level-ups) → **SAVE & CONTINUE** or **SAVE & QUIT**.
8. **Quizzes.** Mid-game quiz after day 4; final quiz after day 7, then the game summary and final screen.

### Rewards

| Approach | Best method | Good method | Wrong method |
|---|---|---|---|
| Right | $100 / 2 XP | $50 / 1 XP | $25 / 0 XP |
| Wrong | $50 / 1 XP | $25 / 1 XP | $0 / 0 XP |

Money is multiplied by quality: ×1, ×1.25, ×1.5 for quality 1–3. A request pays only the first time it is answered.

### Game over

If at least half of a day's requests fail (wrong method, wrong reject, client lost, or never helped), the day is rolled back to its start. **Restart Day** replays it with the same clients; **Restart Game** goes back to the starter pick, keeping the game-over count.

## Tuning without code

| Where | What |
|---|---|
| `FirmController` (Research_Lab → Lab Systems) | Match Rewards, Match Experience, Correct Reject Reward, Hire Cost, Base Research Seconds, Quality Bonus Per Level, Base Day Length (180 s), Extra Seconds Per Day (30), Total Days (7), Base Waiting Seats (3), Seconds Between Clients (12), Entrance Wait Seconds (15), Mid Game Quiz Day (4), Scripted First Day, Enable Game Over, Fail Share For Game Over (0.5), Count Unhelped As Failed, Extended Time Multiplier (1.5), sounds |
| `ClientGenerator` | Starting Clients (3), Clients Added Per Day (2), Base Patience (30 s), part library |
| `ResearcherGenerator` | Pool size (8), speed and quality ranges (1–3), methods per researcher (4), **Starting Researchers** list, starter XP (2) |
| `UpgradeController` | Upgrades list (order = shop card order) |
| Each `UpgradeDefinition` asset | id, name, description, icon, max level, base cost, cost per level, effect, amount per level |
| `GameInitializer` (Bootstrap) | Save Backend, Override Seed |

Day length = `(180 + 30 × (day − 1) + Clock upgrade) × timer multiplier`. Clients per day = `3 + 2 × (day − 1) + Advertisements` plus returning clients.

## Editing game content (CSV)

Files in `Assets/Resources/Config/`. Edit in Excel or Google Sheets, save as CSV, then rebuild. Columns are matched by header name, so order and extra columns don't matter.

**ResearchFrenzyRequests.csv**

```csv
ID,Client Name,Problem,Researchable,Approach,Best Method,Good Methods,Rationale
58,Jordan Lee,"A school wants to know why students skip breakfast.",yes,Qualitative,Focus Group,"Case Study; Ethnography","Group discussion surfaces shared reasons."
```

**ResearchFrenzyMethodologies.csv** — `ID, Name, Description, Also Called` (aliases separated by `;`).
**ResearchFrenzyApproaches.csv** — `Approach, Short, Title, Description` (exactly three rows).
**ResearchFrenzyQuizzes.csv** — `ID, Quiz (Mid|Post), Question, A, B, C, D, Answer (letter)`; lines starting with `#` are comments.

Rules: IDs are permanent (saves store them); method names in requests must match a methodology name, alias or ID; leave Researchable blank to infer it from Best Method.

## Testing helpers

- **DemoButtons** (GameUI object): adds Spawn Client, Upgrades and Skip Day to the HUD.
- **DebugSkipDay** (Lab Systems): answers every client of the day with the best possible match and ends the day. Also in the component's context menu.
- **Override Seed** on `GameInitializer`: same clients and researchers every run.
- **Scripted First Day** off: a normal random day 1.
- **Enable Game Over** off: test later days freely.
- Delete `Assets/LocalSaves/save.json` to reset.

## Getting the data logs

Full details, every event and how to send them to a server: [data-logging.md](data-logging.md).


- Editor / desktop: `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\DataLogs\session_<id>.jsonl`.
- WebGL: the files are in the browser's IndexedDB; add `DataLogDownloadButton` to the GameUI object to let players download them.

Read with Python:

```python
import pandas as pd
df = pd.read_json("session_<id>.jsonl", lines=True).sort_values("seq")
```

## Common problems

| Symptom | Cause and fix |
|---|---|
| Yellow `ConfigFiles` warning listing rows | A CSV row has an unknown method name, a missing ID or a bad cell. Fix the row named in the warning |
| Red `GameInitializer: startup stopped…` | The exception below it names the cause; usually a missing Inspector reference on Lab Systems |
| `FirmController: assign the lab generators and spawners` | Generators/spawners missing on Lab Systems |
| `no ISceneInitializable … found` | `FirmController` or `UIInitializer` missing from its scene root |
| `… Sound is empty on Lab Systems` | A sound slot on `FirmController` is empty (warning only) |
| Save API warning, then local saving | Server not reachable; the game keeps working with local saves |
| CONTINUE missing | No save yet, or the save failed to parse (look for `save.broken.json`) |
| Starter card has no methods | Starter methodology names don't match the methodologies CSV |
