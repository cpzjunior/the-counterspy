using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Localization;
using TheCounterspy.Rendering;

namespace TheCounterspy.Scenes;

/// <summary>
/// The bar above the building: the objective, the disguise, the suspicion and why it rises,
/// the clues and the time. Everything the player needs at a glance, and nothing else.
/// </summary>
public static class MissionHud
{
    /// <summary>Widest the objective may be.</summary>
    internal const float ObjectiveWidth = 400f;

    /// <summary>Text size of the objective.</summary>
    internal const float ObjectiveScale = 0.56f;

    /// <summary>Widest the name of a disguise may be.</summary>
    internal const float OutfitWidth = 150f;

    /// <summary>Text size of the disguise and of the reason of the suspicion.</summary>
    internal const float SmallScale = 0.5f;

    /// <summary>Width of the suspicion meter, and the most its texts may take.</summary>
    internal const float MeterWidth = 290f;

    private const float OutfitLeft = 440f;
    private const float MeterLeft = 640f;
    private const float CluesLeft = 958f;

    /// <summary>Draws the bar.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="contract">What is being played.</param>
    /// <param name="time">Seconds, for blinking.</param>
    public static void Draw(Renderer renderer, Localizer text, Mission mission, ContractId contract, float time)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.FillRect(0f, 0f, renderer.Width, BuildingLayout.HudHeight, theme.Panel);
        renderer.FillRect(0f, BuildingLayout.HudHeight - 3f, renderer.Width, 3f, theme.Line);

        renderer.DrawText(font, text.Get($"contract.{contract}"), new Vector2(18f, 10f), theme.TextDim, TextAlign.Left, SmallScale);
        var urgent = mission.Phase is MissionPhase.Pursuit or MissionPhase.Leaving;
        var objectiveColor = !urgent ? theme.Text : time * 3f % 2f < 1.2f ? theme.Good : theme.Text;
        renderer.DrawText(font, Objective(text, mission), new Vector2(18f, 38f), objectiveColor, TextAlign.Left, ObjectiveScale);

        DrawOutfit(renderer, text, mission, time);
        DrawSuspicion(renderer, text, mission, time);
        DrawClues(renderer, mission);

        // Time: turns red once the par has passed, since the fast star is gone.
        var overPar = mission.ElapsedSeconds > mission.Rules.ParSeconds;
        renderer.DrawText(font, ScreenDrawing.Clock(mission.ElapsedSeconds), new Vector2(1262f, 10f), overPar ? theme.Bad : theme.Text, TextAlign.Right, 0.8f);
        renderer.DrawText(font, text.Format("hud.par", ScreenDrawing.Clock(mission.Rules.ParSeconds)), new Vector2(1262f, 46f), theme.TextDim, TextAlign.Right, 0.46f);
    }

    /// <summary>What the player should be doing now.</summary>
    /// <param name="text">Translations.</param>
    /// <param name="mission">The mission.</param>
    internal static string Objective(Localizer text, Mission mission) => mission.Phase switch
    {
        MissionPhase.Pursuit => text.Get("objective.pursuit"),
        MissionPhase.Leaving or MissionPhase.Over => text.Get("objective.leave"),
        _ when !mission.Dossier.HasAllClues => text.Format("objective.clues", mission.Dossier.Found.Count, mission.Dossier.TotalClues),
        _ => text.Get("objective.accuse"),
    };

    private static void DrawOutfit(Renderer renderer, Localizer text, Mission mission, float time)
    {
        var agent = mission.Agent;
        var theme = renderer.Theme;
        PeopleArt.Draw(renderer, new Vector2(OutfitLeft + 14f, 72f), 1, PeopleArt.Agent(agent.Outfit), null, 0.95f);
        renderer.DrawText(renderer.UiFont, text.Get($"outfit.{agent.Outfit}"), new Vector2(OutfitLeft + 38f, 14f), theme.Text, TextAlign.Left, SmallScale);
        if (agent.WantedLeft > 0f)
        {
            // Wanted: this outfit is burned until it is changed or forgotten.
            var color = time * 4f % 2f < 1.3f ? theme.Bad : theme.TextDim;
            renderer.DrawText(renderer.UiFont, text.Format("hud.wanted", (int)MathF.Ceiling(agent.WantedLeft)), new Vector2(OutfitLeft + 38f, 42f), color, TextAlign.Left, SmallScale);
            return;
        }

        var chip = OutfitLeft + 40f;
        foreach (var zone in Enum.GetValues<Core.Building.Zone>())
        {
            var allowed = Core.People.OutfitCatalog.Allows(agent.Outfit, zone);
            renderer.FillRect(chip, 46f, 24f, 12f, allowed ? BuildingPalettes.ZoneColor(zone) : theme.Line * 0.4f);
            chip += 28f;
        }
    }

    private static void DrawSuspicion(Renderer renderer, Localizer text, Mission mission, float time)
    {
        var theme = renderer.Theme;
        var level = mission.Suspicion / SuspicionRules.AlarmLevel;
        var color = level < 0.45f ? theme.Good : level < 0.75f ? theme.Accent : theme.Bad;
        var label = mission.IsAlarm
            ? text.Get("hud.alarm")
            : mission.OddThing != SuspicionReason.None ? text.Get($"odd.{mission.OddThing}") : text.Get("hud.suspicion");
        var labelColor = mission.IsAlarm ? (time * 5f % 2f < 1f ? theme.Bad : theme.Text) : mission.OddThing != SuspicionReason.None ? color : theme.TextDim;
        renderer.DrawText(renderer.UiFont, label, new Vector2(MeterLeft, 12f), labelColor, TextAlign.Left, SmallScale);
        renderer.FillRect(MeterLeft, 42f, MeterWidth, 18f, theme.Line * 0.5f);
        renderer.FillRect(MeterLeft, 42f, MeterWidth * Math.Clamp(level, 0f, 1f), 18f, color);

        // The mark where guards come over to have a look.
        renderer.FillRect(MeterLeft + MeterWidth * SuspicionRules.InvestigateLevel / SuspicionRules.AlarmLevel, 40f, 2f, 22f, theme.Text);
    }

    private static void DrawClues(Renderer renderer, Mission mission)
    {
        var theme = renderer.Theme;
        for (var i = 0; i < mission.Dossier.TotalClues; i++)
        {
            var center = new Vector2(CluesLeft + 12f + i * 27f, 25f);
            var color = i < mission.Dossier.Found.Count ? theme.Accent : theme.Line;
            renderer.DrawRing(center, 7f, 3f, color);
            renderer.DrawLine(center + new Vector2(5f, 5f), center + new Vector2(11f, 11f), 3.5f, color);
        }

        // One mark per accusation left, so guessing has a visible price.
        for (var i = 0; i < mission.Rules.MaxWrongAccusations; i++)
        {
            var center = new Vector2(CluesLeft + 12f + i * 27f, 55f);
            var spent = i >= mission.MistakesLeft;
            renderer.FillCircle(center, 7f, spent ? theme.Line * 0.5f : theme.Good);
            if (spent)
            {
                renderer.DrawLine(center + new Vector2(-6f, -6f), center + new Vector2(6f, 6f), 3f, theme.Bad);
                renderer.DrawLine(center + new Vector2(6f, -6f), center + new Vector2(-6f, 6f), 3f, theme.Bad);
            }
        }
    }
}
