using System;
using Microsoft.Xna.Framework;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Rendering;

/// <summary>
/// The only place that knows where the building is on the screen: converts a floor and a
/// horizontal position into virtual-screen pixels. Low buildings get taller floors.
/// </summary>
public sealed class BuildingLayout
{
    /// <summary>Height of the bar with the mission status.</summary>
    public const float HudHeight = 80f;

    /// <summary>Screen height of the street.</summary>
    public const float GroundY = 700f;

    /// <summary>Thickness of the slab between two floors.</summary>
    public const float Slab = 10f;

    private const float TallestFloor = 150f;
    private const float TallestBuilding = 600f;

    /// <summary>Computes the layout of a building.</summary>
    /// <param name="floors">Number of floors.</param>
    public BuildingLayout(int floors)
    {
        Floors = floors;
        FloorHeight = MathF.Min(TallestFloor, TallestBuilding / floors);
    }

    /// <summary>Number of floors.</summary>
    public int Floors { get; }

    /// <summary>Height of one floor, slab included.</summary>
    public float FloorHeight { get; }

    /// <summary>Screen height of the roof.</summary>
    public float RoofY => GroundY - Floors * FloorHeight;

    /// <summary>Everything below the status bar.</summary>
    public static Rectangle Bounds => new(0, (int)HudHeight, 1280, 720 - (int)HudHeight);

    /// <summary>Where feet touch a floor. Accepts heights between floors, for elevators.</summary>
    /// <param name="level">Floor number.</param>
    public float FloorY(float level) => GroundY - level * FloorHeight;

    /// <summary>Screen height of a ceiling.</summary>
    /// <param name="level">Floor number.</param>
    public float CeilingY(float level) => FloorY(level) - FloorHeight + Slab;

    /// <summary>Screen position of the feet of somebody standing at a place.</summary>
    /// <param name="place">Where.</param>
    public Vector2 ToScreen(Place place) => new(place.X, FloorY(place.Floor));
}
