using System;
using System.Linq;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.Investigation;
using TheCounterspy.Rendering;
using TheCounterspy.Settings;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>
/// Quick mission: any unlocked building with custom rules. The choices are remembered between
/// sessions. Quick missions earn no stars, so the campaign keeps its meaning.
/// </summary>
public sealed class QuickMissionScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private readonly IScene _back;
    private readonly Menu _menu;
    private readonly MenuItem[] _rows;
    private readonly string[] _helpKeys;

    /// <summary>Builds the quick mission menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickMissionScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickMission;
        var unlocked = ContractCatalog.All.Where(contract => services.Campaign.IsUnlocked(contract.Id)).Select(contract => contract.Id).ToArray();
        if (!unlocked.Contains(quick.Contract))
        {
            quick.Contract = ContractId.Startup;
        }

        _rows = new MenuItem[]
        {
            new ChoiceItem<ContractId>(() => Text.Get("quick.contract"), unlocked, () => quick.Contract, value => Change(() => quick.Contract = value), contract => Text.Get($"contract.{contract}")),
            new ChoiceItem<GuardLevel>(() => Text.Get("quick.guards"), Enum.GetValues<GuardLevel>(), () => quick.Guards, value => Change(() => quick.Guards = value), level => Text.Get($"guards.{level}")),
            new SliderItem(() => Text.Get("quick.suspects"), () => quick.Suspects, value => Change(() => quick.Suspects = value), 1, CaseFile.MinSuspects, CaseFile.MaxSuspects, value => value.ToString(Text.Culture)),
            new ChoiceItem<bool>(() => Text.Get("quick.planted"), OnOff, () => quick.PlantedClue, value => Change(() => quick.PlantedClue = value), on => Text.Get(on ? "options.on" : "options.off")),
            new ChoiceItem<bool>(() => Text.Get("quick.dark"), OnOff, () => quick.IsDark, value => Change(() => quick.IsDark = value), on => Text.Get(on ? "options.on" : "options.off")),
            new ButtonItem(() => Text.Get("quick.start"), Start),
            new ButtonItem(() => Text.Get("quick.back"), GoBack),
        };
        _helpKeys = new[] { "quick.contract.help", "quick.guards.help", "quick.suspects.help", "quick.planted.help", "quick.dark.help", "quick.start.help", "quick.back.help" };

        _menu = new Menu { Top = 130f, Width = 960f, RowHeight = 54f, TextScale = 0.85f, OnBack = GoBack };
        foreach (var row in _rows)
        {
            _menu.Add(row);
        }

        _menu.Select(_rows.Length - 2);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("quick.title"), 36f);
        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Text.Get(_helpKeys[_menu.SelectedIndex]), 640f, 580f, 1000f, renderer.Theme.TextDim, 0.68f);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
    }

    /// <summary>Applies a change and saves it, so the choices survive a restart.</summary>
    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start()
    {
        var quick = Services.Settings.QuickMission;
        var contract = ContractCatalog.Get(quick.Contract);
        Services.Scenes.Switch(new MissionScene(Services, new MissionSetup(contract.Id, quick.ToRules(contract), IsCampaign: false, GameServices.NewSeed(), this)));
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
