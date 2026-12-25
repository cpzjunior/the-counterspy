using System;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>
/// Someone who works in the building. Employees stroll between random points of their floor and
/// stop for a while. They do not mind strangers, but they do call a guard when they see somebody
/// going through a desk. One of them is the spy, and nobody can tell from the outside.
/// </summary>
public sealed class Employee
{
    /// <summary>Strolling speed, in pixels per second.</summary>
    public const float WalkSpeed = 48f;

    private readonly Random _random;
    private readonly float _roamChance;
    private Place _target;
    private float _pause;

    /// <summary>Hires an employee.</summary>
    /// <param name="name">First name, shown when they call a guard.</param>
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
    public bool ShowsHabit => _pause > 0f && !IsHunting;

    /// <summary>True once this is the spy hunting the agent; <see cref="SpyHunter"/> moves the body from then on.</summary>
    public bool IsHunting { get; private set; }

    /// <summary>Seconds this person still looks shocked after seeing the agent snooping.</summary>
    public float AlarmedLeft { get; private set; }

    /// <summary>Stops to call a guard.</summary>
    /// <param name="seconds">How long they stand there, which is also how long until they can call again.</param>
    public void CallGuard(float seconds)
    {
        AlarmedLeft = seconds;
        _pause = MathF.Max(_pause, seconds / 2f);
    }

    /// <summary>Stops pretending to be an employee.</summary>
    public void StartHunting() => IsHunting = true;

    /// <summary>One step of the routine.</summary>
    /// <param name="map">The building.</param>
    /// <param name="navigator">Its routes.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(BuildingMap map, Navigator navigator, float deltaSeconds)
    {
        if (IsHunting)
        {
            return;
        }

        Body.Tick(deltaSeconds);
        AlarmedLeft = MathF.Max(0f, AlarmedLeft - deltaSeconds);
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
