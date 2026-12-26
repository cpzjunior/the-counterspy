| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Step-by-step guides for the most common changes, with the files each one touches. Code
comments stay in English, like the rest of the project.

## Add a screen (scene)

1. Create `Scenes/MyScene.cs`, deriving from `Scene`.
2. Build a `Menu` in the constructor and receive the scene to return to.
3. Implement `Update` (calling `_menu.Update(Input, Services.Audio)`) and `Draw`.
4. Open it from another scene: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

The switch happens at the start of the next update (`SceneManager`), so a scene can ask for
a switch in the middle of its own `Update` safely.

## Add a translated text

All texts live in **one** place: the table in `scripts/generate-texts.cs`, with the five
languages side by side.

1. Add a line: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Run `dotnet run scripts/generate-texts.cs` from the repository root. It rewrites
   `src/TheCounterspy/Content/Lang/*.json`.
3. Use it: `Text.Get("my.key")`, or `Text.Format("my.key", value)` for `{0}` placeholders.
4. Run `dotnet test`. It fails if a language misses a key, if placeholders differ between
   languages, if a key built from game data is missing (for example `contract.{Id}` for a new
   contract) or if a text uses a character the fonts cannot draw (only Latin-1 is included).

Keep texts short: menu rows have a fixed width. Long texts (briefings, help lines) are drawn
with `Renderer.DrawWrapped`, which breaks them into lines.

## Add a language

1. Add a column to the table in `scripts/generate-texts.cs` and its code to `codes`.
2. Register it in `Localization/LanguageCatalog.cs` (`All` and, optionally, `FromCulture`).
3. If the language needs characters beyond Latin-1, add a `CharacterRegion` to the
   `.spritefont` files in `Content/Fonts/` and use a font that contains them.

## Add an option

1. Add the property to `Settings/GameSettings.cs` and clamp it in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` or `ButtonItem`).
4. Add the label to the text table and regenerate.

<table>
<tr>
<td align="center"><img src="../media/images/options.png" alt="Options"><br><sub>Options</sub></td>
</tr>
</table>

## Add a contract

A contract is data in `Core/Contracts/ContractCatalog.cs`:

1. Add a value to `ContractId`, in story order.
2. Add a `ContractDefinition`: the stars it needs, a `MissionRules`, and the floors, top first.
   Each floor is two strings of 32 characters: what stands there, and which zone it is.
3. Add the texts: `contract.{Id}`, `.description`, `.help`, `briefing.{Id}`, `epilogue.{Id}`.
4. Give it colors in `Rendering/BuildingPalettes.cs`.
5. Run the tests and the balance simulation (below).

| Character | Meaning | Notes |
|---|---|---|
| `#` | Wall | Both ends of a floor must be walls; one in the middle splits the floor |
| `.` | Floor | |
| `D` | Door | Opens for anyone near it; blocks the view while closed |
| `S` | Stairs | Connected to the `S` in the same column one floor above or below |
| `L` | Elevator | Same column on neighboring floors, without gaps |
| `k` | Desk | May hold a paper; `k`, `K` and `X` together must be at least four |
| `K` | Desk with a paper | Always holds one |
| `X` | Safe | Always holds a paper; slow and noisy |
| `i` | Light switch | The light of the room, between the nearest doors and walls |
| `C` | Locker | A place to hide |
| `j` `o` `t` `s` | Racks | Cleaner, office clothes, lab coat, guard uniform |
| `V` | Camera | Hangs from the ceiling and sweeps 130 px to each side |
| `g` `e` | Guard, employee | Possible starting points; the mission draws among them |
| `E` | Exit | Exactly one, on the ground floor |

Zones: `P` public, `O` offices, `T` technical, `S` security.

```text
layout  #..k.e.iD..S...C.Di.e..k.Dik.e.#    top floor
zones   OOOOOOOOOPPPPPPPPPOOOOOOOOOOOOOO
layout  #.o..eiD...S..k..g.Di.e.S..C.k.#
zones   OOOOOOOOPPPPPPPPPPPPOOOOOOOOOOOO
layout  #E....g..i.S.C..Di...j..S...e..#    ground floor
zones   PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP
```

*The agency.* `ContractTests` checks every map: everything reachable on foot, enough papers and
guards, no gaps in elevator shafts, no stairs to nowhere. A typo is a failing test, not a
strange level.

<table>
<tr>
<td align="center"><img src="../media/images/mission-agency.png" alt="The same map in the game, during the lockdown"><br><sub>The same map in the game, during the lockdown</sub></td>
</tr>
</table>

## Add a disguise

1. Add a value to `Outfit` and a line to `OutfitCatalog` (`Core/People/Outfits.cs`): the zones
   it opens, how odd searching looks, and whether guards see through it.
2. Give its rack a character in `BuildingMap.Parse`.
3. Give it a look in `PeopleArt.Agent` and add `outfit.{Outfit}` and `outfit.{Outfit}.help`.

## Add a kind of guard

Add a value to `GuardKind` and a line to `GuardCatalog`: speeds, sight range, rest, chance to
change floors and reaction time. A new personality is a new line, not a new `if`. The test
`Running_away_beats_every_guard` reminds you to keep them slower than the agent.

## Tune the difficulty

Do not tune by feeling alone. `BalanceSimulator` plays hundreds of missions with three computer
agents (`BotProfile.Weak`, `Medium`, `Strong`) in a few seconds:

```csharp
var report = BalanceSimulator.Measure(ContractCatalog.Get(ContractId.Bank), BotProfile.Medium, runs: 300);
Console.WriteLine($"{report.CompletionRate:P0} completed, {report.Captured} captured");
```

The quickest way to run it is a test, or a small console project that references the game
project. The knobs, from gentle to strong:

- `SuspicionFactor` in the rules of the contract;
- `HeadStartSeconds`, the time to vanish after the last paper;
- the number of guards, and their `GuardKind`;
- the map: more doors and lockers are easier, a long open corridor is harder;
- `GuardCatalog` and `SuspicionRules` (they affect every contract).

The current numbers are in
[chapter 4](../04-contracts-and-balance/README.md#balance-by-simulation).

## Add a sound effect

1. Add a value to `SoundCue` in `Audio/AudioService.cs`.
2. Synthesize it in the `AudioService` constructor with `ToneGenerator.Generate`.
3. Play it where it makes sense, usually in an event handler of `MissionScene`:
   `Services.Audio.Play(SoundCue.MyCue);`

## Change the music

`Audio/Music/MenuTheme.cs` is the score: chords, melody, bass and drums as lists of notes.
Change the notes, run the game and listen. `MusicTests` protect the comfort rules (nothing
above G5, melody on the D minor pentatonic scale, a complete 16-bar loop).

## Change the icon

The icon is drawn in code by `scripts/make-icon.cs`. Change the shapes and run
`dotnet run scripts/make-icon.cs` from the repository root: it rewrites
`src/TheCounterspy/Icon.ico` (several sizes, for Windows) and `Icon.bmp` (the window icon).

## Capture screenshots and video

Both work in Debug and Release builds. Screenshots go to `Pictures/The Counterspy/` and
videos to `Videos/The Counterspy/` (or the home folder, where those folders do not exist).

- **F2** saves a PNG of the 1280x720 virtual screen, without the letterbox bars, whatever
  the window size.
- **F3** starts and stops an MP4 recording (H.264, 60 fps). A blinking red dot shows on the
  window while recording; it is not in the video.

A short message at the bottom of the window confirms that each capture was saved, or
explains a failure (ffmpeg not found, file not saved). Like the red dot, it is drawn on the
window only and never appears in screenshots or videos.

Recording needs [ffmpeg](https://ffmpeg.org) on the `PATH` (on Windows:
`winget install Gyan.FFmpeg`, then reopen the terminal or the IDE). Without it, F3 only shows
a message.

How it works (`Rendering/FrameCapture.cs`): after `Renderer.EndFrame`, the frame still sits
in the renderer's `RenderTarget2D`. The screenshot calls `SaveAsPng` on it; the recorder
copies it with `GetData` and writes the raw pixels to the standard input of an `ffmpeg`
process, which encodes them. Things to know:

- The video is silent: MonoGame does not expose the mixed audio. Use
  [OBS Studio](https://obsproject.com) when a trailer needs sound.
- Reading the GPU every frame costs a few milliseconds, and the game waits if ffmpeg falls
  behind. Frames are never dropped, but a slow machine plays slower while recording.
- Closing the game stops the recording and still leaves a playable file. Stopping the game
  with the debugger's Stop button kills it and can leave a broken file: stop with F3 first.

## Build the browser and Android versions

Both compile the same source files as the desktop game; each project only adds an entry point
and one platform class. They are not in the solution, because they need extra tools and the
desktop game does not.

### Browser

**Uses:** the project `src/TheCounterspy.Web`, .NET compiled to WebAssembly, and a preview of
MonoGame, the first with web support.

**Install**, only once (`dotnet-serve` is a small web server for testing):

```bash
dotnet workload restore src/TheCounterspy.Web/TheCounterspy.Web.csproj
dotnet tool install -g dotnet-serve
```

**Build and test:**

```bash
dotnet publish src/TheCounterspy.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Open `http://localhost:8080`. Opening `index.html` from the disk does not work. To publish, send
the content of `artifacts/web/wwwroot` to itch.io or GitHub Pages as it is. Saves stay in the
player's browser.

### Android

**Uses:** the project `src/TheCounterspy.Android`, the stable MonoGame, the Android SDK and a JDK.
Visual Studio is not required.

**Install**, only once. The second command downloads the Android SDK and the JDK to `C:\android`
and accepts the Android licenses; the last two tell the build where they are. On Linux and macOS,
change the folders and set the two variables in your shell.

```powershell
dotnet workload install android
dotnet build src/TheCounterspy.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Open a new terminal afterwards. If you use Visual Studio, its ".NET Multi-platform App UI
development" workload replaces this step.

**Build and test**, with a phone connected (USB debugging on) or an emulator open:

```bash
dotnet build src/TheCounterspy.Android -t:Run
```

To get an `.apk` to copy to the phone, use `./scripts/publish.ps1 -Android`
([Publish a release](#publish-a-release)).

To support another system, implement `Platform/IGamePlatform.cs` in a new project like these.

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `TheCounterspy.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself.
`-Web` adds the browser version as a `.zip` and `-Android` adds an `.apk`, signed with the
debug key of the computer that builds it: a phone only updates the game if the new `.apk` has
the same key.

Previous: [2. Stealth and navigation](../02-stealth-and-navigation/README.md) · Next: [4. Contracts and balance](../04-contracts-and-balance/README.md)
