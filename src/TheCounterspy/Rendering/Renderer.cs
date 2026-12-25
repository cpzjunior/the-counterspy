using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace TheCounterspy.Rendering;

/// <summary>Horizontal alignment of text relative to the given position.</summary>
public enum TextAlign
{
    /// <summary>The position is the left edge of the text.</summary>
    Left,

    /// <summary>The position is the center of the text.</summary>
    Center,

    /// <summary>The position is the right edge of the text.</summary>
    Right,
}

/// <summary>A soft circle of light in the dark.</summary>
/// <param name="Center">Center, on the virtual screen.</param>
/// <param name="Radius">Radius where the light ends.</param>
public readonly record struct LightSpot(Vector2 Center, float Radius);

/// <summary>
/// Draws primitives and text on a fixed 1280x720 virtual screen, then scales it to the
/// window with letterboxing (black bars). Scenes never deal with the real window size.
/// </summary>
/// <remarks>
/// Each frame: <see cref="BeginFrame"/> → scenes draw → <see cref="EndFrame"/>.
/// Internally everything is drawn into a <see cref="RenderTarget2D"/> (an off-screen image)
/// that is finally stretched onto the window.
/// </remarks>
public sealed class Renderer : IDisposable
{
    private const int CircleTextureSize = 64;
    private const int LightTextureSize = 128;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly RenderTarget2D _target;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circle;
    private readonly Texture2D _light;

    /// <summary>Off-screen image where the darkness is built before it covers the building.</summary>
    private readonly RenderTarget2D _shade;

    /// <summary>Draws colored triangles, which SpriteBatch cannot do (the flashlight beams).</summary>
    private readonly BasicEffect _triangles;

    /// <summary>Makes what is already drawn more transparent: how light "erases" the darkness.</summary>
    private static readonly BlendState Erase = new()
    {
        ColorSourceBlend = Blend.Zero,
        AlphaSourceBlend = Blend.Zero,
        ColorDestinationBlend = Blend.InverseSourceAlpha,
        AlphaDestinationBlend = Blend.InverseSourceAlpha,
    };

    /// <summary>Color of flashlight light on the floor (faint, so the tiles stay readable).</summary>
    private static readonly Color BeamTint = new(70, 58, 26);

    private VertexPositionColor[] _beamVertices = Array.Empty<VertexPositionColor>();
    private Rectangle _destination;

    /// <summary>Creates the renderer and loads the fonts.</summary>
    /// <param name="device">MonoGame graphics device.</param>
    /// <param name="content">Content manager used to load the compiled fonts.</param>
    /// <param name="virtualWidth">Width of the virtual screen.</param>
    /// <param name="virtualHeight">Height of the virtual screen.</param>
    /// <param name="theme">Initial colors.</param>
    public Renderer(GraphicsDevice device, ContentManager content, int virtualWidth, int virtualHeight, Theme theme)
    {
        _device = device;
        Width = virtualWidth;
        Height = virtualHeight;
        Theme = theme;

        _batch = new SpriteBatch(device);

        // Drawing the darkness leaves this image for a moment and comes back in the middle of a
        // frame, so what was already drawn on it must survive.
        _target = new RenderTarget2D(device, virtualWidth, virtualHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _shade = new RenderTarget2D(device, virtualWidth, virtualHeight);
        _triangles = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            Projection = Matrix.CreateOrthographicOffCenter(0f, virtualWidth, virtualHeight, 0f, 0f, 1f),
        };

        // A 1x1 white texture can be stretched and tinted into any rectangle.
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _circle = CreateCircleTexture(device, CircleTextureSize);
        _light = CreateLightTexture(device, LightTextureSize);

        TitleFont = content.Load<SpriteFont>("Fonts/Title");
        UiFont = content.Load<SpriteFont>("Fonts/Ui");
        ScoreFont = content.Load<SpriteFont>("Fonts/Score");

        UpdateDestination();
    }

    /// <summary>Virtual screen width.</summary>
    public int Width { get; }

    /// <summary>Virtual screen height.</summary>
    public int Height { get; }

    /// <summary>Center of the virtual screen.</summary>
    public Vector2 Center => new(Width / 2f, Height / 2f);

    /// <summary>Current colors; changed by the Options screen.</summary>
    public Theme Theme { get; set; }

    /// <summary>Big bold font for titles.</summary>
    public SpriteFont TitleFont { get; }

    /// <summary>Regular font for menus and labels.</summary>
    public SpriteFont UiFont { get; }

    /// <summary>Huge font for big numbers (countdown, score).</summary>
    public SpriteFont ScoreFont { get; }

    /// <summary>Starts drawing a frame on the virtual screen.</summary>
    public void BeginFrame()
    {
        _device.SetRenderTarget(_target);
        _device.Clear(Theme.Background);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
    }

    /// <summary>Finishes the frame and copies the virtual screen to the window.</summary>
    public void EndFrame()
    {
        _batch.End();

        _device.SetRenderTarget(null);
        _device.Clear(Color.Black);
        UpdateDestination();

        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        _batch.Draw(_target, _destination, Color.White);
        _batch.End();
    }

    /// <summary>
    /// Copies the last finished frame of the virtual screen into <paramref name="destination"/>,
    /// one <see cref="Color"/> per pixel, top row first. Call it after <see cref="EndFrame"/>.
    /// </summary>
    /// <param name="destination">Buffer of exactly <see cref="Width"/> x <see cref="Height"/> pixels.</param>
    /// <remarks>
    /// Reading from the GPU makes the CPU wait for it to finish the frame, so this costs a few
    /// milliseconds. Fine for captures, too slow to call every frame without a reason.
    /// </remarks>
    public void CopyFrame(Color[] destination) => _target.GetData(destination);

    /// <summary>Saves the last finished frame of the virtual screen as PNG. Call it after <see cref="EndFrame"/>.</summary>
    /// <param name="stream">Where the PNG bytes are written.</param>
    public void SaveFramePng(Stream stream) => _target.SaveAsPng(stream, Width, Height);

    /// <summary>
    /// Draws a red dot in the top-left corner of the window to show that a video is being
    /// recorded. It goes straight to the window, after <see cref="EndFrame"/>, so it never
    /// appears in the recorded frames.
    /// </summary>
    /// <param name="visible">False on the "off" half of the blink.</param>
    public void DrawRecordingIndicator(bool visible)
    {
        if (!visible)
        {
            return;
        }

        // Scales with the window, like the game image, but never shrinks below a readable size.
        var radius = MathF.Max(6f, 10f * _destination.Height / Height);
        var center = new Vector2(_destination.X + radius * 2f, _destination.Y + radius * 2f);

        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        FillCircle(center, radius, new Color(220, 40, 40));
        _batch.End();
    }

    /// <summary>
    /// Draws a short message at the bottom of the window, such as "Screenshot saved". Like the
    /// recording dot, it goes straight to the window after <see cref="EndFrame"/>, so captures
    /// never contain it.
    /// </summary>
    /// <param name="text">Message to show.</param>
    /// <param name="opacity">From 0 (invisible) to 1, used to fade the message out.</param>
    public void DrawToast(string text, float opacity)
    {
        // Same scale as the game image, so the message keeps its size relative to the game.
        var scale = _destination.Height / (float)Height;
        if (opacity <= 0f || text.Length == 0 || scale <= 0f)
        {
            return;
        }

        var textScale = scale;
        var textWidth = UiFont.MeasureString(text).X * textScale;
        var maxWidth = _destination.Width * 0.9f;
        if (textWidth > maxWidth)
        {
            // Long file names shrink instead of spilling out of small windows.
            textScale *= maxWidth / textWidth;
            textWidth = maxWidth;
        }

        var padding = 12f * scale;
        var boxWidth = textWidth + padding * 2f;
        var boxHeight = UiFont.LineSpacing * textScale + padding * 2f;
        var x = _destination.X + (_destination.Width - boxWidth) / 2f;
        var y = _destination.Bottom - boxHeight - 24f * scale;

        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        FillRect(x, y, boxWidth, boxHeight, Theme.Panel * (0.9f * opacity));
        DrawText(UiFont, text, new Vector2(x + padding, y + padding), Theme.Text * opacity, TextAlign.Left, textScale);
        _batch.End();
    }

    /// <summary>Converts a window position (e.g. the mouse) to virtual-screen coordinates.</summary>
    /// <param name="screen">Position in window pixels.</param>
    public Vector2 ScreenToVirtual(Point screen)
    {
        if (_destination.Width == 0 || _destination.Height == 0)
        {
            return Vector2.Zero;
        }

        return new Vector2(
            (screen.X - _destination.X) * Width / (float)_destination.Width,
            (screen.Y - _destination.Y) * Height / (float)_destination.Height);
    }

    /// <summary>Fills a rectangle given by position and size.</summary>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">Fill color.</param>
    public void FillRect(float x, float y, float width, float height, Color color) =>
        _batch.Draw(_pixel, new Vector2(x, y), null, color, 0f, Vector2.Zero, new Vector2(width, height), SpriteEffects.None, 0f);

    /// <summary>Fills a rectangle.</summary>
    /// <param name="rectangle">Area to fill.</param>
    /// <param name="color">Fill color.</param>
    public void FillRect(Rectangle rectangle, Color color) =>
        _batch.Draw(_pixel, rectangle, color);

    /// <summary>Draws the outline of a rectangle.</summary>
    /// <param name="rectangle">Area to outline.</param>
    /// <param name="color">Line color.</param>
    /// <param name="thickness">Line thickness.</param>
    public void DrawRectOutline(Rectangle rectangle, Color color, int thickness = 2)
    {
        FillRect(rectangle.X, rectangle.Y, rectangle.Width, thickness, color);
        FillRect(rectangle.X, rectangle.Bottom - thickness, rectangle.Width, thickness, color);
        FillRect(rectangle.X, rectangle.Y, thickness, rectangle.Height, color);
        FillRect(rectangle.Right - thickness, rectangle.Y, thickness, rectangle.Height, color);
    }

    /// <summary>Fills a circle.</summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="color">Fill color.</param>
    public void FillCircle(Vector2 center, float radius, Color color)
    {
        var scale = radius * 2f / CircleTextureSize;
        var origin = new Vector2(CircleTextureSize / 2f);
        _batch.Draw(_circle, center, null, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws a straight line as a thin rotated rectangle.</summary>
    /// <param name="from">Start point.</param>
    /// <param name="to">End point.</param>
    /// <param name="thickness">Line width.</param>
    /// <param name="color">Line color.</param>
    public void DrawLine(Vector2 from, Vector2 to, float thickness, Color color)
    {
        var delta = to - from;
        var length = delta.Length();
        if (length <= 0f)
        {
            return;
        }

        var angle = MathF.Atan2(delta.Y, delta.X);
        _batch.Draw(_pixel, from, null, color, angle, new Vector2(0f, 0.5f), new Vector2(length, thickness), SpriteEffects.None, 0f);
    }

    /// <summary>Fills a rectangle rotated around its center (cars, hat brims, stripes).</summary>
    /// <param name="center">Center of the rectangle.</param>
    /// <param name="size">Width (along the rotation) and height.</param>
    /// <param name="rotation">Rotation in radians.</param>
    /// <param name="color">Fill color.</param>
    public void FillRotatedRect(Vector2 center, Vector2 size, float rotation, Color color) =>
        _batch.Draw(_pixel, center, null, color, rotation, new Vector2(0.5f, 0.5f), size, SpriteEffects.None, 0f);

    /// <summary>Draws the outline of a circle with short straight lines.</summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="thickness">Line width.</param>
    /// <param name="color">Line color.</param>
    public void DrawRing(Vector2 center, float radius, float thickness, Color color)
    {
        const int pieces = 28;
        var previous = center + new Vector2(radius, 0f);
        for (var i = 1; i <= pieces; i++)
        {
            var angle = i * MathF.Tau / pieces;
            var next = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            DrawLine(previous, next, thickness, color);
            previous = next;
        }
    }

    /// <summary>
    /// Darkens an area except where there is light. Used in dark buildings, where the agent sees
    /// little and the flashlights give the guards away.
    /// </summary>
    /// <remarks>
    /// Several lights cannot be drawn as "dark images with a hole": where two of them overlap,
    /// one would darken the hole of the other. So the darkness is built apart: fill an image
    /// with black, erase it wherever light falls, and only then lay it over the building.
    /// </remarks>
    /// <param name="area">Area to darken (the building).</param>
    /// <param name="darkness">0 (no effect) to 1 (black outside the light).</param>
    /// <param name="spots">Soft circles of light.</param>
    /// <param name="beams">Flashlight beams: triangles from <see cref="AddBeam"/>.</param>
    public void DrawDarkness(Rectangle area, float darkness, IReadOnlyList<LightSpot> spots, List<VertexPositionColor> beams)
    {
        _batch.End();
        _device.SetRenderTarget(_shade);
        _device.Clear(Color.Black * darkness);

        _batch.Begin(SpriteSortMode.Deferred, Erase, SamplerState.LinearClamp);
        foreach (var spot in spots)
        {
            var origin = new Vector2(LightTextureSize / 2f);
            _batch.Draw(_light, spot.Center, null, Color.White, 0f, origin, spot.Radius * 2f / LightTextureSize, SpriteEffects.None, 0f);
        }

        _batch.End();
        DrawTriangles(beams, Color.White, Erase);

        _device.SetRenderTarget(_target);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _batch.Draw(_shade, area, area, Color.White);
        _batch.End();

        // A touch of warm color on top makes the beam look like a flashlight, not a window.
        DrawTriangles(beams, BeamTint, BlendState.Additive);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
    }

    /// <summary>Adds the triangles of a flashlight beam to a list for <see cref="DrawDarkness"/>.</summary>
    /// <param name="beams">Where the triangles are added.</param>
    /// <param name="origin">Where the flashlight is, on the virtual screen.</param>
    /// <param name="ends">End of each ray, from one side of the beam to the other.</param>
    /// <param name="strengths">Light left at each end, from 0 to 1.</param>
    public static void AddBeam(List<VertexPositionColor> beams, Vector2 origin, ReadOnlySpan<Vector2> ends, ReadOnlySpan<float> strengths)
    {
        // One thin triangle between each pair of rays; the graphics card blends the colors of
        // the corners, which gives a smooth fade for free.
        for (var i = 1; i < ends.Length; i++)
        {
            beams.Add(new VertexPositionColor(new Vector3(origin, 0f), Color.White));
            beams.Add(new VertexPositionColor(new Vector3(ends[i - 1], 0f), Color.White * strengths[i - 1]));
            beams.Add(new VertexPositionColor(new Vector3(ends[i], 0f), Color.White * strengths[i]));
        }
    }

    /// <summary>Draws see-through triangles over the picture (what guards and cameras can see).</summary>
    /// <param name="cones">Triangles from <see cref="AddBeam"/>.</param>
    /// <param name="tint">Color; its brightness is how strong the cones look.</param>
    public void DrawCones(List<VertexPositionColor> cones, Color tint)
    {
        // SpriteBatch only draws rectangles, so it steps aside for a moment.
        _batch.End();
        DrawTriangles(cones, tint, BlendState.Additive);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
    }

    /// <summary>Draws triangles straight to the current target. The sprite batch must be closed.</summary>
    private void DrawTriangles(List<VertexPositionColor> triangles, Color tint, BlendState blend)
    {
        if (triangles.Count == 0)
        {
            return;
        }

        if (_beamVertices.Length < triangles.Count)
        {
            _beamVertices = new VertexPositionColor[triangles.Count];
        }

        triangles.CopyTo(_beamVertices);
        _device.BlendState = blend;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _triangles.DiffuseColor = tint.ToVector3();
        foreach (var pass in _triangles.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _beamVertices, 0, triangles.Count / 3);
        }
    }

    /// <summary>
    /// Draws text split into lines no wider than <paramref name="maxWidth"/>, centered on
    /// <paramref name="centerX"/>. Translations have different lengths, so long texts
    /// (story texts, help lines) must wrap instead of overflowing.
    /// </summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw; words are separated by spaces.</param>
    /// <param name="centerX">Horizontal center of every line.</param>
    /// <param name="top">Top of the first line.</param>
    /// <param name="maxWidth">Widest a line may be.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    /// <returns>Total height of the drawn block.</returns>
    public float DrawWrapped(SpriteFont font, string text, float centerX, float top, float maxWidth, Color color, float scale = 1f)
    {
        var lineHeight = font.LineSpacing * scale;
        var y = top;
        foreach (var line in WrapLines(font, text, maxWidth, scale))
        {
            DrawText(font, line, new Vector2(centerX, y), color, TextAlign.Center, scale);
            y += lineHeight;
        }

        return y - top;
    }

    /// <summary>Splits a text into lines that fit a width, breaking only between words.</summary>
    /// <param name="font">Font to measure with.</param>
    /// <param name="text">Text to split.</param>
    /// <param name="maxWidth">Widest a line may be.</param>
    /// <param name="scale">Size multiplier.</param>
    public static List<string> WrapLines(SpriteFont font, string text, float maxWidth, float scale = 1f) =>
        WrapLines(text, maxWidth, line => font.MeasureString(line).X * scale);

    /// <summary>Same, with any way of measuring text; the tests have no graphics card to load a font.</summary>
    /// <param name="text">Text to split.</param>
    /// <param name="maxWidth">Widest a line may be.</param>
    /// <param name="measure">Returns the width of a text.</param>
    internal static List<string> WrapLines(string text, float maxWidth, Func<string, float> measure)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && measure(candidate) > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines;
    }

    /// <summary>Draws text with its top edge at <paramref name="position"/>.Y.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Anchor point (see <paramref name="align"/>).</param>
    /// <param name="color">Text color.</param>
    /// <param name="align">Which part of the text sits at the anchor.</param>
    /// <param name="scale">Size multiplier.</param>
    public void DrawText(SpriteFont font, string text, Vector2 position, Color color, TextAlign align = TextAlign.Left, float scale = 1f)
    {
        var width = font.MeasureString(text).X * scale;
        var x = align switch
        {
            TextAlign.Center => position.X - width / 2f,
            TextAlign.Right => position.X - width,
            _ => position.X,
        };

        // Whole pixels keep text crisp.
        var drawPosition = new Vector2(MathF.Round(x), MathF.Round(position.Y));
        _batch.DrawString(font, text, drawPosition, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws text centered both horizontally and vertically on a point.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="center">Center of the text.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    public void DrawTextCentered(SpriteFont font, string text, Vector2 center, Color color, float scale = 1f)
    {
        var top = center.Y - font.LineSpacing * scale / 2f;
        DrawText(font, text, new Vector2(center.X, top), color, TextAlign.Center, scale);
    }

    /// <summary>Width of a text, in virtual pixels.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to measure.</param>
    /// <param name="scale">Size multiplier.</param>
    public float MeasureWidth(SpriteFont font, string text, float scale = 1f) => font.MeasureString(text).X * scale;

    /// <summary>Releases the GPU resources.</summary>
    public void Dispose()
    {
        _triangles.Dispose();
        _shade.Dispose();
        _light.Dispose();
        _circle.Dispose();
        _pixel.Dispose();
        _target.Dispose();
        _batch.Dispose();
    }

    /// <summary>Computes the largest area with the virtual aspect ratio that fits the window.</summary>
    private void UpdateDestination()
    {
        var parameters = _device.PresentationParameters;
        var backWidth = parameters.BackBufferWidth;
        var backHeight = parameters.BackBufferHeight;

        var scale = MathF.Min(backWidth / (float)Width, backHeight / (float)Height);
        if (scale <= 0f)
        {
            scale = 1f;
        }

        var width = (int)(Width * scale);
        var height = (int)(Height * scale);
        _destination = new Rectangle((backWidth - width) / 2, (backHeight - height) / 2, width, height);
    }

    /// <summary>
    /// Generates a soft white disc: full in the middle, fading to nothing at the edge. It is
    /// what <see cref="DrawDarkness"/> erases the darkness with.
    /// </summary>
    private static Texture2D CreateLightTexture(GraphicsDevice device, int size)
    {
        var data = new Color[size * size];
        var radius = size / 2f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - radius;
                var dy = y + 0.5f - radius;
                var t = Math.Clamp((MathF.Sqrt(dx * dx + dy * dy) / radius - 0.45f) / 0.55f, 0f, 1f);

                // Smoothstep: a soft edge without a visible ring.
                data[y * size + x] = Color.White * (1f - t * t * (3f - 2f * t));
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }

    /// <summary>Generates a white disc texture with a soft (antialiased) edge.</summary>
    private static Texture2D CreateCircleTexture(GraphicsDevice device, int size)
    {
        var data = new Color[size * size];
        var radius = size / 2f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - radius;
                var dy = y + 0.5f - radius;
                var distance = MathF.Sqrt(dx * dx + dy * dy);

                // Soft 1-pixel edge; premultiplied alpha, which is what SpriteBatch expects.
                var alpha = Math.Clamp(radius - distance, 0f, 1f);
                data[y * size + x] = Color.White * alpha;
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }
}
