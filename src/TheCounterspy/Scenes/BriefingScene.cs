using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.People;
using TheCounterspy.Rendering;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>
/// The page before a contract: who is hiring, what is new in this building and which disguises
/// hang there. The text appears letter by letter; any key shows it all at once.
/// </summary>
public sealed class BriefingScene : Scene
{
    /// <summary>Width of the lines in the help panel.</summary>
    internal const float HelpWidth = 1000f;

    /// <summary>Text size of the help.</summary>
    internal const float HelpScale = 0.6f;

    /// <summary>Text size of the goal line under the help.</summary>
    internal const float GoalScale = 0.54f;

    /// <summary>Lowest the help panel may reach: the disguises start right below.</summary>
    internal const float PanelBottomLimit = 436f;

    private const float LettersPerSecond = 70f;
    private const float PanelTop = 296f;
    private const float PanelPadding = 10f;

    private readonly ContractId _contract;
    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly string _storyKey;
    private readonly Outfit[] _outfits;
    private float _letters;

    /// <summary>Prepares the page.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="contract">Contract about to be played.</param>
    /// <param name="back">Scene to go back to.</param>
    public BriefingScene(GameServices services, ContractId contract, IScene back)
        : base(services)
    {
        _contract = contract;
        _back = back;
        _storyKey = $"briefing.{contract}";
        _outfits = ContractCatalog.Get(contract).CreateMap().SpotsOf(SpotKind.Rack).Select(rack => rack.Outfit).Distinct().Order().ToArray();
        _menu = new Menu { Top = 578f, RowHeight = 42f, TextScale = 0.9f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("briefing.start"), Start))
            .Add(new ButtonItem(() => Text.Get("briefing.back"), GoBack));

        // Read before: no need to wait for the typewriter again.
        if (Services.Campaign.SeenBriefings.Contains(contract))
        {
            _letters = float.MaxValue;
        }
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        var length = Text.Get(_storyKey).Length;
        if (_letters < length)
        {
            _letters += deltaSeconds * LettersPerSecond;
            if (Input.Confirm || Input.LeftClicked)
            {
                // The first press finishes the text; the next ones go to the menu.
                _letters = length;
            }

            return;
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.DrawText(font, Text.Format("briefing.number", (int)_contract + 1), new Vector2(640f, 28f), theme.TextDim, TextAlign.Center, 0.75f);
        ScreenDrawing.DrawTitle(renderer, Text.Get($"contract.{_contract}"), 60f);

        var story = Text.Get(_storyKey);
        var shown = story[..(int)Math.Clamp(_letters, 0f, story.Length)];
        renderer.DrawWrapped(font, shown, 640f, 142f, 1040f, theme.Text, 0.72f);
        if (_letters < story.Length)
        {
            return;
        }

        var help = Text.Get($"contract.{_contract}.help");
        var rules = ContractCatalog.Get(_contract).Rules;
        var goal = Text.Format("briefing.goal", rules.Papers, ScreenDrawing.Clock(rules.ParSeconds));

        // Languages need different numbers of lines, so the goal follows the help and the panel
        // is as tall as both.
        var helpLines = Renderer.WrapLines(font, help, HelpWidth, HelpScale).Count;
        var goalLines = Renderer.WrapLines(font, goal, HelpWidth, GoalScale).Count;
        var bottom = PanelBottom(helpLines, goalLines, font.LineSpacing);
        renderer.FillRect(120f, PanelTop, 1040f, bottom - PanelTop, theme.Panel * 0.9f);
        var helpHeight = renderer.DrawWrapped(font, help, 640f, PanelTop + PanelPadding, HelpWidth, theme.Accent, HelpScale);
        renderer.DrawWrapped(font, goal, 640f, PanelTop + PanelPadding + helpHeight, HelpWidth, theme.TextDim, GoalScale);
        DrawDisguises(renderer);
        _menu.Draw(renderer);
        if (Input.UsingTouch)
        {
            // Two lines between the buttons, which are low on this screen.
            renderer.DrawWrapped(font, Text.Get("controls.touch"), 640f, 668f, TouchLayout.MenuRoom - 20f, theme.TextDim, 0.5f);
            return;
        }

        ScreenDrawing.DrawFooter(renderer, Text.Get(Input.PrefersGamePad ? "controls.gamepad" : "controls.keyboard"), 668f, 0.52f);
    }

    /// <summary>Bottom edge of the help panel for a number of text lines (the tests check every language).</summary>
    /// <param name="helpLines">Lines of the help.</param>
    /// <param name="goalLines">Lines of the goal.</param>
    /// <param name="lineSpacing">Height of a line at scale 1.</param>
    internal static float PanelBottom(int helpLines, int goalLines, float lineSpacing) =>
        PanelTop + PanelPadding * 2f + (helpLines * HelpScale + goalLines * GoalScale) * lineSpacing;

    /// <summary>The disguises of the building, each with the zones it opens.</summary>
    private void DrawDisguises(Renderer renderer)
    {
        // With a finger, the buttons of the menu stand at both ends.
        var columnWidth = Input.UsingTouch ? MathF.Min(290f, TouchLayout.MenuRoom / Math.Max(1, _outfits.Length)) : 290f;
        var left = 640f - columnWidth * _outfits.Length / 2f;
        for (var i = 0; i < _outfits.Length; i++)
        {
            var x = left + i * columnWidth;
            var outfit = _outfits[i];
            PeopleArt.Draw(renderer, new Vector2(x + 28f, 552f), 1, PeopleArt.Agent(outfit), null, 1.35f);
            renderer.DrawText(renderer.UiFont, Text.Get($"outfit.{outfit}"), new Vector2(x + 60f, 446f), renderer.Theme.Text, TextAlign.Left, 0.52f);
            var line = 468f;
            foreach (var words in Renderer.WrapLines(renderer.UiFont, Text.Get($"outfit.{outfit}.help"), columnWidth - 70f, 0.42f))
            {
                renderer.DrawText(renderer.UiFont, words, new Vector2(x + 60f, line), renderer.Theme.TextDim, TextAlign.Left, 0.42f);
                line += 16f;
            }

            var chip = x + 60f;
            foreach (var zone in OutfitCatalog.Get(outfit).Clearance.Order())
            {
                renderer.FillRect(chip, 543f, 26f, 9f, BuildingPalettes.ZoneColor(zone));
                chip += 30f;
            }
        }
    }

    private void Start()
    {
        if (!Services.Campaign.SeenBriefings.Contains(_contract))
        {
            Services.Campaign.SeenBriefings.Add(_contract);
            Services.SaveCampaign();
        }

        Services.Scenes.Switch(new MissionScene(Services, new MissionSetup(_contract, ContractCatalog.Get(_contract).Rules, IsCampaign: true, GameServices.NewSeed(), _back)));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
