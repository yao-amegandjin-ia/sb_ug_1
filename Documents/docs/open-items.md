# Open items

The game is playable end to end. What is left is mostly the hookup to the Cyclone Commons platform, which was waiting on its API, plus some housekeeping. Search the code for `TODO` to find the marked spots.

## Platform hookup

| Item | Where | What is needed |
|---|---|---|
| Cyclone Commons API integration | `GameInitializer` (`_apiUrl`, `_playerId`, TODO) | Replace `http://localhost:8080` and the fixed test player UUID with the production URL and the logged-in player's id |
| Quiz answers are not sent | `QuizScreen` (TODO), `BaseSaveSystem.SaveQuizData` | Call `SaveQuizData(type, {questionId: optionIndex})` when a quiz finishes. Local Save implements this, needs Cyclone Commons API integration|
| Final player state is not sent | `BaseSaveSystem.EndGame` | Call it when the game ends (for example in `UIInitializer`'s post-game quiz branch). Implemented, not called |
| Return to the platform hub | `StartScreen` (TODO) | Link Leave/Exit to the Cyclone Commons hub once its URL is known |
| Final survey and leaderboard | `UIInitializer` (TODO) | Placeholder where the post-game survey and leaderboard go |
| Data logs stay on the device | `GameLog.CreateSink()` | Add an API sink. Steps in [data-logging.md](data-logging.md#sending-the-data-to-a-server) |

## Before a release build

| Item | Where | What is needed |
|---|---|---|
| Test and demo tools | `DemoButtons` (UI scene), `DebugSkipDay` (Lab Systems), quiz demo buttons (`QuizScreen.showDemoButtons`) | Remove or turn off |
| Log download button | `DataLogDownloadButton.showButton` | Untick for real players, unless they should download their logs |
| Build version | Player Settings > Version | Set it: every log line records it |