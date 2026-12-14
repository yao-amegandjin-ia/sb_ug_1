# Installation

## Prerequisites

| Requirement | Notes |
|---|---|
| Unity Hub + Unity **6000.6.0f1** | The project is built with this version. The code relies on `Awaitable` and UI Toolkit `PanelRenderer`, which older versions lack |
| WebGL Build Support module | Add it to the editor in Unity Hub (Installs → Add modules) for release builds |

Packages (Newtonsoft.Json, Unity Test Framework, URP and the rest) are listed in `Packages/manifest.json` and restored by the Package Manager on first open.

## Steps

1. **Clone the repository**

   ```bash
   git clone https://github.com/yao-amegandjin-ia/sb_ug_1.git
   ```

2. **Open the project**

   Unity Hub → **Add** → **Add project from disk** → select the `research-frenzy` folder → open with the matching editor. The first import takes several minutes.

3. **Configuration**

   There are no environment variables. Settings live in the Inspector:

   | Object (scene) | Field | Use |
   |---|---|---|
   | `GameInitializer` (Bootstrap) | **Save Backend** | `Local` (default) or `Api` |
   | `GameInitializer` (Bootstrap) | **Override Seed**, **Seed Override** | Repeatable clients and researchers |
   | `FirmController` (Research_Lab, Lab Systems) | all fields | Game tuning, see [usage.md](usage.md) |

   The API base URL and test player ID are constants in `Assets/Scripts/Bootstrap/GameInitializer.cs` (`_apiUrl`, `_playerId`).

4. **Run**

   Open any scene and press **Play**. `ForceBootstrapEntry` sets the Play Mode start scene to `Assets/Scenes/Bootstrap.unity`.

## Verify it works

- The Console shows, in order: `GameInitializer: game seed …`, `LocalSaveSystem: saves are kept in …`, `DataManager: loaded 12 methodologies, … requests …`, `GameInitializer: loading the Research_Lab and UI scenes`, `GameInitializer: startup finished`.
- No yellow config warning from `ConfigFiles` (that warning lists every bad CSV row).
- The start screen shows the starter researcher cards. After **START DAY 1**, the timer runs on the HUD and the first client walks in.
- After the first day summary with **SAVE & CONTINUE**, `Assets/LocalSaves/save.json` exists.

## WebGL build

1. **File → Build Profiles → Web** → **Switch Platform**.
2. Scene list: `Bootstrap` (index 0), `UI`, `Research_Lab`. All three are required; `SceneLoader` loads the last two by name.
3. Set **Player Settings → Version** (written to every log line as `build_version`).
4. For player builds, remove or disable `DemoButtons` (GameUI object, UI scene) and `DebugSkipDay` (Lab Systems).
5. **Build**, then serve the output folder from a web server:

   ```bash
   cd path/to/build
   python -m http.server 8000
   # open http://localhost:8000
   ```

   If the build uses compressed files, the server must send the matching `Content-Encoding` header; Unity's **Decompression Fallback** player setting avoids that requirement.

If the game calls the save API from a hosted build, the API must allow the game's origin (CORS).
