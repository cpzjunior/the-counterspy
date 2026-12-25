using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Controllers;

/// <summary>How well a bot plays.</summary>
/// <param name="Name">Name shown in reports.</param>
/// <param name="ReactionSeconds">Time between two decisions.</param>
/// <param name="CarelessChance">Chance of ignoring a danger at each decision.</param>
/// <param name="UsesDisguises">True if the bot dresses for the zone it is going to.</param>
/// <param name="RunsWhenAlone">True if the bot runs on floors without guards.</param>
public sealed record BotProfile(string Name, float ReactionSeconds, float CarelessChance, bool UsesDisguises, bool RunsWhenAlone)
{
    /// <summary>A newcomer: slow, careless, and forgets the disguises.</summary>
    public static BotProfile Weak { get; } = new("Weak", 0.7f, 0.6f, false, false);

    /// <summary>An ordinary player.</summary>
    public static BotProfile Medium { get; } = new("Medium", 0.35f, 0.25f, true, false);

    /// <summary>A careful expert.</summary>
    public static BotProfile Strong { get; } = new("Strong", 0.15f, 0.03f, true, true);
}

/// <summary>
/// Plays missions for the balance simulation. It follows the same loop a person does (dress up,
/// search, vanish, leave) and hides from guards. It never makes noise, touches a light or takes
/// an elevator, so people have several advantages over it.
/// </summary>
public sealed class AgentBot : IAgentController
{
    private const float TrespassCost = 900f;
    private const float LongestWait = 7f;

    private readonly BotProfile _profile;
    private readonly Random _random;
    private float _untilDecision;
    private float _waited;
    private Spot? _desk;
    private Spot? _rack;
    private AgentCommand _command;
    private Func<Mission, AgentCommand> _plan = _ => AgentCommand.None;

    /// <summary>Creates a bot.</summary>
    /// <param name="profile">How well it plays.</param>
    /// <param name="random">Seeded randomness.</param>
    public AgentBot(BotProfile profile, Random random)
    {
        _profile = profile;
        _random = random;
    }

    /// <inheritdoc />
    public AgentCommand GetCommand(Mission mission, float deltaSeconds)
    {
        _untilDecision -= deltaSeconds;
        if (_untilDecision <= 0f)
        {
            _untilDecision = _profile.ReactionSeconds;
            _plan = Decide(mission);
        }

        // The plan runs every step, so the bot stops exactly where it wants to.
        _command = _plan(mission);
        _waited = _command == AgentCommand.None && mission.Agent.Action == AgentAction.None ? _waited + deltaSeconds : 0f;
        return _command;
    }

    private Func<Mission, AgentCommand> Decide(Mission mission)
    {
        var agent = mission.Agent;
        if (mission.Phase == MissionPhase.Leaving && mission.IsExitWatched && agent.HidingIn is null && Watcher(mission) is null)
        {
            // The exit is watched: disappear in the nearest locker until the guard is called off.
            var locker = mission.Map.SpotsOf(SpotKind.Locker).MinBy(spot => mission.Navigator.Distance(agent.Body.Place, spot.Place))!;
            return m => m.Agent.HidingIn is not null ? AgentCommand.None
                : m.Agent.Body.Place.Floor == locker.Place.Floor && MathF.Abs(m.Agent.Body.Place.X - locker.Place.X) <= 6f
                ? new AgentCommand(0f, Interact: true)
                : GoTo(m, locker.Place, run: true);
        }

        if (agent.HidingIn is not null)
        {
            return ShouldStayHidden(mission) ? _ => AgentCommand.None : _ => new AgentCommand(0f, Interact: agent.HidingIn is not null);
        }

        var watcher = Watcher(mission);
        if (IsHunted(mission))
        {
            var shelter = Refuge(mission, null, mission.Hunter!.Body);
            return m => TakeRefuge(m, shelter, run: true);
        }

        if (mission.IsAlarm && agent.WantedLeft > 0f)
        {
            var refuge = Refuge(mission, watcher);
            return m => TakeRefuge(m, refuge, run: true);
        }

        var isClose = watcher is not null
            && MathF.Abs(watcher.Body.Place.X - agent.Body.Place.X) < SuspicionRules.CloseLookDistance + 30f;
        var isOdd = isClose || agent.WantedLeft > 0f || !OutfitCatalog.Allows(agent.Outfit, mission.Map.ZoneAt(agent.Body.Place));
        if (watcher is not null && isOdd && _random.NextDouble() >= _profile.CarelessChance)
        {
            var refuge = Refuge(mission, watcher);
            return m => TakeRefuge(m, refuge, run: mission.Suspicion > 60f);
        }

        return Work(mission, watcher);
    }

    /// <summary>The next useful thing to do.</summary>
    private Func<Mission, AgentCommand> Work(Mission mission, Guard? watcher)
    {
        var run = _profile.RunsWhenAlone && mission.Guards.All(guard => guard.Body.Place.Floor != mission.Agent.Body.Place.Floor) && mission.Cameras.Count == 0;
        if (mission.Phase == MissionPhase.Leaving)
        {
            return m => GoTo(m, m.Map.Exit, run);
        }

        // Sticking to one desk matters: distances change on the way, and a bot that keeps
        // picking the cheapest one can walk back and forth between two forever.
        if (_desk is null || mission.IsSearched(_desk))
        {
            _desk = mission.Map.PaperSpots
                .Where(spot => !mission.IsSearched(spot))
                .MinBy(spot => Cost(mission, spot.Place));
        }

        return _desk is null ? _ => AgentCommand.None : Visit(mission, _desk, watcher, run);
    }

    /// <summary>Goes to a spot and uses it, dressing for the zone first if that helps.</summary>
    private Func<Mission, AgentCommand> Visit(Mission mission, Spot spot, Guard? watcher, bool run)
    {
        if (spot.Kind is SpotKind.Desk or SpotKind.Safe && Disguise(mission, spot.Place) is { } rack)
        {
            spot = rack;
        }

        // Waiting forever for a guard to leave is not playing.
        var witnessed = Enumerable.Range(0, mission.Staff.Count).Any(mission.IsWitness);
        var tooRisky = (witnessed || watcher is not null)
            && _waited < LongestWait
            && _random.NextDouble() >= _profile.CarelessChance;
        return m =>
        {
            if (m.Agent.Action != AgentAction.None)
            {
                // Stop searching when a guard shows up and has already become suspicious.
                return tooRisky && m.Suspicion > 40f ? new AgentCommand(1f) : AgentCommand.None;
            }

            if (m.Agent.Body.Place.Floor != spot.Place.Floor || MathF.Abs(m.Agent.Body.Place.X - spot.Place.X) > 6f)
            {
                return GoTo(m, spot.Place, run);
            }

            return tooRisky ? AgentCommand.None : new AgentCommand(0f, Interact: true);
        };
    }

    /// <summary>The nearest rack with clothes for a zone, if the bot needs one.</summary>
    private Spot? Disguise(Mission mission, Place place)
    {
        var agent = mission.Agent;
        var zone = mission.Map.ZoneAt(place);
        if (!_profile.UsesDisguises || (OutfitCatalog.Allows(agent.Outfit, zone) && agent.WantedLeft <= 0f))
        {
            return null;
        }

        if (_rack is null || _rack.Outfit == agent.Outfit || !OutfitCatalog.Allows(_rack.Outfit, zone))
        {
            _rack = mission.Map.SpotsOf(SpotKind.Rack)
                .Where(rack => OutfitCatalog.Allows(rack.Outfit, zone) && rack.Outfit != agent.Outfit)
                .MinBy(rack => Cost(mission, rack.Place));
        }

        // The lab coat may hang in the offices: then the office clothes come first.
        if (_rack is { } wanted && !OutfitCatalog.Allows(agent.Outfit, mission.Map.ZoneAt(wanted.Place)))
        {
            var rackZone = mission.Map.ZoneAt(wanted.Place);
            return mission.Map.SpotsOf(SpotKind.Rack)
                .Where(rack => OutfitCatalog.Allows(rack.Outfit, rackZone) && OutfitCatalog.Allows(agent.Outfit, mission.Map.ZoneAt(rack.Place)))
                .MinBy(rack => Cost(mission, rack.Place)) ?? wanted;
        }

        return _rack;
    }

    private float Cost(Mission mission, Place place)
    {
        var trespass = OutfitCatalog.Allows(mission.Agent.Outfit, mission.Map.ZoneAt(place)) ? 0f : TrespassCost;
        return mission.Navigator.Distance(mission.Agent.Body.Place, place) + trespass;
    }

    /// <summary>The nearest guard who sees the agent or could in a moment.</summary>
    private static Guard? Watcher(Mission mission)
    {
        var place = mission.Agent.Body.Place;
        return mission.Guards
            .Where(guard => !guard.Body.IsOnStairs
                && guard.Body.Place.Floor == place.Floor
                && MathF.Abs(guard.Body.Place.X - place.X) <= guard.SightRange + 60f
                && mission.Map.IsClear(place.Floor, guard.Body.Place.X, place.X, mission.DoorIsOpen))
            .MinBy(guard => MathF.Abs(guard.Body.Place.X - place.X));
    }

    /// <summary>True if the spy is on this floor, near enough to matter.</summary>
    private static bool IsHunted(Mission mission) =>
        mission.Hunter is { } hunter
        && !hunter.Body.IsOnStairs
        && hunter.Body.Place.Floor == mission.Agent.Body.Place.Floor
        && MathF.Abs(hunter.Body.Place.X - mission.Agent.Body.Place.X) < 420f;

    private static bool ShouldStayHidden(Mission mission) =>
        IsHunted(mission) ||
        mission.IsAlarm || mission.IsExitWatched || mission.Suspicion > 25f || (Watcher(mission) is { } guard && MathF.Abs(guard.Body.Place.X - mission.Agent.Body.Place.X) < 170f);

    /// <summary>A locker or stairs to disappear into, not past the guard if possible.</summary>
    private Place Refuge(Mission mission, Guard? watcher, Walker? hunter = null)
    {
        var here = mission.Agent.Body.Place;
        var options = mission.Map.SpotsOf(SpotKind.Locker).Select(spot => (spot.Place, Penalty: watcher is { SeesAgent: true } || mission.Hunter is { SeesAgent: true } ? 700f : 0f))
            .Concat(mission.Map.Stairs.Select(stairs => (Place: stairs, Penalty: watcher is null ? 500f : 0f)))
            .Where(option => option.Place.Floor == here.Floor)
            .ToList();
        if (options.Count == 0)
        {
            return here;
        }

        float Score((Place Place, float Penalty) option)
        {
            var danger = hunter ?? watcher?.Body;
            var passesGuard = danger is not null
                && MathF.Sign(danger.Place.X - here.X) == MathF.Sign(option.Place.X - here.X)
                && MathF.Abs(option.Place.X - here.X) > MathF.Abs(danger.Place.X - here.X) - 40f;
            return MathF.Abs(option.Place.X - here.X) + option.Penalty + (passesGuard ? 2000f : 0f);
        }

        return options.MinBy(Score).Place;
    }

    private AgentCommand TakeRefuge(Mission mission, Place refuge, bool run)
    {
        var agent = mission.Agent;
        var here = agent.Body.Place;
        if (agent.Body.IsOnStairs || agent.HidingIn is not null || here.Floor != refuge.Floor)
        {
            return AgentCommand.None;
        }

        if (MathF.Abs(here.X - refuge.X) > 6f)
        {
            return new AgentCommand(MathF.Sign(refuge.X - here.X), run);
        }

        var landing = mission.Map.Stairs.Contains(refuge);
        if (!landing)
        {
            return new AgentCommand(0f, Interact: mission.SpotInReach?.Kind == SpotKind.Locker);
        }

        var up = mission.Map.StairsLead(refuge, 1);
        var down = mission.Map.StairsLead(refuge, -1);
        return new AgentCommand(0f, Vertical: up && (!down || _random.Next(2) == 0) ? 1 : -1);
    }

    private static AgentCommand GoTo(Mission mission, Place target, bool run)
    {
        var body = mission.Agent.Body;
        if (body.IsOnStairs || mission.Navigator.NextStep(body.Place, target) is not { } step)
        {
            return AgentCommand.None;
        }

        var gap = step.X - body.Place.X;
        if (MathF.Abs(gap) > 5f)
        {
            return new AgentCommand(MathF.Sign(gap), run);
        }

        return new AgentCommand(0f, Vertical: step.StairDirection);
    }
}
