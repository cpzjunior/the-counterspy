using System.Linq;
using Microsoft.Xna.Framework;
using TheCounterspy.Core;
using TheCounterspy.Core.Investigation;
using TheCounterspy.Core.People;
using TheCounterspy.Localization;
using TheCounterspy.Rendering;

namespace TheCounterspy.Scenes;

/// <summary>
/// The dossier: the clues on the left, one card per suspect on the right. Matching traits are
/// green and contradictions red, so the deduction is visible, not hidden in the code.
/// </summary>
public static class DossierPanel
{
    /// <summary>Width of the lines in the clue column.</summary>
    internal const float ClueWidth = 340f;

    /// <summary>Text size of the clues.</summary>
    internal const float ClueScale = 0.5f;

    /// <summary>Widest a trait may be on a card.</summary>
    internal const float TraitWidth = 142f;

    /// <summary>Text size of the traits.</summary>
    internal const float TraitScale = 0.4f;

    private const float CardWidth = 400f;
    private const float CardHeight = 134f;

    /// <summary>Draws the panel over the mission.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="time">Seconds, for animation.</param>
    /// <param name="closeKey">Name of the button that closes it.</param>
    public static void Draw(Renderer renderer, Localizer text, Mission mission, float time, string closeKey)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.FillRect(0f, 80f, 1280f, 640f, theme.Background);
        renderer.DrawText(font, text.Get("dossier.title"), new Vector2(30f, 92f), theme.Accent, TextAlign.Left, 0.9f);
        renderer.DrawText(font, text.Format("dossier.close", closeKey), new Vector2(1250f, 100f), theme.TextDim, TextAlign.Right, 0.5f);

        DrawClues(renderer, text, mission.Dossier);
        for (var i = 0; i < mission.Staff.Count; i++)
        {
            var corner = new Vector2(418f + i % 2 * (CardWidth + 20f), 136f + i / 2 * (CardHeight + 8f));
            DrawCard(renderer, text, mission, i, corner, time);
        }
    }

    private static void DrawClues(Renderer renderer, Localizer text, Dossier dossier)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.DrawText(font, text.Format("dossier.clues", dossier.Found.Count, dossier.TotalClues), new Vector2(30f, 142f), theme.Text, TextAlign.Left, 0.62f);
        var y = 176f;
        foreach (var trait in dossier.Found)
        {
            y = Paragraph(text.Get($"clue.{trait}"), y, theme.Text) + 8f;
        }

        if (dossier.Found.Count == 0)
        {
            y = Paragraph(text.Get("dossier.noClues"), y, theme.TextDim) + 8f;
        }

        if (dossier.PlantedClues > 0)
        {
            y = Paragraph(text.Get("dossier.planted"), y + 6f, theme.Bad) + 8f;
        }

        Paragraph(text.Get("dossier.help"), y + 6f, theme.TextDim);

        float Paragraph(string words, float top, Color color)
        {
            foreach (var line in Renderer.WrapLines(font, words, ClueWidth, ClueScale))
            {
                renderer.DrawText(font, line, new Vector2(30f, top), color, TextAlign.Left, ClueScale);
                top += font.LineSpacing * ClueScale;
            }

            return top;
        }
    }

    private static void DrawCard(Renderer renderer, Localizer text, Mission mission, int index, Vector2 corner, float time)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var status = mission.Dossier.StatusOf(index);
        var fade = status == SuspectStatus.Cleared ? 0.7f : 1f;
        renderer.FillRect(corner.X, corner.Y, CardWidth, CardHeight, theme.Panel * fade);
        var edge = status switch
        {
            SuspectStatus.Suspect => theme.Accent,
            SuspectStatus.Cleared => theme.TextDim,
            _ => theme.Line,
        };
        renderer.DrawRectOutline(new Rectangle((int)corner.X, (int)corner.Y, (int)CardWidth, (int)CardHeight), edge);

        var person = mission.Staff[index];
        renderer.DrawText(font, person.Name, corner + new Vector2(96f, 8f), theme.Text * fade, TextAlign.Left, 0.62f);
        renderer.DrawText(font, text.Get($"status.{status}"), corner + new Vector2(CardWidth - 12f, 12f), edge, TextAlign.Right, 0.46f);
        if (status == SuspectStatus.Unknown)
        {
            renderer.DrawTextCentered(font, "?", corner + new Vector2(48f, 66f), theme.TextDim, 1.8f);
            renderer.DrawText(font, text.Get("dossier.unknown"), corner + new Vector2(96f, 60f), theme.TextDim, TextAlign.Left, 0.46f);
            return;
        }

        PeopleArt.Draw(renderer, corner + new Vector2(46f, 122f), 1, PeopleArt.Employee(index, person.Traits), null, 1.5f);
        for (var i = 0; i < TraitCatalog.Kinds.Count; i++)
        {
            var kind = TraitCatalog.Kinds[i];
            var trait = person.Traits[kind];
            var evidence = mission.Dossier.Found.Where(found => TraitCatalog.KindOf(found) == kind).ToArray();
            var color = evidence.Length == 0 ? theme.Text : evidence.Contains(trait) ? theme.Good : theme.Bad;
            var place = corner + new Vector2(96f + i % 2 * 152f, 42f + i / 2 * 44f);
            renderer.DrawText(font, text.Get($"traitKind.{kind}"), place, theme.TextDim * fade, TextAlign.Left, 0.38f);
            renderer.DrawText(font, text.Get($"trait.{trait}"), place + new Vector2(0f, 15f), color * fade, TextAlign.Left, TraitScale);
        }

        PeopleArt.DrawHabit(renderer, corner + new Vector2(80f, 26f), person.Traits.Habit, time);
        if (status == SuspectStatus.Cleared)
        {
            renderer.DrawLine(corner + new Vector2(16f, 26f), corner + new Vector2(76f, 120f), 5f, theme.Bad * 0.8f);
        }
    }
}
