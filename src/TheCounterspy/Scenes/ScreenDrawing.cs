using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Rendering;

namespace TheCounterspy.Scenes;

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawText(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, TextAlign.Center, 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f, float scale = 0.7f)
    {
        // The strip keeps the text readable while the agent of the backdrop walks behind it.
        // The list of controls is long in some languages, so it shrinks to fit the screen.
        scale = MathF.Min(scale, (renderer.Width - 40f) / renderer.MeasureWidth(renderer.UiFont, text));
        var width = renderer.MeasureWidth(renderer.UiFont, text, scale) + 24f;
        renderer.FillRect((renderer.Width - width) / 2f, y - 2f, width, renderer.UiFont.LineSpacing * scale + 4f, renderer.Theme.Background * 0.85f);
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.TextDim, TextAlign.Center, scale);
    }

    /// <summary>
    /// A five-pointed star made of five petals. The fonts only have Latin-1 characters, so the
    /// stars on screen are drawn, not typed.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the star.</param>
    /// <param name="radius">Distance from the center to a tip.</param>
    /// <param name="color">Fill color.</param>
    public static void DrawStar(Renderer renderer, Vector2 center, float radius, Color color)
    {
        for (var i = 0; i < 5; i++)
        {
            var angle = -MathF.PI / 2f + i * MathF.Tau / 5f;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            renderer.FillRotatedRect(center + direction * radius * 0.5f, new Vector2(radius, radius * 0.42f), angle, color);
        }

        renderer.FillCircle(center, radius * 0.42f, color);
    }

    /// <summary>A row of stars: earned ones in the accent color, the rest dim.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="left">Center of the first star.</param>
    /// <param name="earned">Stars earned.</param>
    /// <param name="total">Stars in the row.</param>
    /// <param name="radius">Size of each star.</param>
    /// <param name="spacing">Distance between star centers; 0 packs them close together.</param>
    public static void DrawStarRow(Renderer renderer, Vector2 left, int earned, int total, float radius, float spacing = 0f)
    {
        var step = spacing > 0f ? spacing : radius * 2.4f;
        for (var i = 0; i < total; i++)
        {
            var color = i < earned ? renderer.Theme.Accent : renderer.Theme.Line;
            DrawStar(renderer, left + new Vector2(i * step, 0f), radius, color);
        }
    }

    /// <summary>A time as minutes and seconds, such as "1:05" (rounded up, like a countdown).</summary>
    /// <param name="seconds">Time in seconds.</param>
    public static string Clock(float seconds)
    {
        var whole = (int)MathF.Ceiling(MathF.Max(0f, seconds));
        return $"{whole / 60}:{(whole % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture)}";
    }
}
