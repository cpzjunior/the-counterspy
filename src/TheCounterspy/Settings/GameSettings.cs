using System;
using System.Collections.Generic;
using System.Linq;

namespace TheCounterspy.Settings;

/// <summary>Color scheme of the menus and the HUD. The actual colors live in <c>Rendering/Themes.cs</c>.</summary>
public enum ThemeId
{
    /// <summary>Midnight blue and amber (default).</summary>
    Noir,

    /// <summary>Green phosphor, like an old monitor.</summary>
    RetroGreen,

    /// <summary>Purple and orange.</summary>
    Sunset,

    /// <summary>Light theme.</summary>
    Paper,
}

/// <summary>
/// Player preferences persisted between sessions. Plain settable properties, because the
/// object is saved and loaded as JSON.
/// </summary>
public sealed class GameSettings
{
    /// <summary>Highest value of every volume.</summary>
    public const int MaxVolume = 100;

    /// <summary>Null until the player picks a language on first launch.</summary>
    public string? Language { get; set; }

    /// <summary>Overall volume (0-100), applied on top of music and effects.</summary>
    public int MasterVolume { get; set; } = 80;

    /// <summary>Menu music volume (0-100).</summary>
    public int MusicVolume { get; set; } = 60;

    /// <summary>Sound effects volume (0-100).</summary>
    public int SfxVolume { get; set; } = 80;

    /// <summary>Borderless fullscreen instead of a window.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>Color scheme.</summary>
    public ThemeId Theme { get; set; } = ThemeId.Noir;

    /// <summary>Screen shake and particles. Some players find motion effects uncomfortable.</summary>
    public bool VisualEffects { get; set; } = true;

    /// <summary>Last choices made on the quick mission screen.</summary>
    public QuickMissionSettings QuickMission { get; set; } = new();

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    /// <param name="supportedLanguages">Language codes the game knows.</param>
    public void Sanitize(IEnumerable<string> supportedLanguages)
    {
        MasterVolume = Math.Clamp(MasterVolume, 0, MaxVolume);
        MusicVolume = Math.Clamp(MusicVolume, 0, MaxVolume);
        SfxVolume = Math.Clamp(SfxVolume, 0, MaxVolume);
        Theme = Enum.IsDefined(Theme) ? Theme : ThemeId.Noir;

        if (Language is not null && !supportedLanguages.Contains(Language))
        {
            Language = null;
        }

        QuickMission ??= new QuickMissionSettings();
        QuickMission.Sanitize();
    }
}
