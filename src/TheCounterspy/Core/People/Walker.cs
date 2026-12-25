using System;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>
/// The body shared by everyone in the building: a place, a facing, and the ability to walk and
/// take the stairs. Agents, guards and employees own one instead of inheriting from it, so
/// each class only has its own decisions.
/// </summary>
public sealed class Walker
{
    /// <summary>Seconds a flight of stairs takes; the person is out of sight meanwhile.</summary>
    public const float StairSeconds = 1f;

    /// <summary>Close enough to a landing to take the stairs.</summary>
    private const float LandingReach = 3f;

    /// <summary>Puts a person somewhere.</summary>
    /// <param name="place">Where.</param>
    /// <param name="facing">1 for right, -1 for left.</param>
    public Walker(Place place, int facing = 1)
    {
        Place = place;
        Facing = facing;
    }

    /// <summary>Where the person is. On the stairs, the floor they are going to.</summary>
    public Place Place { get; private set; }

    /// <summary>1 when looking right, -1 when looking left.</summary>
    public int Facing { get; set; }

    /// <summary>Seconds left on the stairs; 0 when not on them.</summary>
    public float StairsLeft { get; private set; }

    /// <summary>True while on the stairs, out of sight.</summary>
    public bool IsOnStairs => StairsLeft > 0f;

    /// <summary>True if the last step moved the person along the floor (for the walking animation).</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Advances the stairs. Call once per step, before moving.</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Tick(float deltaSeconds)
    {
        IsMoving = false;
        StairsLeft = MathF.Max(0f, StairsLeft - deltaSeconds);
    }

    /// <summary>Walks along the floor; walls stop the person.</summary>
    /// <param name="map">The building.</param>
    /// <param name="deltaX">Signed distance.</param>
    public void Walk(BuildingMap map, float deltaX)
    {
        if (IsOnStairs || deltaX == 0f)
        {
            return;
        }

        Facing = MathF.Sign(deltaX);
        var x = map.Walk(Place, deltaX);
        IsMoving = x != Place.X;
        Place = Place with { X = x };
    }

    /// <summary>Starts climbing or descending from a landing.</summary>
    /// <param name="direction">1 for up, -1 for down.</param>
    /// <param name="landingX">Center of the landing.</param>
    public void TakeStairs(int direction, float landingX)
    {
        StairsLeft = StairSeconds;
        Place = new Place(Place.Floor + direction, landingX);
    }

    /// <summary>Puts the person somewhere directly (elevators, tests).</summary>
    /// <param name="place">Where.</param>
    public void Teleport(Place place) => Place = place;

    /// <summary>Follows the shortest route to a place, stairs included.</summary>
    /// <param name="map">The building.</param>
    /// <param name="navigator">Its routes.</param>
    /// <param name="target">Destination.</param>
    /// <param name="speed">Pixels per second.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    /// <returns>True on arrival (or if there is no way there).</returns>
    public bool GoTo(BuildingMap map, Navigator navigator, Place target, float speed, float deltaSeconds)
    {
        if (IsOnStairs)
        {
            return false;
        }

        if (navigator.NextStep(Place, target) is not { } step)
        {
            return true;
        }

        var gap = step.X - Place.X;
        if (MathF.Abs(gap) > LandingReach)
        {
            var stride = MathF.Min(MathF.Abs(gap), speed * deltaSeconds);
            var before = Place.X;
            Walk(map, MathF.Sign(gap) * stride);

            // Against a wall next to the target is as close as it gets.
            return step.StairDirection == 0 && Place.X == before;
        }

        if (step.StairDirection == 0)
        {
            return true;
        }

        TakeStairs(step.StairDirection, step.X);
        return false;
    }
}
