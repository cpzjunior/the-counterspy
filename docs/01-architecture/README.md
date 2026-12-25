| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The Counterspy is one MonoGame project whose layers are separated by folder. One rule holds it
together: **`Core/` does not know that MonoGame exists**, and dependencies only point into it.

```text
Scenes  UI  Rendering  Input  Audio  Localization  Settings
   \      \      |        |      |         |          /
                          Core
        (building, people, investigation, mission)
```

Because of that rule, a whole mission runs without a window. The tests build a corridor with
one guard, and the balance simulation plays thousands of missions in seconds.

## What lives where

| Folder | Content |
|---|---|
| `Core/Building/` | `BuildingMap` (parsed from text), `Navigator` (routes), `Elevator`, `SecurityCamera` |
| `Core/People/` | `Walker` (a body that walks and takes stairs), `Guard`, `Employee`, traits and outfits |
| `Core/Investigation/` | `CaseFile` (the truth), `Clue`, `Dossier` (what the player knows) |
| `Core/` | `Mission` (one mission, start to end), `Agent`, `MissionRules`, `MissionResult`, `SuspicionRules` |
| `Core/Contracts/` | `ContractCatalog` (the six contracts), `CampaignProgress` |
| `Core/Controllers/`, `Core/Simulation/` | `IAgentController`, `AgentBot`, `BalanceSimulator` |
| `Core/Events/` | The event bus and the events of a mission |
| `Scenes/` | One class per screen, plus the status bar and the dossier panel |
| `Rendering/` | Virtual screen, building and people drawn with shapes, palettes, frame capture |
| `Input/`, `UI/`, `Audio/`, `Localization/`, `Settings/` | Devices, menus, synthesized sound, translations, saves |
| `CounterspyGame.cs` | The composition root: creates every service once and wires them |

## Two worlds of coordinates

Core never talks about pixels on the screen. A `Place` is a floor and a horizontal position:
`new Place(2, 340f)`. Floor 0 is the ground floor, and there is no Y, because nobody jumps.

`Rendering/BuildingLayout.cs` is the only class that knows where the building is on the
1280x720 virtual screen. Worked example, in a five-floor building (120 px per floor): floor 2
stands at `700 - 2 x 120 = 460`, so the place above is drawn at (340, 460). In a three-floor
building the floors are 150 px tall, and the same place moves to (340, 400) without a single
rule noticing.

## Patterns, and why they are here

- **Composition over inheritance:** `Agent`, `Guard` and `Employee` each *own* a `Walker`.
  A common base class would have mixed three unrelated ways of deciding.
- **Command and strategy:** the player and the bot implement `IAgentController` and return an
  `AgentCommand` ("walk left, holding run"). The mission enforces the same limits for both.
- **Event bus:** `Mission` publishes `ClueFound` or `AlarmRaised` and does not know that a
  sound plays and a banner opens. Scenes subscribe in `Enter` and dispose in `Exit`.
- **Two views of the truth:** `CaseFile` knows who the spy is; `Dossier` only knows what was
  found. The screen draws the dossier, so a drawing bug cannot leak the solution.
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
