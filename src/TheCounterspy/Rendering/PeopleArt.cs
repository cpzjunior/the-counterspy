using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core.People;

namespace TheCounterspy.Rendering;

/// <summary>What somebody looks like, whoever they are.</summary>
/// <param name="Coat">Color of the upper body.</param>
/// <param name="Trousers">Color of the legs.</param>
/// <param name="Hair">Color of the hair.</param>
/// <param name="Skin">Color of the skin.</param>
/// <param name="Accessory">Something they wear, or null.</param>
/// <param name="Badge">Color of the badge, or null.</param>
/// <param name="Cap">Color of a uniform cap, or null.</param>
public sealed record PersonLook(Color Coat, Color Trousers, Color Hair, Color Skin, Trait? Accessory = null, Color? Badge = null, Color? Cap = null);

/// <summary>
/// Draws people out of rectangles and circles. Guards, employees and the agent must be told
/// apart at a glance, so each outfit and trait has its own shape or color.
/// </summary>
public static class PeopleArt
{
    /// <summary>Height of a person, from the shoes to the hair.</summary>
    public const float Height = 62f;

    private static readonly Color Outline = new(24, 24, 34);

    private static readonly Color[] Skins = { new(244, 206, 172), new(214, 162, 120), new(158, 108, 74), new(108, 72, 52) };

    private static readonly Color[] Coats =
    {
        new(92, 118, 150), new(150, 96, 104), new(110, 138, 104), new(164, 136, 88),
        new(120, 100, 148), new(84, 136, 142), new(170, 120, 92), new(112, 112, 122),
    };

    /// <summary>Look of an employee.</summary>
    /// <param name="index">Position in the staff list; gives everybody their own clothes.</param>
    /// <param name="traits">Their traits.</param>
    public static PersonLook Employee(int index, TraitSet traits) => new(
        Coats[index % Coats.Length],
        new Color(58, 60, 76),
        HairColor(traits.Hair),
        Skins[index * 3 % Skins.Length],
        traits.Accessory,
        BadgeColor(traits.Badge));

    /// <summary>Look of the agent in an outfit.</summary>
    /// <param name="outfit">What they wear.</param>
    public static PersonLook Agent(Outfit outfit)
    {
        var skin = Skins[0];
        var hair = new Color(60, 44, 36);
        return outfit switch
        {
            Outfit.Cleaner => new PersonLook(new Color(236, 146, 52), new Color(196, 112, 36), hair, skin, null, null, new Color(236, 146, 52)),
            Outfit.Office => new PersonLook(new Color(246, 246, 250), new Color(50, 70, 110), hair, skin, null, new Color(255, 196, 72)),
            Outfit.Technician => new PersonLook(new Color(220, 240, 250), new Color(90, 150, 180), hair, skin, Trait.AccessoryGlasses, new Color(255, 196, 72)),
            Outfit.Guard => new PersonLook(new Color(52, 72, 132), new Color(34, 44, 80), hair, skin, null, new Color(255, 196, 72), new Color(40, 56, 108)),
            _ => new PersonLook(new Color(186, 150, 96), new Color(70, 58, 50), hair, skin, Trait.AccessoryHat),
        };
    }

    /// <summary>Look of a guard.</summary>
    public static PersonLook Guard { get; } = new(
        new Color(34, 48, 96), new Color(24, 30, 58), new Color(40, 34, 30), new Color(214, 162, 120), null, new Color(240, 206, 90), new Color(26, 36, 76));

    /// <summary>Hair color of a trait.</summary>
    /// <param name="trait">A hair trait.</param>
    public static Color HairColor(Trait trait) => trait switch
    {
        Trait.HairBlack => new Color(34, 30, 40),
        Trait.HairBlond => new Color(246, 210, 92),
        Trait.HairRed => new Color(208, 70, 36),
        _ => new Color(178, 182, 192),
    };

    /// <summary>Badge color of a trait.</summary>
    /// <param name="trait">A badge trait.</param>
    public static Color BadgeColor(Trait trait) => trait switch
    {
        Trait.BadgeBlue => new Color(44, 124, 255),
        Trait.BadgeGreen => new Color(48, 206, 92),
        Trait.BadgeYellow => new Color(255, 222, 40),
        _ => new Color(190, 76, 236),
    };

    /// <summary>Draws a person.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="feet">Where the feet touch the floor.</param>
    /// <param name="facing">1 for right, -1 for left.</param>
    /// <param name="look">What they look like.</param>
    /// <param name="stride">Position in the walking cycle, in radians; null when standing.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void Draw(Renderer renderer, Vector2 feet, int facing, PersonLook look, float? stride = null, float scale = 1f)
    {
        var swing = stride is { } phase ? MathF.Sin(phase) : 0f;
        var bob = stride is null ? 0f : MathF.Abs(MathF.Cos(stride.Value)) * 1.5f;

        // Legs: two lines from the hips, swinging in opposite directions.
        var hips = feet + new Vector2(0f, -23f - bob) * scale;
        foreach (var side in new[] { -1f, 1f })
        {
            var foot = feet + new Vector2(side * (stride is null ? 4f : swing * 10f), -2f) * scale;
            renderer.DrawLine(hips + new Vector2(side * 3f, 0f) * scale, foot, 7f * scale, look.Trousers);
            renderer.FillRect(foot.X - 4f * scale + facing * 2f * scale, foot.Y - 1f * scale, 9f * scale, 4f * scale, Outline);
        }

        // Body, with an outline that keeps light coats visible on light walls.
        Box(renderer, hips + new Vector2(-11f, -22f) * scale, new Vector2(22f, 24f) * scale, Outline);
        Box(renderer, hips + new Vector2(-9.5f, -20.5f) * scale, new Vector2(19f, 21.5f) * scale, look.Coat);

        // The near arm swings against the legs.
        var shoulder = hips + new Vector2(0f, -17f) * scale;
        renderer.DrawLine(shoulder, shoulder + new Vector2(-swing * 8f * facing + facing * 2f, 15f) * scale, 6f * scale, Color.Lerp(look.Coat, Outline, 0.3f));

        if (look.Badge is { } badge)
        {
            Box(renderer, hips + new Vector2(facing * 5f - 4.5f, -17f) * scale, new Vector2(9f, 9f) * scale, Outline);
            Box(renderer, hips + new Vector2(facing * 5f - 3.5f, -16f) * scale, new Vector2(7f, 7f) * scale, badge);
        }

        DrawHead(renderer, hips + new Vector2(facing * 1f, -30f) * scale, facing, look, scale);
    }

    /// <summary>Draws the small sign over somebody showing their habit.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the sign.</param>
    /// <param name="habit">A habit trait.</param>
    /// <param name="time">Seconds, for the animation.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawHabit(Renderer renderer, Vector2 center, Trait habit, float time, float scale = 1f)
    {
        renderer.FillCircle(center, 13f * scale, Outline);
        renderer.FillCircle(center, 11.5f * scale, new Color(250, 250, 244));
        var ink = new Color(60, 50, 60);
        switch (habit)
        {
            case Trait.HabitCoffee:
                Box(renderer, center + new Vector2(-5f, -2f) * scale, new Vector2(9f, 8f) * scale, new Color(170, 90, 50));
                Box(renderer, center + new Vector2(4f, 0f) * scale, new Vector2(3f, 4f) * scale, new Color(170, 90, 50));
                var steam = MathF.Sin(time * 4f) * 1.5f;
                renderer.DrawLine(center + new Vector2(-2f, -4f) * scale, center + new Vector2(-2f + steam, -8f) * scale, 1.5f * scale, ink);
                renderer.DrawLine(center + new Vector2(2f, -4f) * scale, center + new Vector2(2f + steam, -8f) * scale, 1.5f * scale, ink);
                break;
            case Trait.HabitPhone:
                Box(renderer, center + new Vector2(-4f, -8f) * scale, new Vector2(8f, 15f) * scale, ink);
                Box(renderer, center + new Vector2(-2.5f, -6f) * scale, new Vector2(5f, 9f) * scale, new Color(110, 200, 250));
                break;
            case Trait.HabitReading:
                Box(renderer, center + new Vector2(-8f, -5f) * scale, new Vector2(16f, 11f) * scale, new Color(190, 60, 60));
                Box(renderer, center + new Vector2(-6.5f, -4f) * scale, new Vector2(6f, 9f) * scale, Color.White);
                Box(renderer, center + new Vector2(0.5f, -4f) * scale, new Vector2(6f, 9f) * scale, Color.White);
                break;
            default:
                var lift = MathF.Sin(time * 5f) * 1.2f;
                renderer.FillCircle(center + new Vector2(-3f, 5f + lift) * scale, 3.2f * scale, ink);
                renderer.DrawLine(center + new Vector2(-0.5f, 5f + lift) * scale, center + new Vector2(-0.5f, -7f + lift) * scale, 1.8f * scale, ink);
                renderer.DrawLine(center + new Vector2(-0.5f, -6f + lift) * scale, center + new Vector2(5f, -3f + lift) * scale, 2.6f * scale, ink);
                break;
        }
    }

    private static void DrawHead(Renderer renderer, Vector2 center, int facing, PersonLook look, float scale)
    {
        renderer.FillCircle(center, 10.5f * scale, Outline);
        renderer.FillCircle(center + new Vector2(-facing * 0.6f, -1f) * scale, 9.8f * scale, look.Hair);
        renderer.FillCircle(center + new Vector2(facing * 2f, 2f) * scale, 7.2f * scale, look.Skin);
        renderer.FillCircle(center + new Vector2(facing * 5f, 1f) * scale, 1.4f * scale, Outline);

        if (look.Cap is { } cap)
        {
            Box(renderer, center + new Vector2(-10f, -11f) * scale, new Vector2(20f, 7f) * scale, cap);
            Box(renderer, center + new Vector2(facing > 0 ? 4f : -14f, -5f) * scale, new Vector2(10f, 3f) * scale, Color.Lerp(cap, Outline, 0.5f));
        }

        switch (look.Accessory)
        {
            case Trait.AccessoryGlasses:
                var lens = center + new Vector2(facing * 4.5f, 0.5f) * scale;
                renderer.FillCircle(lens, 4.2f * scale, Outline);
                renderer.FillCircle(lens, 2.8f * scale, new Color(190, 235, 255));
                renderer.DrawLine(lens, center + new Vector2(-facing * 6f, -1f) * scale, 1.8f * scale, Outline);
                break;
            case Trait.AccessoryHat:
                Box(renderer, center + new Vector2(-14f, -8f) * scale, new Vector2(28f, 3.5f) * scale, new Color(92, 66, 44));
                Box(renderer, center + new Vector2(-8.5f, -16f) * scale, new Vector2(17f, 9f) * scale, new Color(116, 84, 56));
                Box(renderer, center + new Vector2(-8.5f, -10f) * scale, new Vector2(17f, 2.5f) * scale, Outline);
                break;
            case Trait.AccessoryScarf:
                Box(renderer, center + new Vector2(-9f, 8f) * scale, new Vector2(18f, 6f) * scale, new Color(226, 44, 74));
                Box(renderer, center + new Vector2(-facing * 7f - 3f, 10f) * scale, new Vector2(6f, 16f) * scale, new Color(196, 30, 60));
                break;
            case Trait.AccessoryHeadphones:
                for (var i = 0; i < 7; i++)
                {
                    var angle = MathF.PI + i * MathF.PI / 6f;
                    renderer.FillCircle(center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 11.5f * scale, 2f * scale, new Color(40, 220, 210));
                }

                renderer.FillCircle(center + new Vector2(-facing * 3f, 2f) * scale, 4.6f * scale, new Color(20, 150, 145));
                break;
        }
    }

    private static void Box(Renderer renderer, Vector2 topLeft, Vector2 size, Color color) =>
        renderer.FillRect(topLeft.X, topLeft.Y, size.X, size.Y, color);
}
