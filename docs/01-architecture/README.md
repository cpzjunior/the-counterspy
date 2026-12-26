| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The Counterspy is one MonoGame project whose layers are separated by folder. One rule holds it
together: **`Core/` does not know that MonoGame exists**, and dependencies only point into it.

```text
Scenes  UI  Rendering  Input  Audio  Localization  Settings
   \      \      |        |      |         |          /
                          Core
        (building, people, mission, contracts)
```

Because of that rule, a whole mission runs without a window. The tests build a corridor with
one guard, and the balance simulation plays thousands of missions in seconds.

## What lives where

| Folder | Content |
|---|---|
| `Core/Building/` | `BuildingMap` (parsed from text), `Navigator` (routes), `Elevator`, `SecurityCamera` |
| `Core/People/` | `Walker` (a body that walks and takes stairs), `Guard`, `Employee`, `SpyHunter`, outfits and looks |
| `Core/` | `Mission` (one mission, start to end), `Agent`, `MissionRules`, `MissionResult`, `SuspicionRules` |
| `Core/Contracts/` | `ContractCatalog` (the six contracts), `CampaignProgress` |
| `Core/Controllers/`, `Core/Simulation/` | `IAgentController`, `AgentBot`, `BalanceSimulator` |
| `Core/Events/` | The event bus and the events of a mission |
| `Scenes/` | One class per screen, plus the status bar |
| `Rendering/` | Virtual screen, building and people drawn with shapes, palettes, frame capture |
| `Input/`, `UI/`, `Audio/`, `Localization/`, `Settings/` | Devices, menus, synthesized sound, translations, saves |
| `Platform/` | What changes between desktop, browser and Android |
| `CounterspyGame.cs` | The composition root: creates every service once and wires them |

## Two worlds of coordinates

Core never talks about pixels on the screen. A `Place` is a floor and a horizontal position:
`new Place(2, 340f)`. Floor 0 is the ground floor, and there is no Y, because nobody jumps.

`Rendering/BuildingLayout.cs` is the only class that knows where the building is on the
1280x720 virtual screen. Worked example, in a five-floor building (120 px per floor): floor 2
stands at `700 - 2 x 120 = 460`, so the place above is drawn at (340, 460). In a three-floor
building the floors are 150 px tall, and the same place moves to (340, 400) without a single
rule noticing.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, whether a finger is the usual control.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/TheCounterspy` | `DesktopPlatform` | Files | — |
| `src/TheCounterspy.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/TheCounterspy.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch enters at the same place as the other devices: `AgentTouch` turns fingers into an `AgentCommand` and
knows nothing about buildings. `PlayerController` hands it over while a finger is the device in use.

## Patterns, and why they are here

- **Composition over inheritance:** `Agent`, `Guard` and `Employee` each *own* a `Walker`.
  When an employee turns out to be the spy, `SpyHunter` simply takes over the same body: with a
  base class, the person would have had to change type in the middle of the game.
- **Command and strategy:** the player and the bot implement `IAgentController` and return an
  `AgentCommand` ("walk left, holding run"). The mission enforces the same limits for both.
- **Event bus:** `Mission` publishes `PaperTaken` or `AlarmRaised` and does not know that a
  sound plays and a banner opens. Scenes subscribe in `Enter` and dispose in `Exit`.
- **One question, one place:** `Mission.SightEndOf` answers "how far does this guard see?" for the
  rules *and* for the drawing of the light cone. If the two were computed apart, the player would
  sooner or later be caught by an invisible guard.
- **Rules as data:** a contract is a `MissionRules` record changed with `with`, plus a map
  written as text. A new building is a new entry, not a new `if`.
- **State machines:** `SceneManager` for screens, `MissionPhase` for a mission, `GuardState`
  for a guard.
- **Seeded randomness:** the same seed and the same commands replay the same mission. Tests
  depend on it, and so do the simulations.

```csharp
// A whole mission in a test: no window, no clock, no mocks.
var mission = new Mission(map, rules, new EventBus(), seed: 1);
mission.Update(1f / 60f, new AgentCommand(1f, Run: true));
```

## Compared with a business application

| Business application | This game |
|---|---|
| A request arrives, a response leaves | A loop calls `Update` and `Draw` 60 times per second |
| Repositories and a database | Two small JSON files, repaired on load (`JsonFileStore<T>`) |
| Services call each other | The mission publishes events |
| A dependency injection container | About thirty lines of `new` in `CounterspyGame.LoadContent` |
| Validation of incoming data | `BuildingMap.Parse` rejects a map with a typo |

An entity component system would be more than this game needs: there is one agent, up to five
guards and up to eight employees.

Back to the [README](../../README.md) · Next: [2. Stealth and navigation](../02-stealth-and-navigation/README.md)
