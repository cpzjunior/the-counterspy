| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# The Counterspy

Somebody in the building is selling secrets. Walk in through the front door, borrow the right
clothes, search the desks, work out who the spy is, and walk out again before the guards do the
same with you. A 2D stealth and deduction game built with MonoGame (C#/.NET).

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **A mystery that changes every time:** the spy, the suspects and the clues are drawn again
  in each mission, and the evidence always points to exactly one person.
- **A dossier that shows its work:** traits that match a clue are green, contradictions are
  red. Reading it stops the clock.
- **Disguises with a price:** cleaner, office worker, technician or guard. Each opens some
  areas and has its own weakness.
- **Fair stealth:** you always see what the guards see, and the bar on top says *why* you look
  suspicious.
- **Guards who only know what they saw:** they run to the last place they saw you, look around
  and give up. Doors block the view, lockers hide you, and guards never take the elevator.
- **Six contracts, six twists:** the startup (basics), the agency (disguises), the bank
  (elevators), the laboratory (cameras), the tower (planted evidence) and the headquarters
  (darkness, and a spy who runs).
- **Stars:** fulfill the contract, leave no trace, beat the par time. Stars open new contracts.
- **Quick mission:** any unlocked building with your own guards, suspects, planted clue and
  lights.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); three volumes;
  fullscreen; 4 color themes; a switch for motion effects. Keyboard and gamepad work at the
  same time.
- **No asset files:** art is primitive shapes, and effects and menu music are synthesized in
  code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/mission-agency.png" alt="The agency: a guard comes over to have a look"><br><sub>The agency: a guard comes over to have a look</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/dossier-tower.png" alt="The dossier: one of these clues is a lie"><br><sub>The dossier: one of these clues is a lie</sub></td>
<td align="center"><img src="docs/media/images/mission-laboratory.png" alt="The laboratory: cameras sweep the floor"><br><sub>The laboratory: cameras sweep the floor</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-headquarters.png" alt="The headquarters: flashlights give the guards away"><br><sub>The headquarters: flashlights give the guards away</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Contracts and stars"><br><sub>Contracts and stars</sub></td>
</tr>
</table>

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Windows, Linux or macOS (MonoGame DesktopGL)

## Run

```bash
dotnet run --project src/TheCounterspy
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and
builds the fonts.

## How to play

| | Keyboard | Gamepad |
|---|---|---|
| Walk | A/D or left/right arrows | Left stick or D-pad |
| Run | Shift | RB or RT |
| Stairs (press), elevator (hold) | W/S or up/down arrows | Left stick or D-pad |
| Search, hide, change clothes | E or Space | A |
| Accuse the suspect next to you | F | X |
| Dossier | Tab or Q | Y |
| Pause | Esc or P | Start |
| Menus | Arrows, Enter, Esc (or the mouse) | D-pad, A, B |
| Fullscreen | F11 or Alt+Enter | — |
| Screenshot | F2 | — |
| Record video (needs ffmpeg) | F3 | — |

1. **Search** the desks with the yellow sign. Some hold a clue about the spy.
2. **Observe** the employees: walk near them, and their details go into the dossier.
3. **Accuse** when only one suspect is left. A wrong accusation raises the alarm.
4. **Leave** through the green door on the ground floor.

The stripe under each ceiling shows who belongs in the room: gray for anyone, green for
office staff and cleaners, blue for technicians, red for security only.

In Debug builds, **F9** completes the mission and **F10** gets you captured at once, handy for
exploring the later contracts.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, patterns, coordinate systems |
| [2. Stealth and navigation](docs/02-stealth-and-navigation/README.md) | Game loop, routes through stairs, lines of sight, suspicion, guard behavior, elevators |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, a text, a language, a contract, a disguise, a trait, a guard, a sound; capture screenshots and video; publish |
| [4. Investigation and contracts](docs/04-investigation-and-contracts/README.md) | Generating solvable mysteries, planted evidence, stars, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference
types and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained zip per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [The Counterspy: Infiltrate, Disguise, Discover](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/the-counterspy-infiltrate-disguise-discover),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro
(Mark Simonson), both under the SIL Open Font License (see `src/TheCounterspy/Content/Fonts`).
Music and sound effects: original, generated by the game's code.
