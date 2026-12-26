| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# The Counterspy: Infiltrate, Disguise, Discover

Somebody in the building is selling secrets, and the proof is on paper. Walk in through the front
door, steal every page, vanish when the alarm goes off, and bring the name to your client. A 2D
stealth game built with MonoGame (C#/.NET).

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **Pressure that only grows:** each paper makes the guards faster and sharper, and the last one
  locks the building down. Then you hide, or you get caught.
- **Tools, not weapons:** noise lures guards, a light switch blinds them, lockers hide you, and the
  elevator is the one place they never take.
- **Disguises that buy time:** cleaner, office worker, technician or guard. They work from afar;
  up close, every guard starts to wonder.
- **Witnesses:** employees who see you going through a desk call security.
- **Fair stealth:** you always see what the guards see, and the bar on top says *why* you look
  suspicious. Guards only know what they saw: they run to the last place they saw you.
- **Six contracts, six twists:** the startup (basics), the agency (disguises), the bank
  (elevators and a vault), the laboratory (cameras, blind in the dark), the tower (noisy safes)
  and the headquarters (darkness, and a spy who hunts you).

- **Stars:** fulfill the contract, raise no alarm before the last paper, beat the par time. Stars open new contracts.
- **Quick mission:** any unlocked building with your own guards, number of papers and lights.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); three volumes;
  fullscreen; 4 color themes; a switch for motion effects. Keyboard and gamepad work at the
  same time.
- **No asset files:** art is primitive shapes, and effects and menu music are synthesized in
  code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/mission-agency.png" alt="The agency, locked down: hide until they give up"><br><sub>The agency, locked down: hide until they give up</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-tower.png" alt="The tower: a safe takes time, and clicks"><br><sub>The tower: a safe takes time, and clicks</sub></td>
<td align="center"><img src="docs/media/images/mission-laboratory.png" alt="The laboratory: cameras sweep the floor"><br><sub>The laboratory: cameras sweep the floor</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/mission-headquarters.png" alt="The headquarters: the spy drops the act"><br><sub>The headquarters: the spy drops the act</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Contracts and stars"><br><sub>Contracts and stars</sub></td>
</tr>
</table>

## Videos

Silent recordings, made with F3:

- [The startup: a clean job, three stars](docs/media/videos/video-20261225-003000.mp4) (1:12)
- [The agency: a witness calls security](docs/media/videos/video-20261225-003119.mp4) (0:39)
- [The bank: caught during the lockdown](docs/media/videos/video-20261225-003214.mp4) (1:53)

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/TheCounterspy` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/TheCounterspy.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/TheCounterspy.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/TheCounterspy
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and
builds the fonts.

## How to play

| | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Walk | A/D or left/right arrows | Left stick or D-pad | Left thumb, anywhere on the left half |
| Run | Shift | RB or RT | Hold the right half |
| Stairs (press), elevator (hold) | W/S or up/down arrows | Left stick or D-pad | Left thumb up or down |
| Search, hide, change clothes, lights | E or Space | A | Tap the right half |
| Make a noise | R | B | Button on the bar |
| Pause | Esc or P | Start | Button in the corner |
| Menus | Arrows, Enter, Esc (or the mouse) | D-pad, A, B | Buttons on the screen, or two taps on the row |
| Fullscreen | F11 or Alt+Enter | — | — |
| Screenshot | F2 | — | — |
| Record video (needs ffmpeg) | F3 | — | — |

1. **Search** the desks with the yellow sign, out of sight. Some hold a paper.
2. **Watch the pressure:** after each paper the guards walk faster and see farther.
3. **Vanish** after the last one. You have a few seconds; then the guards hunt you and one of them
   watches the exit.
4. **Leave** through the green door once the way is free, or make it free with a noise.

The stripe under each ceiling shows who belongs in the room: gray for anyone, green for
office staff and cleaners, blue for technicians, red for security only.

In Debug builds, **F9** completes the mission and **F10** gets you captured at once, handy for
exploring the later contracts.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, patterns, coordinate systems |
| [2. Stealth and navigation](docs/02-stealth-and-navigation/README.md) | Game loop, routes through stairs, lines of sight, suspicion, light and noise, guards, the lockdown |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, a text, a language, a contract, a disguise, a guard, a sound; capture screenshots and video; publish |
| [4. Contracts and balance](docs/04-contracts-and-balance/README.md) | One new idea per contract, building tension, stars, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference
types and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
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
