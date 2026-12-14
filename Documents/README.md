# Research Frenzy

##  Documentation
| | |
|---|---|
| [Architecture](docs/architecture.md) | System design, components and flow |
| [Structure](docs/structure.md) | Project organization and responsibilities |
| [Installation](docs/installation.md) | Requirements and steps to run the project |
| [Technical decisions](docs/decisions.md) | Trade-offs and design justifications |
| [Usage guide](docs/usage.md) | How the game plays, tuning, config spreadsheets |
| [API](docs/api.md) | Save API endpoints, save format, C# public interfaces |
| [Data logging](docs/data-logging.md) | Every logged event, where the files go, hooking up an API |
| [Glossary](docs/glossary.md) | The game's and the code's terms |
| [Open items](docs/open-items.md) | What is unfinished, release checklist, suggested refactors |
| API reference (DocFX) | Every public class and member, generated from the `///` comments. See *API reference* below |

---

## Description

Research Frenzy is a single-player Unity game, built for WebGL, in which the player runs a research consulting firm.

Clients will enter the lab with a request, where the player will interact with them to view their request. The player decides if that request is researchable. If it is researchable, the player is able to take the client to a hired researcher that specializes in different methodologies. The player will first select the research **approach** (Quantitative, Qualititative, or Mixed Methods) and a **methodology** / research type that the hired researcher knows. The client will then be assigned to the researcher for some time, until the request is resolved and the player can go collect the money if they answered correctly. 

The game is measured in days, with 7 days in total. Each increasing day adds more clients to answer, along with adding some additional time. A day ends when there are no more clients for the day or the day timer ends. After a day ends, the player can buy upgrades or hire researchers to help them succeed in future days. Players save at the end of the day, where they can choose to save and quit, or save and continue.

If half or more of a day's requests fail, the player has failed and a Game Over screen will pop up. The player can either restart the day, or restart the whole game, whichever they prefer. 

## Quick start

1. Open the project folder in Unity Hub with **Unity 6000.6.0f1** .
2. Open any scene and press **Play**. An Editor hook always starts Play Mode from `Assets/Scenes/Bootstrap.unity`.
3. Pick a starter researcher on the start screen and press **START**.
4. Click a client at the entrance, choose **We can help**, walk them to a researcher, click the researcher and make a match.

The save goes to `Assets/LocalSaves/save.json`; delete it to start clean.

## Technologies used

| Category | Technology |
|---|---|
| Engine | Unity 6000.6.0f1 (`Awaitable`, UI Toolkit `PanelRenderer`), Universal Render Pipeline |
| Language | C# (one assembly, `GameScripts.asmdef`, assembly name `NewAssembly`) |
| UI | UI Toolkit: UXML layouts + USS styles |
| Serialization | Newtonsoft.Json |
| Build target | WebGL (Editor and desktop for development) |
| Browser glue | `SaveStorage.jslib` (localStorage), `DataLogging.jslib` (IndexedDB sync, downloads) |

## Quick installation

1. Clone the GitLab repository and open the folder in Unity Hub with Unity 6000.6.0f1 and the WebGL Build Support module.
2. Let Unity import packages, then press Play from any scene.

Details: [docs/installation.md](docs/installation.md).

## Architecture (summary)

Three scenes load together. `Bootstrap` owns what outlives a scene (`DataManager`: the save and the config spreadsheets). `Research_Lab` owns the game rules through `FirmController`, which builds plain C# controllers (`DayClock`, `ClientController`, `ResearchController`, `MoneyController`) and `UpgradeController`. `UI` only displays state and forwards clicks. Each scene exposes one `ISceneInitializable`, through which `GameInitializer` hands in the shared systems. Details: [docs/architecture.md](docs/architecture.md).

## Project structure

```
Assets/
├── Scenes/            Bootstrap, UI, Research_Lab
├── Scripts/
│   ├── Bootstrap/     startup, DataManager, save systems
│   ├── GameLogic/     FirmController + controllers, day, scoring, upgrades
│   ├── Clients/       client data, generator, spawner, body
│   ├── Researchers/   researcher data, levels, generator, spawner, body
│   ├── Characters/    player movement, layered NPC animation
│   ├── Config/        CSV reader and parsers
│   ├── GameDataObjects/ save and config data shapes, libraries
│   ├── DataLogging/   research data log
│   ├── Interfaces/    ISaveSystem, ISceneInitializable
│   └── UI/            UIInitializer and every screen
├── UI/                UXML + USS per screen
├── Resources/Config/  the four game-content CSVs
├── Resources/Upgrades/ upgrade assets
├── Plugins/WebGL/     .jslib browser plugins
└── Tests/             NUnit tests
```

Details: [docs/structure.md](docs/structure.md).

## API reference

Every public and protected class and member in `Assets/Scripts` has a `///` XML doc comment. [DocFX](https://dotnet.github.io/docfx/) turns them, together with the guides in `docs/`, into one website:

The documentation lives in the `Documents` folder, next to the Unity project rather than inside it:

```
EUReCA Game Development/
├── Documents/            this documentation: README.md, docs/, docfx.json, api/, _site/
└── Research Frenzy!/     the Unity project (DocFX reads ../Research Frenzy!/Assets/Scripts)
```

You need the .NET 8 SDK. Then, from the `Documents` folder:

```bash
dotnet tool install -g docfx --version 2.78.3   # once (newer DocFX needs a newer .NET)
docfx docfx.json --serve --port 8090             # builds api/ and _site/, serves on http://localhost:8090
```

Port 8090 keeps clear of the save API on 8080. A built copy is in `_site/` (open it through any web server, e.g. `python -m http.server 8090` inside `_site`). Rebuild after changing comments or guides. DocFX reads the `.cs` files directly without Unity's DLLs, so `docfx.json` sets `allowCompilationErrors`: the build prints "UnityEngine could not be found" errors, but the pages are complete; Unity types such as `MonoBehaviour` just aren't linked. The `api/*.yml` files and `_site/` are generated. In your IDE the same comments show as tooltips.

If the Unity project folder is renamed or moved, change the `src` path in `docfx.json`.
