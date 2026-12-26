using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Localization;
using TheCounterspy.Rendering;

namespace TheCounterspy.Scenes;

/// <summary>
/// The bar above the building: the objective, the disguise, the suspicion and why it rises,
/// the papers and the time. Everything the player needs at a glance, and nothing else.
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

    /// <summary>Text size of the noise reminder.</summary>
    internal const float NoiseScale = 0.42f;

    /// <summary>Widest the noise reminder may be.</summary>
    internal const float NoiseWidth = 175f;

    /// <summary>Text size of the noise button of touch screens.</summary>
    internal const float TouchNoiseScale = 0.46f;

    private const float OutfitLeft = 440f;
    private const float MeterLeft = 640f;
    private const float PapersLeft = 958f;

    /// <summary>Draws the bar.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="contract">What is being played.</param>
    /// <param name="time">Seconds, for blinking.</param>
    /// <param name="noiseKey">Name of the button that makes a noise, or null when it is on the screen.</param>
    public static void Draw(Renderer renderer, Localizer text, Mission mission, ContractId contract, float time, string? noiseKey)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.FillRect(0f, 0f, renderer.Width, BuildingLayout.HudHeight, theme.Panel);
        renderer.FillRect(0f, BuildingLayout.HudHeight - 3f, renderer.Width, 3f, theme.Line);

        renderer.DrawText(font, text.Get($"contract.{contract}"), new Vector2(18f, 10f), theme.TextDim, TextAlign.Left, SmallScale);
        var urgent = mission.Phase == MissionPhase.Leaving;
        var objectiveColor = !urgent ? theme.Text : time * 3f % 2f < 1.2f ? theme.Good : theme.Text;
        renderer.DrawText(font, Objective(text, mission), new Vector2(18f, 38f), objectiveColor, TextAlign.Left, ObjectiveScale);

        DrawOutfit(renderer, text, mission, time);
        DrawSuspicion(renderer, text, mission, time);
        DrawPapers(renderer, mission);

        // Dim while the agent waits to make another noise.
        var noiseColor = mission.NoiseCooldownLeft > 0f ? theme.Line : theme.Text;
        if (noiseKey is null)
        {
            renderer.DrawRectOutline(TouchLayout.Noise, noiseColor, 2);
            renderer.DrawTextCentered(font, text.Get("hud.noise.touch"), TouchLayout.Noise.Center.ToVector2(), noiseColor, TouchNoiseScale);
        }
        else
        {
            renderer.DrawText(font, text.Format("hud.noise", noiseKey), new Vector2(PapersLeft + 2f, 48f), noiseColor, TextAlign.Left, NoiseScale);
        }

        // Time: turns red once the par has passed, since the fast star is gone.
        var right = noiseKey is null ? 1206f : 1262f;
        var overPar = mission.ElapsedSeconds > mission.Rules.ParSeconds;
        renderer.DrawText(font, ScreenDrawing.Clock(mission.ElapsedSeconds), new Vector2(right, 10f), overPar ? theme.Bad : theme.Text, TextAlign.Right, 0.8f);
        renderer.DrawText(font, text.Format("hud.par", ScreenDrawing.Clock(mission.Rules.ParSeconds)), new Vector2(right, 46f), theme.TextDim, TextAlign.Right, 0.46f);
    }

    /// <summary>What the player should be doing now.</summary>
    /// <param name="text">Translations.</param>
    /// <param name="mission">The mission.</param>
    internal static string Objective(Localizer text, Mission mission) => mission switch
    {
        { Phase: MissionPhase.Stealing } => text.Format("objective.papers", mission.PapersTaken, mission.Rules.Papers),
        { IsAlarm: true } => text.Get("objective.vanish"),
        { Hunter: not null } => text.Get("objective.hunted"),
        { IsExitWatched: true } => text.Get("objective.watched"),
        _ => text.Get("objective.leave"),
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

    /// <summary>One sheet per paper; the stolen ones are lit.</summary>
    private static void DrawPapers(Renderer renderer, Mission mission)
    {
        var theme = renderer.Theme;
        for (var i = 0; i < mission.Rules.Papers; i++)
        {
            var x = PapersLeft + 4f + i * 27f;
            renderer.FillRect(x, 12f, 18f, 24f, i < mission.PapersTaken ? theme.Accent : theme.Line);
            for (var line = 0; line < 3; line++)
            {
                renderer.FillRect(x + 3f, 17f + line * 6f, line == 2 ? 7f : 12f, 2f, theme.Panel);
            }
        }
    }
}
