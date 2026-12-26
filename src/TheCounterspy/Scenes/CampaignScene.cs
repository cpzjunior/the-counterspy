using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Rendering;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>
/// The campaign: one row per contract with its stars, a panel describing the highlighted one,
/// and the reset option. Locked contracts show how many stars they need.
/// </summary>
public sealed class CampaignScene : Scene
{
    private const float MenuTop = 130f;
    private const float RowHeight = 56f;

    /// <summary>Width of a contract row.</summary>
    internal const float RowWidth = 640f;

    /// <summary>Text size of a contract row.</summary>
    internal const float RowTextScale = 0.8f;

    /// <summary>With a finger, the list and the panel leave both sides to the buttons.</summary>
    internal const float TouchRowWidth = 440f;

    /// <summary>Text size of a row of the narrow list.</summary>
    internal const float TouchRowTextScale = 0.68f;

    private const float ConfirmSeconds = 3f;

    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly bool _isNarrow;
    private float _resetConfirm;

    /// <summary>Builds the contract list.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public CampaignScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        _isNarrow = services.Input.UsingTouch;
        _menu = new Menu
        {
            CenterX = _isNarrow ? TouchLayout.RowsStart + TouchRowWidth / 2f : 400f,
            Top = MenuTop,
            Width = _isNarrow ? TouchRowWidth : RowWidth,
            RowHeight = RowHeight,
            TextScale = _isNarrow ? TouchRowTextScale : RowTextScale,
            OnBack = GoBack,
        };

        foreach (var contract in ContractCatalog.All)
        {
            var id = contract.Id;
            _menu.Add(new ButtonItem(
                () => ContractName(id),
                () => Open(id),
                () => _isNarrow ? " " : ContractStatus(id),
                () => Services.Campaign.IsUnlocked(id)));
        }

        _menu.Add(new ButtonItem(
            () => Text.Get(_resetConfirm > 0f ? "campaign.resetConfirm" : "campaign.reset"),
            Reset));
        _menu.Add(new ButtonItem(() => Text.Get("campaign.back"), GoBack));

        // Start on the first contract that still has stars to win, where the player most likely wants to go.
        var index = 0;
        for (var i = 0; i < ContractCatalog.All.Count; i++)
        {
            var contract = ContractCatalog.All[i];
            if (Services.Campaign.IsUnlocked(contract.Id))
            {
                index = i;
                if (Services.Campaign.RecordOf(contract.Id).Stars < MissionResult.MaxStars)
                {
                    break;
                }
            }
        }

        _menu.Select(index);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _resetConfirm = MathF.Max(0f, _resetConfirm - deltaSeconds);
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("campaign.title"), 36f);
        _menu.Draw(renderer);

        // Stars next to each contract row (drawn, because the fonts have no star character).
        for (var i = 0; i < ContractCatalog.All.Count; i++)
        {
            var contract = ContractCatalog.All[i];
            if (!Services.Campaign.IsUnlocked(contract.Id))
            {
                continue;
            }

            var y = MenuTop + i * RowHeight + (RowHeight - 8f) / 2f;
            var left = _isNarrow ? TouchLayout.RowsStart + TouchRowWidth - 62f : 746f;
            ScreenDrawing.DrawStarRow(renderer, new Vector2(left, y), Services.Campaign.RecordOf(contract.Id).Stars, MissionResult.MaxStars, _isNarrow ? 9f : 11f);
        }

        DrawPanel(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>The right-hand panel: what the highlighted contract is about, and its records.</summary>
    private void DrawPanel(Renderer renderer)
    {
        var theme = renderer.Theme;
        var panel = _isNarrow ? new Rectangle(664, 130, 406, 480) : new Rectangle(830, 130, 420, 480);
        renderer.FillRect(panel, theme.Panel * 0.85f);
        renderer.DrawRectOutline(panel, theme.Line, 2);

        var font = renderer.UiFont;
        var centerX = panel.Center.X;
        ScreenDrawing.DrawStar(renderer, new Vector2(centerX - 60f, 168f), 16f, theme.Accent);
        renderer.DrawText(font, $"{Services.Campaign.TotalStars}/{ContractCatalog.MaxStars}", new Vector2(centerX - 36f, 152f), theme.Text, TextAlign.Left, 0.9f);

        var index = _menu.SelectedIndex;
        if (index >= ContractCatalog.All.Count)
        {
            renderer.DrawWrapped(font, Text.Get(index == ContractCatalog.All.Count ? "campaign.reset.help" : "campaign.help"), centerX, 230f, 380f, theme.TextDim, 0.7f);
            return;
        }

        var contract = ContractCatalog.All[index];
        renderer.DrawText(font, ContractName(contract.Id), new Vector2(centerX, 220f), theme.Accent, TextAlign.Center, 0.9f);
        if (!Services.Campaign.IsUnlocked(contract.Id))
        {
            var text = Text.Format(StarsKey("campaign.locked.help", contract.StarsToUnlock), contract.StarsToUnlock);
            renderer.DrawWrapped(font, text, centerX, 280f, 380f, theme.TextDim, 0.7f);
            return;
        }

        var height = renderer.DrawWrapped(font, Text.Get($"contract.{contract.Id}.description"), centerX, 270f, 380f, theme.Text, 0.68f);
        var record = Services.Campaign.RecordOf(contract.Id);
        var y = 290f + height;
        renderer.DrawText(font, Text.Format("campaign.case", contract.Rules.Papers, contract.Rules.Guards), new Vector2(centerX, y), theme.TextDim, TextAlign.Center, 0.6f);
        renderer.DrawText(font, Text.Format("campaign.par", ScreenDrawing.Clock(contract.Rules.ParSeconds)), new Vector2(centerX, y + 30f), theme.TextDim, TextAlign.Center, 0.6f);
        if (record.Attempts > 0)
        {
            var best = record.BestSeconds > 0f ? ScreenDrawing.Clock(record.BestSeconds) : "-";
            renderer.DrawText(font, Text.Format("campaign.bestTime", best), new Vector2(centerX, y + 70f), theme.Text, TextAlign.Center, 0.62f);
        }
    }

    /// <summary>Name of a contract. Locked contracts show theirs too, so the player knows what comes next.</summary>
    private string ContractName(ContractId id) => Text.Get($"contract.{id}");

    /// <summary>Right-hand text of a contract row: the stars it needs, if locked.</summary>
    private string? ContractStatus(ContractId id)
    {
        var needed = ContractCatalog.Get(id).StarsToUnlock;
        return Services.Campaign.IsUnlocked(id) ? null : Text.Format(StarsKey("campaign.needs", needed), needed);
    }

    /// <summary>
    /// Key of a text with a number of stars. "1 star" is a text of its own (<c>.one</c>): all
    /// five languages change the noun, and some change the rest of the sentence too.
    /// </summary>
    /// <param name="key">Key of the plural text.</param>
    /// <param name="stars">How many stars.</param>
    internal static string StarsKey(string key, int stars) => stars == 1 ? key + ".one" : key;

    /// <summary>Opens a contract: its briefing first, then the mission.</summary>
    private void Open(ContractId id) => Services.Scenes.Switch(new BriefingScene(Services, id, this));

    /// <summary>First press asks for confirmation; the second, within a few seconds, erases the campaign.</summary>
    private void Reset()
    {
        if (_resetConfirm <= 0f)
        {
            _resetConfirm = ConfirmSeconds;
            return;
        }

        _resetConfirm = 0f;
        Services.ResetCampaign();
        Services.Scenes.Switch(new CampaignScene(Services, _back));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
