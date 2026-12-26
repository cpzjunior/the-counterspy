using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheCounterspy.Audio;
using TheCounterspy.Core;
using TheCounterspy.Core.Events;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Localization;
using TheCounterspy.Rendering;
using TheCounterspy.Scenes;
using TheCounterspy.Settings;
using Xunit;

namespace TheCounterspy.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Placeholders_match_in_every_language()
    {
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                Assert.True(Placeholders(text) == Placeholders(table[key]), $"{language.Code}: '{key}' has different placeholders.");
            }
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"contract.{contract}"), so a typo or
        // a new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string>();
        foreach (var contract in Enum.GetValues<ContractId>())
        {
            keys.AddRange(new[] { $"contract.{contract}", $"contract.{contract}.description", $"contract.{contract}.help", $"briefing.{contract}", $"epilogue.{contract}" });
        }

        keys.AddRange(Enum.GetValues<Outfit>().SelectMany(outfit => new[] { $"outfit.{outfit}", $"outfit.{outfit}.help" }));
        keys.AddRange(Enum.GetValues<Zone>().Select(zone => $"zone.{zone}"));
        keys.AddRange(Enum.GetValues<SuspicionReason>().Where(reason => reason != SuspicionReason.None).Select(reason => $"odd.{reason}"));
        keys.AddRange(Enum.GetValues<SpotKind>().Select(kind => $"prompt.{kind}"));
        keys.AddRange(Enum.GetValues<EndCause>().Select(cause => $"end.{cause}"));
        keys.AddRange(Enum.GetValues<EndCause>().Where(cause => cause != EndCause.Completed).Select(cause => $"end.{cause}.help"));
        keys.AddRange(Enum.GetValues<GuardLevel>().Select(level => $"guards.{level}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(theme => $"theme.{theme}"));
        keys.AddRange(from moment in new[] { "odd", "alarm", "lost" } from line in Enumerable.Range(1, MissionScene.BarkVariations) select $"bark.{moment}.{line}");
        keys.AddRange(new[] { "capture.screenshotSaved", "capture.recordingStarted", "capture.videoSaved", "capture.ffmpegMissing", "capture.failed" });
        keys.AddRange(new[] { "campaign.needs.one", "campaign.locked.help.one" });

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Append(GameInfo.Title);

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick mission", localizer.Get("menu.quickMission"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Missão rápida", localizer.Get("menu.quickMission"));
        Assert.Equal("Papéis: 2/5", localizer.Format("result.papers", 2, 5));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }

    [Fact]
    public void Briefing_help_and_goal_fit_their_panel_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            foreach (var contract in ContractCatalog.All)
            {
                var goal = text.Format("briefing.goal", contract.Rules.Papers, ScreenDrawing.Clock(contract.Rules.ParSeconds));
                var helpLines = Lines(text.Get($"contract.{contract.Id}.help"), BriefingScene.HelpWidth, BriefingScene.HelpScale);
                var goalLines = Lines(goal, BriefingScene.HelpWidth, BriefingScene.GoalScale);

                var bottom = BriefingScene.PanelBottom(helpLines, goalLines, UiLineSpacing);

                Assert.True(bottom <= BriefingScene.PanelBottomLimit, $"{language.Code}: the help of {contract.Id} is too long ({helpLines} lines).");
            }
        }
    }

    [Fact]
    public void Contract_names_do_not_touch_the_stars_they_need_in_any_language()
    {
        // The menu leaves 24 pixels on each side of a row; the two texts need a gap between them.
        const float room = CampaignScene.RowWidth - 2f * 24f - 24f;
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            foreach (var contract in ContractCatalog.All.Where(contract => contract.StarsToUnlock > 0))
            {
                var characters = text.Get($"contract.{contract.Id}").Length + text.Format(CampaignScene.StarsKey("campaign.needs", contract.StarsToUnlock), contract.StarsToUnlock).Length;

                Assert.True(characters * UiCharacterWidth * CampaignScene.RowTextScale <= room, $"{language.Code}: the row of {contract.Id} is too long.");
                Assert.True(text.Get($"contract.{contract.Id}").Length * UiCharacterWidth * CampaignScene.TouchRowTextScale <= CampaignScene.TouchRowWidth - 2f * 24f - 70f, $"{language.Code}: the narrow row of {contract.Id} is too long.");
            }
        }
    }

    [Fact]
    public void Mission_bar_and_star_texts_fit_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            void Fits(string key, float width, float scale, params object[] values)
            {
                var shown = text.Format(key, values);
                Assert.True(shown.Length * UiCharacterWidth * scale <= width, $"{language.Code}: '{shown}' is too long.");
            }

            Fits("objective.papers", MissionHud.ObjectiveWidth, MissionHud.ObjectiveScale, 5, 5);
            foreach (var key in new[] { "objective.vanish", "objective.watched", "objective.hunted", "objective.leave" })
            {
                Fits(key, MissionHud.ObjectiveWidth, MissionHud.ObjectiveScale);
            }

            Fits("hud.wanted", MissionHud.OutfitWidth, MissionHud.SmallScale, 20);
            Fits("hud.noise.touch", TouchLayout.Noise.Width - 8f, MissionHud.TouchNoiseScale);
            Fits("hud.alarm", MissionHud.MeterWidth, MissionHud.SmallScale);
            foreach (var outfit in Enum.GetValues<Outfit>())
            {
                Fits($"outfit.{outfit}", MissionHud.OutfitWidth, MissionHud.SmallScale);
            }

            foreach (var reason in Enum.GetValues<SuspicionReason>().Where(reason => reason != SuspicionReason.None))
            {
                Fits($"odd.{reason}", MissionHud.MeterWidth, MissionHud.SmallScale);
            }

            Fits("hud.noise", MissionHud.NoiseWidth, MissionHud.NoiseScale, "R");
            foreach (var star in new[] { "result.star.done", "result.star.ghost", "result.star.fast" })
            {
                Fits(star, ResultScene.StarSpacing, ResultScene.StarLabelScale);
            }
        }
    }

    [Fact]
    public void One_star_is_singular()
    {
        var text = LoadLocalizer("pt-BR");

        Assert.Equal("Exige 1 estrela", text.Format(CampaignScene.StarsKey("campaign.needs", 1), 1));
        Assert.Equal("Exige 3 estrelas", text.Format(CampaignScene.StarsKey("campaign.needs", 3), 3));
    }

    /// <summary>Width of every character of the UI font at scale 1: Anonymous Pro is monospaced.</summary>
    private const float UiCharacterWidth = 20f;

    /// <summary>Height of a line of the UI font at scale 1.</summary>
    private const float UiLineSpacing = 37f;

    private static int Lines(string text, float width, float scale) =>
        Renderer.WrapLines(text, width, line => line.Length * UiCharacterWidth * scale).Count;

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(value => value));
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "counterspy-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.QuickMission.Papers = 4;
        original.QuickMission.Guards = GuardLevel.Alert;
        original.QuickMission.Contract = ContractId.Bank;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(4, loaded.QuickMission.Papers);
        Assert.Equal(GuardLevel.Alert, loaded.QuickMission.Guards);
        Assert.Equal(ContractId.Bank, loaded.QuickMission.Contract);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickMission": { "Papers": 99 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(QuickMissionSettings.MaxPapers, settings.QuickMission.Papers);
    }

    [Fact]
    public void Campaign_round_trips()
    {
        var store = new JsonFileStore<CampaignProgress>(Storage(), "campaign.json", progress => progress.Sanitize());
        var campaign = new CampaignProgress();
        campaign.Record(ContractId.Startup, new MissionResult(EndCause.Completed, 60f, 80f, 1, 2, 2, "Ana"));
        campaign.SeenBriefings.Add(ContractId.Startup);
        store.Save(campaign);

        var loaded = store.Load();

        Assert.Equal(2, loaded.RecordOf(ContractId.Startup).Stars);
        Assert.Equal(60f, loaded.RecordOf(ContractId.Startup).BestSeconds);
        Assert.Equal(new[] { ContractId.Startup }, loaded.SeenBriefings);
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "the-counterspy-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Fact]
    public void Samples_stay_within_the_requested_amplitude()
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, Waveform.Triangle, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }
}
