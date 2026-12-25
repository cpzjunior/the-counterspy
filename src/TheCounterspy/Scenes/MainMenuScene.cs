using Microsoft.Xna.Framework;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Rendering;
using TheCounterspy.UI;

namespace TheCounterspy.Scenes;

/// <summary>Title screen: campaign, quick mission, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 340f }
            .Add(new ButtonItem(() => Text.Get("menu.campaign"), () => Services.Scenes.Switch(new CampaignScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quickMission"), () => Services.Scenes.Switch(new QuickMissionScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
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

        renderer.DrawText(renderer.TitleFont, GameInfo.Title, new Vector2(640f, 120f), renderer.Theme.Text, TextAlign.Center);
        renderer.DrawText(renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 215f), renderer.Theme.Accent, TextAlign.Center);

        _menu.Draw(renderer);

        ScreenDrawing.DrawStar(renderer, new Vector2(40f, 40f), 14f, renderer.Theme.Accent);
        renderer.DrawText(renderer.UiFont, $"{Services.Campaign.TotalStars}/{ContractCatalog.MaxStars}", new Vector2(62f, 26f), renderer.Theme.Text, TextAlign.Left, 0.8f);

        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 695f), renderer.Theme.TextDim * 0.6f, TextAlign.Right, 0.55f);
    }
}
