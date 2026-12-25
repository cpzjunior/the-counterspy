using System;
using System.Collections.Generic;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>What a guard is doing.</summary>
public enum GuardState
{
    /// <summary>Walking the usual round.</summary>
    Patrol,

    /// <summary>Something looks odd: walking over to check it.</summary>
    Investigate,

    /// <summary>Running after the agent.</summary>
    Chase,

    /// <summary>Lost the agent: looking around the last known place.</summary>
    Search,
}

/// <summary>
/// A guard: patrols, checks odd things, chases and searches. Guards only know what they have
/// seen. When the agent slips away, they run to the last place they saw, not to the agent.
/// </summary>
public sealed class Guard
{
    /// <summary>Seconds a guard looks around before giving up.</summary>
    public const float SearchSeconds = 4f;

    /// <summary>During a chase, a guard also notices the agent behind them at this distance.</summary>
    public const float ChaseAwareness = 90f;

    private readonly Random _random;
    private Place _target;
    private float _timer;
    private bool _hasTurned;
    private float _startledLeft;

    /// <summary>Puts a guard on duty.</summary>
    /// <param name="profile">How they move and see.</param>
    /// <param name="start">Where the round starts.</param>
    /// <param name="random">Seeded randomness of the mission.</param>
    public Guard(GuardProfile profile, Place start, Random random)
    {
        Profile = profile;
        _random = random;
        _target = start;
        _timer = 0.5f + (float)random.NextDouble() * profile.PauseSeconds;
        Body = new Walker(start, random.Next(2) == 0 ? -1 : 1);
    }

    /// <summary>How the guard moves and sees.</summary>
    public GuardProfile Profile { get; }

    /// <summary>Place and movement.</summary>
    public Walker Body { get; }

    /// <summary>What the guard is doing.</summary>
    public GuardState State { get; private set; }

    /// <summary>True for the moment of surprise before a chase.</summary>
    public bool IsStartled => State == GuardState.Chase && _startledLeft > 0f;

    /// <summary>True if the guard saw the agent in the last step.</summary>
    public bool SeesAgent { get; set; }

    /// <summary>True if the guard watched the agent climb into a locker.</summary>
    public bool KnowsHidingPlace { get; set; }

    /// <summary>True if a place is in view: same floor, in front, in range and nothing in between.</summary>
    /// <param name="map">The building.</param>
    /// <param name="doorIsOpen">State of each door.</param>
    /// <param name="place">Where to look.</param>
    public bool CanSee(BuildingMap map, IReadOnlyList<bool> doorIsOpen, Place place)
    {
        if (Body.IsOnStairs || place.Floor != Body.Place.Floor)
        {
            return false;
        }

        var ahead = (place.X - Body.Place.X) * Body.Facing;
        var inFront = ahead >= 0f && ahead <= Profile.SightRange;
        var closeInChase = State is GuardState.Chase or GuardState.Search && MathF.Abs(ahead) <= ChaseAwareness;
        return (inFront || closeInChase) && map.IsClear(place.Floor, Body.Place.X, place.X, doorIsOpen);
    }

    /// <summary>Goes to look at something odd, at walking speed. Ignored during a chase.</summary>
    /// <param name="place">Where it was.</param>
    public void Investigate(Place place)
    {
        if (State is GuardState.Chase or GuardState.Search)
        {
            return;
        }

        State = GuardState.Investigate;
        _target = place;
    }

    /// <summary>Runs after the agent, or updates where the agent was last seen.</summary>
    /// <param name="lastSeen">Last known place.</param>
    public void Chase(Place lastSeen)
    {
        if (State is not (GuardState.Chase or GuardState.Search))
        {
            _startledLeft = Profile.ReactionSeconds;
        }

        State = GuardState.Chase;
        KnowsHidingPlace = false;
        _target = lastSeen;
    }

    /// <summary>One step of the guard's current activity.</summary>
    /// <param name="map">The building.</param>
    /// <param name="navigator">Its routes.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(BuildingMap map, Navigator navigator, float deltaSeconds)
    {
        Body.Tick(deltaSeconds);
        switch (State)
        {
            case GuardState.Chase:
                if (_startledLeft > 0f)
                {
                    _startledLeft -= deltaSeconds;
                }
                else if (Body.GoTo(map, navigator, _target, Profile.RunSpeed, deltaSeconds))
                {
                    LookAround(GuardState.Search, SearchSeconds);
                }

                break;
            case GuardState.Investigate:
                if (Body.GoTo(map, navigator, _target, Profile.WalkSpeed, deltaSeconds))
                {
                    LookAround(GuardState.Patrol, Profile.PauseSeconds);
                }

                break;
            case GuardState.Search:
                Wait(map, deltaSeconds, SearchSeconds);
                break;
            default:
                if (_timer > 0f)
                {
                    Wait(map, deltaSeconds, Profile.PauseSeconds);
                }
                else if (Body.GoTo(map, navigator, _target, Profile.WalkSpeed, deltaSeconds))
                {
                    LookAround(GuardState.Patrol, Profile.PauseSeconds);
                }

                break;
        }
    }

    private void LookAround(GuardState state, float seconds)
    {
        State = state;
        KnowsHidingPlace = false;
        _timer = seconds;
        _hasTurned = false;
    }

    /// <summary>Stands still, turns around halfway through, and then picks the next round.</summary>
    private void Wait(BuildingMap map, float deltaSeconds, float total)
    {
        _timer -= deltaSeconds;
        if (!_hasTurned && _timer < total / 2f)
        {
            _hasTurned = true;
            Body.Facing = -Body.Facing;
        }

        if (_timer <= 0f)
        {
            _timer = 0f;
            State = GuardState.Patrol;
            _target = PickPatrolPoint(map);
        }
    }

    private Place PickPatrolPoint(BuildingMap map)
    {
        var around = Body.Place;
        if (map.Stairs.Count > 0 && _random.NextDouble() < Profile.RoamChance)
        {
            around = map.Stairs[_random.Next(map.Stairs.Count)];
        }

        // Far from here on purpose: long walks are readable, and give the agent time to pass.
        var (left, right) = map.SpanAt(around);
        var middle = (left + right) / 2f;
        var half = (right - left) / 2f;
        var side = around.X > middle ? 0f : 1f;
        return around with { X = left + side * half + (float)_random.NextDouble() * half };
    }
}
