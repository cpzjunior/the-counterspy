using System;

namespace TheCounterspy.Core.Building;

/// <summary>A ceiling camera that sweeps left and right over a stretch of floor. It is blind in the dark.</summary>
public sealed class SecurityCamera
{
    /// <summary>How far the center of the view swings to each side.</summary>
    public const float Sweep = 130f;

    /// <summary>Half the width of the lit stretch of floor.</summary>
    public const float HalfWidth = 55f;

    /// <summary>Seconds of a full sweep, there and back.</summary>
    public const float PeriodSeconds = 7f;

    private float _phase;

    /// <summary>Hangs a camera.</summary>
    /// <param name="place">Where it hangs.</param>
    /// <param name="phase">Where in its sweep it starts, from 0 to 1, so cameras do not move in step.</param>
    public SecurityCamera(Place place, float phase)
    {
        Place = place;
        _phase = phase;
    }

    /// <summary>Where it hangs.</summary>
    public Place Place { get; }

    /// <summary>Center of the floor stretch it is watching.</summary>
    public float AimX => Place.X + MathF.Sin(_phase * MathF.Tau) * Sweep;

    /// <summary>Swings the camera.</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(float deltaSeconds) => _phase = (_phase + deltaSeconds / PeriodSeconds) % 1f;

    /// <summary>True if a place is inside the watched stretch (walls and doors are checked by the caller).</summary>
    /// <param name="place">Where.</param>
    public bool Covers(Place place) => place.Floor == Place.Floor && MathF.Abs(place.X - AimX) <= HalfWidth;
}
