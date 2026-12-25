using System;
using System.Collections.Generic;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>
/// The spy of the headquarters after the last paper: no more pretending. Unlike a guard, the spy
/// is not fooled by clothes, takes the elevator, and never gives up. What still works is what
/// works on anybody: doors, lockers, darkness and noise.
/// </summary>
public sealed class SpyHunter
{
    /// <summary>Running speed: faster than any guard, a little slower than the agent.</summary>
    public const float RunSpeed = 174f;

    /// <summary>How far the spy sees.</summary>
    public const float SightRange = 280f;

    /// <summary>Seconds spent looking around where the trail ends.</summary>
    public const float LookSeconds = 2.2f;

    /// <summary>Chance that the next guess is the agent's floor.</summary>
    private const double GoodGuessChance = 0.55;

    private readonly Random _random;
    private Place _target;
    private float _lookLeft;
    private bool _hasTurned;

    /// <summary>Starts the hunt.</summary>
    /// <param name="body">The body of the employee who was the spy all along.</param>
    /// <param name="target">Where to look first.</param>
    /// <param name="random">Seeded randomness of the mission.</param>
    public SpyHunter(Walker body, Place target, Random random)
    {
        Body = body;
        _target = target;
        _random = random;
    }

    /// <summary>Place and movement, shared with the employee.</summary>
    public Walker Body { get; }

    /// <summary>True if the spy saw the agent in the last step.</summary>
    public bool SeesAgent { get; private set; }

    /// <summary>True if the spy watched the agent climb into a locker.</summary>
    public bool KnowsHidingPlace { get; private set; }

    /// <summary>Follows a noise. A trick that works even on a professional.</summary>
    /// <param name="place">Where it was.</param>
    public void Hear(Place place)
    {
        if (!SeesAgent)
        {
            GoTo(place);
        }
    }

    /// <summary>The agent climbed into a locker.</summary>
    /// <param name="place">Which locker.</param>
    public void WatchHiding(Place place)
    {
        if (SeesAgent)
        {
            GoTo(place);
            KnowsHidingPlace = true;
        }
    }

    /// <summary>One step of the hunt.</summary>
    /// <param name="map">The building.</param>
    /// <param name="navigator">Its routes, elevators included.</param>
    /// <param name="doorIsOpen">State of each door.</param>
    /// <param name="agent">The agent.</param>
    /// <param name="isDark">True if the light is off where the agent is.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(BuildingMap map, Navigator navigator, IReadOnlyList<bool> doorIsOpen, Agent agent, bool isDark, float deltaSeconds)
    {
        Body.Tick(deltaSeconds);
        SeesAgent = CanSee(map, doorIsOpen, agent, isDark);
        if (SeesAgent)
        {
            GoTo(agent.Body.Place);
        }

        if (_lookLeft > 0f)
        {
            LookAround(map, agent, deltaSeconds);
        }
        else if (Body.GoTo(map, navigator, _target, RunSpeed, deltaSeconds) && !SeesAgent)
        {
            _lookLeft = LookSeconds;
            _hasTurned = false;
        }
    }

    private void GoTo(Place place)
    {
        _target = place;
        _lookLeft = 0f;
        KnowsHidingPlace = false;
    }

    private bool CanSee(BuildingMap map, IReadOnlyList<bool> doorIsOpen, Agent agent, bool isDark)
    {
        var place = agent.Body.Place;
        if (!agent.IsVisible || Body.IsOnStairs || place.Floor != Body.Place.Floor)
        {
            return false;
        }

        var ahead = (place.X - Body.Place.X) * Body.Facing;
        var range = isDark ? Guard.DarkSightRange : SightRange;
        return ahead >= -Guard.DarkSightRange && ahead <= range && map.IsClear(place.Floor, Body.Place.X, place.X, doorIsOpen);
    }

    /// <summary>Turns around once, and then guesses where the agent went.</summary>
    private void LookAround(BuildingMap map, Agent agent, float deltaSeconds)
    {
        _lookLeft -= deltaSeconds;
        if (!_hasTurned && _lookLeft < LookSeconds / 2f)
        {
            _hasTurned = true;
            Body.Facing = -Body.Facing;
        }

        if (_lookLeft > 0f)
        {
            return;
        }

        // Only the floor is a good guess, never the exact place: a locker must stay a safe place.
        var around = _random.NextDouble() < GoodGuessChance ? agent.Body.Place : map.Stairs[_random.Next(map.Stairs.Count)];
        var (left, right) = map.SpanAt(around);
        GoTo(around with { X = left + (float)_random.NextDouble() * (right - left) });
    }
}
