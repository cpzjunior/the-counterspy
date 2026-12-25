using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TheCounterspy.Audio;
using TheCounterspy.Core;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Rendering;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>
/// After a mission: what happened, the numbers, the stars (revealed one by one) and what was
/// unlocked. The progress is recorded and saved when the screen opens.
/// </summary>
public sealed class ResultScene : Scene
{
    /// <summary>Distance between the stars, wide enough for the longest label under them.</summary>
    internal const float StarSpacing = 230f;

    /// <summary>Text size of the labels under the stars.</summary>
    internal const float StarLabelScale = 0.48f;

    private const float StarInterval = 0.45f;

    private readonly MissionSetup _setup;
    private readonly MissionResult _result;
    private readonly Menu _menu;
    private readonly CampaignUpdate? _update;
    private float _time;
    private int _starsShown;

    /// <summary>Records the result and builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="result">How it ended.</param>
    public ResultScene(GameServices services, MissionSetup setup, MissionResult result)
        : base(services)
    {
        _setup = setup;
        _result = result;
        if (setup.IsCampaign)
        {
            _update = Services.Campaign.Record(setup.Contract, result);
            Services.SaveCampaign();
        }

        _menu = new Menu { Top = 500f, RowHeight = 48f, TextScale = 0.85f, OnBack = GoBack };
        if (NextContract() is { } next)
        {
            _menu.Add(new ButtonItem(() => Text.Format("result.next", Text.Get($"contract.{next}")), () => Services.Scenes.Switch(new BriefingScene(Services, next, setup.ReturnTo))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.retry"), Retry))
            .Add(new ButtonItem(() => Text.Get("result.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);

        var due = Math.Min(_result.Stars, (int)((_time - 0.4f) / StarInterval) + 1);
        if (_time > 0.4f && due > _starsShown)
        {
            _starsShown = due;
            Services.Audio.Play(SoundCue.Star, pitch: 0.15f * _starsShown);
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var font = renderer.UiFont;

        renderer.DrawText(renderer.TitleFont, Text.Get($"end.{_result.Cause}"), new Vector2(640f, 30f), _result.IsCompleted ? theme.Good : theme.Bad, TextAlign.Center, 0.75f);
        var reason = _result.IsCompleted ? $"epilogue.{_setup.Contract}" : $"end.{_result.Cause}.help";
        renderer.DrawWrapped(font, Text.Get(reason), 640f, 112f, 1060f, theme.Text, 0.66f);
        DrawStars(renderer);

        var y = 326f;
        foreach (var line in new[]
        {
            Text.Format("result.time", ScreenDrawing.Clock(_result.Seconds), ScreenDrawing.Clock(_result.ParSeconds)),
            Text.Format("result.clues", _result.CluesFound, _result.TotalClues),
            Text.Format("result.alarms", _result.Alarms, _result.WrongAccusations),
        })
        {
            renderer.DrawText(font, line, new Vector2(640f, y), theme.Text, TextAlign.Center, 0.7f);
            y += 32f;
        }

        DrawNews(renderer);
        _menu.Draw(renderer);
    }

    /// <summary>The three stars with what each one asks for.</summary>
    private void DrawStars(Renderer renderer)
    {
        // Each star keeps its meaning: missing the second one leaves a hole in the middle.
        var stars = new (string Key, bool Earned)[] { ("result.star.done", _result.CompletedStar), ("result.star.ghost", _result.GhostStar), ("result.star.fast", _result.FastStar) };
        var shown = 0;
        for (var i = 0; i < stars.Length; i++)
        {
            var isLit = stars[i].Earned && shown++ < _starsShown;
            var center = new Vector2(640f + (i - 1) * StarSpacing, 236f);
            ScreenDrawing.DrawStar(renderer, center, 22f, isLit ? renderer.Theme.Accent : renderer.Theme.Line);
            renderer.DrawText(renderer.UiFont, Text.Get(stars[i].Key), center + new Vector2(0f, 30f), isLit ? renderer.Theme.Accent : renderer.Theme.TextDim, TextAlign.Center, StarLabelScale);
        }
    }

    /// <summary>New best time and unlocked contracts, if any.</summary>
    private void DrawNews(Renderer renderer)
    {
        if (_update is null)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("result.quickNote"), new Vector2(640f, 440f), renderer.Theme.TextDim, TextAlign.Center, 0.55f);
            return;
        }

        var news = new List<string>();
        if (_update.NewBestTime)
        {
            news.Add(Text.Get("result.newBest"));
        }

        news.AddRange(_update.Unlocked.Select(contract => Text.Format("result.unlocked", Text.Get($"contract.{contract}"))));
        if (news.Count > 0 && _time * 2f % 2f < 1.6f)
        {
            renderer.DrawText(renderer.UiFont, string.Join("  ·  ", news), new Vector2(640f, 440f), renderer.Theme.Accent, TextAlign.Center, 0.62f);
        }
    }

    /// <summary>The next contract, if this one was fulfilled and the next one is open.</summary>
    private ContractId? NextContract()
    {
        if (!_setup.IsCampaign || !_result.IsCompleted || ContractCatalog.Next(_setup.Contract) is not { } next)
        {
            return null;
        }

        return Services.Campaign.IsUnlocked(next) ? next : null;
    }

    private void Retry() => Services.Scenes.Switch(new MissionScene(Services, _setup with { Seed = GameServices.NewSeed() }));

    private void GoBack() => Services.Scenes.Switch(_setup.ReturnTo);
}
