using Microsoft.Xna.Framework;
using TheCounterspy.Settings;

namespace TheCounterspy.Rendering;

/// <summary>
/// Colors of the menus and the HUD. Scenes ask the <see cref="Renderer"/> for its current
/// theme instead of hard-coding colors, so switching themes is instant. The buildings keep their
/// own colors (see <see cref="BuildingPalettes"/>): a bank should look like a bank.
/// </summary>
/// <param name="Background">Screen background.</param>
/// <param name="Panel">Boxes drawn over everything else (HUD bar, contract cards).</param>
/// <param name="Line">Quiet decorations and outlines.</param>
/// <param name="Text">Main text.</param>
/// <param name="TextDim">Secondary text (hints, locked items).</param>
/// <param name="Accent">Highlights: selected menu row, titles, stars.</param>
/// <param name="Good">Good news: spy exposed, suspect cleared, exit open.</param>
/// <param name="Bad">Bad news: alarm, wrong accusation, captured.</param>
public sealed record Theme(
    Color Background,
    Color Panel,
    Color Line,
    Color Text,
    Color TextDim,
    Color Accent,
    Color Good,
    Color Bad);

/// <summary>The available themes, indexed by <see cref="ThemeId"/>.</summary>
public static class ThemeCatalog
{
    /// <summary>Returns the colors of a theme.</summary>
    /// <param name="id">Which theme.</param>
    public static Theme Get(ThemeId id) => id switch
    {
        ThemeId.RetroGreen => new Theme(
            new Color(6, 18, 10), new Color(14, 34, 20), new Color(40, 90, 52), new Color(170, 255, 170),
            new Color(90, 150, 100), new Color(220, 255, 120), new Color(120, 255, 140), new Color(255, 150, 90)),
        ThemeId.Sunset => new Theme(
            new Color(38, 16, 46), new Color(56, 26, 66), new Color(110, 64, 120), new Color(255, 232, 220),
            new Color(190, 150, 170), new Color(255, 176, 84), new Color(140, 230, 150), new Color(255, 92, 122)),
        ThemeId.Paper => new Theme(
            new Color(238, 233, 220), new Color(250, 247, 238), new Color(196, 186, 166), new Color(40, 40, 48),
            new Color(118, 110, 100), new Color(214, 90, 36), new Color(40, 140, 70), new Color(196, 44, 72)),
        _ => new Theme(
            new Color(12, 16, 28), new Color(24, 30, 48), new Color(62, 74, 108), new Color(232, 236, 246),
            new Color(142, 152, 180), new Color(255, 196, 72), new Color(104, 214, 146), new Color(255, 98, 98)),
    };
}
