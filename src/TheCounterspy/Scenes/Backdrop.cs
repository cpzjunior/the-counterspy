using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core.People;
using TheCounterspy.Rendering;

namespace TheCounterspy.Scenes;

/// <summary>
/// Dim "attract mode" behind the menus: the city at night, a searchlight, and the agent
/// crossing the rooftops in a different disguise each time.
/// </summary>
public sealed class Backdrop
{
    private const float WalkSpeed = 70f;
    private const float Margin = 60f;

    private readonly int _width;
    private readonly int _height;
    private float _time;
    private float _x = 200f;
    private int _outfit;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;
    }

    /// <summary>Moves the decorative agent.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        _x += WalkSpeed * deltaSeconds;
        if (_x > _width + Margin)
        {
            _x = -Margin;
            _outfit = (_outfit + 1) % Enum.GetValues<Outfit>().Length;
        }
    }

    /// <summary>Draws the city and the agent.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var theme = renderer.Theme;
        var aim = -MathF.PI / 2f + MathF.Sin(_time * 0.3f) * 0.7f;
        var lamp = new Vector2(_width * 0.86f, _height - 40f);
        renderer.FillRotatedRect(lamp + new Vector2(MathF.Cos(aim), MathF.Sin(aim)) * 450f, new Vector2(900f, 70f), aim, theme.Accent * 0.05f);
        BuildingArt.DrawSkyline(renderer, theme.Panel * 0.6f, theme.Accent * 0.12f, _height - 26f, _time);
        renderer.FillRect(0f, _height - 26f, _width, 26f, theme.Panel);
        PeopleArt.Draw(renderer, new Vector2(_x, _height - 26f), 1, PeopleArt.Agent((Outfit)_outfit), _time * 9f);
    }
}
