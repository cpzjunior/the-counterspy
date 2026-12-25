using System;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>
/// Someone who works in the building, and therefore a suspect. Employees stroll between random
/// points of their floor and stop for a while, showing their habit. The spy does exactly the
/// same: only the clues give them away.
/// </summary>
public sealed class Employee
{
    /// <summary>Strolling speed, in pixels per second.</summary>
    public const float WalkSpeed = 48f;

    /// <summary>Speed of an exposed spy running for the street.</summary>
    public const float FleeSpeed = 140f;

    private readonly Random _random;
    private readonly float _roamChance;
    private Place _target;
    private float _pause;

    /// <summary>Hires an employee.</summary>
    /// <param name="name">First name, shown in the dossier.</param>
    /// <param name="traits">What they look like and do.</param>
    /// <param name="start">Where they start.</param>
    /// <param name="roamChance">Chance of picking another floor for the next stroll.</param>
    /// <param name="random">Seeded randomness of the mission.</param>
    public Employee(string name, TraitSet traits, Place start, float roamChance, Random random)
    {
        Name = name;
        Traits = traits;
        _roamChance = roamChance;
        _random = random;
        _target = start;
        _pause = (float)random.NextDouble() * 4f;
        Body = new Walker(start, random.Next(2) == 0 ? -1 : 1);
    }

    /// <summary>First name.</summary>
    public string Name { get; }

    /// <summary>What they look like and do.</summary>
    public TraitSet Traits { get; }

    /// <summary>Place and movement.</summary>
    public Walker Body { get; }

    /// <summary>True while standing still, which is when the habit shows.</summary>
    public bool ShowsHabit => _pause > 0f && !IsFleeing && !IsArrested;

    /// <summary>True for an exposed spy running away.</summary>
    public bool IsFleeing { get; private set; }

    /// <summary>True once the agent has caught the spy.</summary>
    public bool IsArrested { get; private set; }

    /// <summary>Starts running for the street.</summary>
    public void Flee() => IsFleeing = true;

    /// <summary>Ends the spy's career.</summary>
    public void Arrest()
    {
        IsFleeing = false;
        IsArrested = true;
    }

    /// <summary>One step of the routine.</summary>
    /// <param name="map">The building.</param>
    /// <param name="navigator">Its routes.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(BuildingMap map, Navigator navigator, float deltaSeconds)
    {
        Body.Tick(deltaSeconds);
        if (IsArrested)
        {
            return;
        }

        if (IsFleeing)
        {
            Body.GoTo(map, navigator, map.Exit, FleeSpeed, deltaSeconds);
            return;
        }

        if (_pause > 0f)
        {
            _pause -= deltaSeconds;
            if (_pause <= 0f)
            {
                _target = PickTarget(map);
            }

            return;
        }

        if (Body.GoTo(map, navigator, _target, WalkSpeed, deltaSeconds))
        {
            _pause = 2.5f + (float)_random.NextDouble() * 4f;
        }
    }

    private Place PickTarget(BuildingMap map)
    {
        if (map.Stairs.Count > 0 && _random.NextDouble() < _roamChance)
        {
            // Any landing is reachable, so another floor is one draw away.
            var landing = map.Stairs[_random.Next(map.Stairs.Count)];
            return RandomSpot(map, landing);
        }

        return RandomSpot(map, Body.Place);
    }

    private Place RandomSpot(BuildingMap map, Place around)
    {
        var (left, right) = map.SpanAt(around);
        return around with { X = left + (float)_random.NextDouble() * (right - left) };
    }
}
