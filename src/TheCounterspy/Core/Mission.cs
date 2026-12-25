using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Events;
using TheCounterspy.Core.Investigation;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>Where a mission is.</summary>
public enum MissionPhase
{
    /// <summary>Looking for the spy.</summary>
    Investigating,

    /// <summary>The spy is running for the street and must be caught.</summary>
    Pursuit,

    /// <summary>The spy was exposed: get out.</summary>
    Leaving,

    /// <summary>Finished, one way or another.</summary>
    Over,
}

/// <summary>
/// One mission from the street door and back: movement, elevators, doors, searching, disguises,
/// suspicion, chases and the accusation. It knows nothing about screens or sound; it publishes
/// events and lets others react.
/// </summary>
/// <remarks>
/// Everything random comes from the seed, so the same seed and the same commands always play
/// the same mission. Tests and the balance simulation depend on it.
/// </remarks>
public sealed class Mission
{
    /// <summary>Longest step accepted: a hiccup slows the game down instead of skipping walls.</summary>
    public const float MaxStepSeconds = 1f / 20f;

    /// <summary>How close to a spot, landing or elevator the agent must be to use it.</summary>
    public const float ReachDistance = 22f;

    /// <summary>How close to a suspect the agent must be to accuse them.</summary>
    public const float AccuseDistance = 46f;

    /// <summary>Distance at which a guard grabs the agent.</summary>
    public const float CaptureDistance = 24f;

    /// <summary>Distance at which the agent can make out a suspect's details.</summary>
    public const float ObserveDistance = 140f;

    /// <summary>Seconds near a suspect until they are written into the dossier.</summary>
    public const float ObserveSeconds = 1f;

    /// <summary>Seconds to search a desk.</summary>
    public const float SearchSeconds = 2f;

    /// <summary>Seconds to change clothes.</summary>
    public const float ChangeSeconds = 1.5f;

    /// <summary>Seconds to confront a suspect.</summary>
    public const float AccuseSeconds = 0.9f;

    /// <summary>Seconds an outfit stays wanted after an alarm. Changing clothes ends it at once.</summary>
    public const float WantedSeconds = 20f;

    /// <summary>Suspicion left when the guards give up a chase.</summary>
    public const float SuspicionAfterAlarm = 40f;

    /// <summary>Seconds the fleeing spy's smoke bomb stops the agent.</summary>
    public const float DazeSeconds = 0.6f;

    private const float DoorOpenDistance = 32f;
    private const float ArrestDistance = 28f;
    private const float CameraAlertDistance = 500f;

    private readonly IEventBus _events;
    private readonly bool[] _doorIsOpen;
    private readonly float[] _observing;
    private readonly HashSet<Spot> _searched = new();
    private readonly Dictionary<Spot, Clue> _clues = new();
    private readonly List<Elevator> _elevators = new();
    private Spot? _actionSpot;
    private int _accused;
    private bool _verticalReleased = true;
    private float _sinceOddLook = float.MaxValue;
    private bool _incident;
    private int _alarms;
    private int _wrongAccusations;

    /// <summary>Sets up a mission.</summary>
    /// <param name="map">The building.</param>
    /// <param name="rules">The numbers.</param>
    /// <param name="events">Where to announce what happens.</param>
    /// <param name="seed">Seed of everything random.</param>
    public Mission(BuildingMap map, MissionRules rules, IEventBus events, int seed)
    {
        Map = map;
        Rules = rules;
        _events = events;
        Navigator = new Navigator(map);
        var random = new Random(seed);

        Case = CaseFile.Create(rules.Suspects, rules.TrueClues, rules.PlantedClues, random);
        Dossier = new Dossier(Case);
        Agent = new Agent(map.Exit);
        _doorIsOpen = new bool[map.Doors.Count];
        _observing = new float[rules.Suspects];

        var desks = CaseFile.Shuffled(map.SpotsOf(SpotKind.Desk), random);
        if (desks.Count < Case.Clues.Count)
        {
            throw new ArgumentException($"The building has {desks.Count} desks for {Case.Clues.Count} clues.", nameof(map));
        }

        for (var i = 0; i < Case.Clues.Count; i++)
        {
            _clues[desks[i]] = Case.Clues[i];
        }

        var starts = CaseFile.Shuffled(map.StaffStarts, random);
        Staff = Enumerable.Range(0, rules.Suspects)
            .Select(i => new Employee(Case.SuspectNames[i], Case.Suspects[i], starts[i % starts.Count], rules.StaffRoamChance, random))
            .ToArray();
        Guards = CaseFile.Shuffled(map.GuardStarts, random)
            .Take(rules.Guards)
            .Select(start => new Guard(GuardCatalog.Get(rules.GuardKind), start, random))
            .ToArray();
        Cameras = map.Cameras.Select(place => new SecurityCamera(place, (float)random.NextDouble())).ToArray();
        foreach (var shaft in map.ElevatorStops.GroupBy(stop => stop.X))
        {
            var lowest = shaft.Min(stop => stop.Floor);
            _elevators.Add(new Elevator(shaft.Key, lowest, shaft.Max(stop => stop.Floor), lowest));
        }
    }

    /// <summary>The building.</summary>
    public BuildingMap Map { get; }

    /// <summary>Its routes.</summary>
    public Navigator Navigator { get; }

    /// <summary>The numbers of this mission.</summary>
    public MissionRules Rules { get; }

    /// <summary>The truth about the case. The screen and the bots must not peek; see <see cref="Dossier"/>.</summary>
    public CaseFile Case { get; }

    /// <summary>What the agent has learned.</summary>
    public Dossier Dossier { get; }

    /// <summary>The player's character.</summary>
    public Agent Agent { get; }

    /// <summary>The suspects, in the order of the dossier.</summary>
    public IReadOnlyList<Employee> Staff { get; }

    /// <summary>The guards.</summary>
    public IReadOnlyList<Guard> Guards { get; }

    /// <summary>The cameras.</summary>
    public IReadOnlyList<SecurityCamera> Cameras { get; }

    /// <summary>The elevators.</summary>
    public IReadOnlyList<Elevator> Elevators => _elevators;

    /// <summary>State of each door, in the order of <see cref="BuildingMap.Doors"/>.</summary>
    public IReadOnlyList<bool> DoorIsOpen => _doorIsOpen;

    /// <summary>Where the mission is.</summary>
    public MissionPhase Phase { get; private set; }

    /// <summary>Seconds since the start.</summary>
    public float ElapsedSeconds { get; private set; }

    /// <summary>How suspicious the agent looks, from 0 to 100.</summary>
    public float Suspicion { get; private set; }

    /// <summary>What somebody finds odd right now.</summary>
    public SuspicionReason OddThing { get; private set; }

    /// <summary>True while guards are chasing or searching.</summary>
    public bool IsAlarm { get; private set; }

    /// <summary>Wrong accusations that may still happen before the mission fails.</summary>
    public int MistakesLeft => Rules.MaxWrongAccusations - _wrongAccusations;

    /// <summary>How it ended; null until then.</summary>
    public MissionResult? Result { get; private set; }

    /// <summary>True if a desk was already searched.</summary>
    /// <param name="spot">The desk.</param>
    public bool IsSearched(Spot spot) => _searched.Contains(spot);

    /// <summary>The spot the agent could use now, or null.</summary>
    public Spot? SpotInReach => !Agent.IsVisible
        ? Agent.HidingIn
        : Map.Spots
            .Where(spot => spot.Place.Floor == Agent.Body.Place.Floor && MathF.Abs(spot.Place.X - Agent.Body.Place.X) <= ReachDistance && IsUseful(spot))
            .MinBy(spot => MathF.Abs(spot.Place.X - Agent.Body.Place.X));

    /// <summary>The suspect the agent could accuse now, or null.</summary>
    public int? SuspectInReach
    {
        get
        {
            if (!Agent.IsVisible || Phase != MissionPhase.Investigating)
            {
                return null;
            }

            int? nearest = null;
            var best = AccuseDistance;
            for (var i = 0; i < Staff.Count; i++)
            {
                var body = Staff[i].Body;
                var distance = MathF.Abs(body.Place.X - Agent.Body.Place.X);
                if (!body.IsOnStairs && body.Place.Floor == Agent.Body.Place.Floor && distance <= best)
                {
                    best = distance;
                    nearest = i;
                }
            }

            return nearest;
        }
    }

    /// <summary>Advances the mission one step.</summary>
    /// <param name="deltaSeconds">Step duration; capped at <see cref="MaxStepSeconds"/>.</param>
    /// <param name="command">What the controller wants.</param>
    public void Update(float deltaSeconds, AgentCommand command)
    {
        if (Phase == MissionPhase.Over)
        {
            return;
        }

        var dt = MathF.Min(deltaSeconds, MaxStepSeconds);
        ElapsedSeconds += dt;
        UpdateElevators(dt);
        UpdateAgent(dt, command);
        foreach (var employee in Staff)
        {
            employee.Update(Map, Navigator, dt);
        }

        UpdateDoors();
        foreach (var guard in Guards)
        {
            guard.Update(Map, Navigator, dt);
        }

        foreach (var camera in Cameras)
        {
            camera.Update(dt);
        }

        UpdateSuspicion(dt);
        UpdateObservation(dt);
        CheckEndings();
    }

    /// <summary>Debug keys: ends the mission at once through the normal path.</summary>
    /// <param name="won">True to complete it, false to be captured.</param>
    public void ForceEnd(bool won) => End(won ? EndCause.Completed : EndCause.Captured);

    private void UpdateElevators(float dt)
    {
        foreach (var elevator in _elevators)
        {
            var wasMoving = elevator.IsMoving;
            elevator.Update(dt);
            if (Agent.Riding == elevator)
            {
                Agent.Body.Teleport(new Place(elevator.Floor, elevator.X));
            }

            if (wasMoving && !elevator.IsMoving)
            {
                _events.Publish(new ElevatorArrived(new Place(elevator.Floor, elevator.X)));
            }
        }
    }

    private void UpdateAgent(float dt, AgentCommand command)
    {
        var body = Agent.Body;
        body.Tick(dt);
        Agent.WantedLeft = MathF.Max(0f, Agent.WantedLeft - dt);
        Agent.DazedLeft = MathF.Max(0f, Agent.DazedLeft - dt);
        Agent.IsRunning = false;
        if (command.Vertical == 0)
        {
            _verticalReleased = true;
        }

        if (body.IsOnStairs || Agent.DazedLeft > 0f || Agent.Riding is { IsMoving: true })
        {
            return;
        }

        if (Agent.HidingIn is not null)
        {
            if (command.Interact || command.Move != 0f)
            {
                LeaveLocker();
            }

            return;
        }

        if (command.Move != 0f)
        {
            CancelAction();
            Agent.Riding = null;
            Agent.IsRunning = command.Run;
            var speed = command.Run ? Agent.RunSpeed : Agent.WalkSpeed;
            body.Walk(Map, Math.Clamp(command.Move, -1f, 1f) * speed * dt);
        }

        if (command.Vertical != 0)
        {
            UseStairsOrElevator(Math.Sign(command.Vertical));
            return;
        }

        if (Agent.Riding is not null)
        {
            return;
        }

        if (command.Accuse && SuspectInReach is { } suspect)
        {
            StartAction(AgentAction.Accusing, null);
            _accused = suspect;
            body.Facing = Staff[suspect].Body.Place.X < body.Place.X ? -1 : 1;
        }
        else if (command.Interact && Agent.Action == AgentAction.None && SpotInReach is { } spot)
        {
            Use(spot);
        }

        AdvanceAction(dt);
    }

    private void UseStairsOrElevator(int direction)
    {
        var body = Agent.Body;
        var here = body.Place;
        if (Agent.Riding is { } riding)
        {
            riding.Send(here.Floor + direction);
            return;
        }

        var elevator = _elevators.Find(car => MathF.Abs(car.X - here.X) <= ReachDistance && here.Floor >= car.Lowest && here.Floor <= car.Highest);
        if (elevator is not null)
        {
            CancelAction();
            if (elevator.IsAt(here.Floor))
            {
                Agent.Riding = elevator;
                body.Teleport(here with { X = elevator.X });
                elevator.Send(here.Floor + direction);
            }
            else
            {
                elevator.Send(here.Floor);
            }

            return;
        }

        // One flight per press: holding the key would race past the floor the player wants.
        if (!_verticalReleased)
        {
            return;
        }

        foreach (var landing in Map.Stairs)
        {
            if (landing.Floor == here.Floor && MathF.Abs(landing.X - here.X) <= ReachDistance && Map.StairsLead(landing, direction))
            {
                CancelAction();
                _verticalReleased = false;
                body.TakeStairs(direction, landing.X);
                return;
            }
        }
    }

    private void Use(Spot spot)
    {
        switch (spot.Kind)
        {
            case SpotKind.Desk:
                StartAction(AgentAction.Searching, spot);
                break;
            case SpotKind.Rack:
                StartAction(AgentAction.Changing, spot);
                break;
            default:
                CancelAction();
                Agent.HidingIn = spot;
                Agent.Body.Teleport(spot.Place);
                foreach (var guard in Guards.Where(guard => guard is { SeesAgent: true, State: GuardState.Chase }))
                {
                    // Hiding in front of a guard's nose does not work.
                    guard.Chase(spot.Place);
                    guard.KnowsHidingPlace = true;
                }

                _events.Publish(new HidingChanged(true, spot.Place));
                break;
        }
    }

    private void LeaveLocker()
    {
        Agent.HidingIn = null;
        _events.Publish(new HidingChanged(false, Agent.Body.Place));
    }

    private void StartAction(AgentAction action, Spot? spot)
    {
        Agent.Action = action;
        Agent.ActionProgress = 0f;
        _actionSpot = spot;
    }

    private void CancelAction() => StartAction(AgentAction.None, null);

    private void AdvanceAction(float dt)
    {
        if (Agent.Action == AgentAction.None)
        {
            return;
        }

        if (Agent.Action == AgentAction.Accusing && SuspectInReach is null)
        {
            CancelAction();
            return;
        }

        Agent.ActionProgress += dt / Agent.Action switch
        {
            AgentAction.Searching => SearchSeconds,
            AgentAction.Changing => ChangeSeconds,
            _ => AccuseSeconds,
        };
        if (Agent.ActionProgress < 1f)
        {
            return;
        }

        var (action, spot) = (Agent.Action, _actionSpot);
        CancelAction();
        switch (action)
        {
            case AgentAction.Searching:
                FinishSearch(spot!);
                break;
            case AgentAction.Changing:
                Agent.Outfit = spot!.Outfit;
                Agent.WantedLeft = 0f;
                _events.Publish(new OutfitChanged(spot.Outfit, spot.Place));
                break;
            default:
                Accuse(_accused);
                break;
        }
    }

    private void FinishSearch(Spot desk)
    {
        _searched.Add(desk);
        if (_clues.TryGetValue(desk, out var clue))
        {
            Dossier.Add(clue);
            _events.Publish(new ClueFound(clue.Trait, desk.Place, Dossier.Found.Count, Dossier.TotalClues));
        }
        else
        {
            _events.Publish(new SearchedNothing(desk.Place));
        }
    }

    private void Accuse(int index)
    {
        if (index == Case.SpyIndex)
        {
            if (Rules.SpyFlees)
            {
                Phase = MissionPhase.Pursuit;
                Agent.DazedLeft = DazeSeconds;
                Staff[index].Flee();
                _events.Publish(new SpyFled(index));
            }
            else
            {
                Expose(index);
            }

            return;
        }

        _wrongAccusations++;
        _events.Publish(new AccusedInnocent(index, MistakesLeft));
        if (MistakesLeft <= 0)
        {
            End(EndCause.CoverBlown);
            return;
        }

        RaiseAlarm();
    }

    private void Expose(int index)
    {
        Staff[index].Arrest();
        Phase = MissionPhase.Leaving;
        _events.Publish(new SpyExposed(index));
    }

    /// <summary>Doors open for whoever is next to them and close behind them.</summary>
    private void UpdateDoors()
    {
        for (var i = 0; i < _doorIsOpen.Length; i++)
        {
            var door = Map.Doors[i];
            _doorIsOpen[i] = (Agent.IsVisible && IsNear(Agent.Body, door))
                || Staff.Any(employee => IsNear(employee.Body, door))
                || Guards.Any(guard => IsNear(guard.Body, door));
        }
    }

    private static bool IsNear(Walker body, Place door) =>
        !body.IsOnStairs && body.Place.Floor == door.Floor && MathF.Abs(body.Place.X - door.X) <= DoorOpenDistance;

    private void UpdateSuspicion(float dt)
    {
        var place = Agent.Body.Place;
        var conduct = new Conduct(
            Agent.Outfit,
            Map.ZoneAt(place),
            Agent.WantedLeft > 0f,
            Agent.IsRunning && Agent.Body.IsMoving && Phase != MissionPhase.Pursuit,
            Agent.Action is AgentAction.Searching or AgentAction.Changing);

        var reason = SuspicionReason.None;
        var gain = 0f;
        foreach (var guard in Guards)
        {
            guard.SeesAgent = Agent.IsVisible && guard.CanSee(Map, _doorIsOpen, place);
            if (!guard.SeesAgent)
            {
                continue;
            }

            var distance = MathF.Abs(guard.Body.Place.X - place.X);
            var (why, rate) = SuspicionRules.Judge(conduct, distance);
            Notice(why, rate * SuspicionRules.DistanceFactor(distance, guard.Profile.SightRange));
        }

        foreach (var camera in Cameras)
        {
            if (Agent.IsVisible && camera.Covers(place) && Map.IsClear(place.Floor, camera.Place.X, place.X, _doorIsOpen))
            {
                var (why, rate) = SuspicionRules.Judge(conduct, null);
                Notice(why, rate);
            }
        }

        // The surest witness decides: two guards do not raise suspicion twice as fast.
        void Notice(SuspicionReason why, float perSecond)
        {
            if (perSecond > gain)
            {
                (reason, gain) = (why, perSecond);
            }
        }

        OddThing = reason;
        if (IsAlarm)
        {
            UpdateAlarm();
            return;
        }

        if (gain <= 0f)
        {
            _sinceOddLook += dt;
            if (_sinceOddLook > SuspicionRules.DecayDelay)
            {
                Suspicion = MathF.Max(0f, Suspicion - SuspicionRules.DecayPerSecond * dt);
                _incident &= Suspicion > 0f;
            }

            return;
        }

        _sinceOddLook = 0f;
        Suspicion = MathF.Min(SuspicionRules.AlarmLevel, Suspicion + gain * Rules.SuspicionFactor * dt);
        if (!_incident)
        {
            _incident = true;
            _events.Publish(new SuspicionStarted(reason));
        }

        if (Suspicion >= SuspicionRules.AlarmLevel)
        {
            RaiseAlarm();
        }
        else if (Suspicion >= SuspicionRules.InvestigateLevel)
        {
            foreach (var guard in Guards.Where(guard => guard.SeesAgent))
            {
                guard.Investigate(place);
            }
        }
    }

    private void RaiseAlarm()
    {
        var place = Agent.Body.Place;
        if (!IsAlarm)
        {
            _alarms++;
            _events.Publish(new AlarmRaised(place));
        }

        IsAlarm = true;
        Suspicion = SuspicionRules.AlarmLevel;
        Agent.WantedLeft = WantedSeconds;

        // Whoever sees the agent gives chase, and so does the nearest guard, called by radio.
        var nearest = Guards.MinBy(guard => Navigator.Distance(guard.Body.Place, place));
        foreach (var guard in Guards)
        {
            if (guard.SeesAgent || guard == nearest)
            {
                guard.Chase(place);
            }
        }
    }

    private void UpdateAlarm()
    {
        Agent.WantedLeft = Agent.WantedLeft > 0f ? WantedSeconds : 0f;
        var place = Agent.Body.Place;
        var onCamera = Agent.IsVisible && Cameras.Any(camera => camera.Covers(place) && Map.IsClear(place.Floor, camera.Place.X, place.X, _doorIsOpen));
        foreach (var guard in Guards)
        {
            var hunting = guard.State is GuardState.Chase or GuardState.Search;
            if (guard.SeesAgent && OddThing != SuspicionReason.None)
            {
                guard.Chase(place);
            }
            else if (onCamera && hunting && OddThing != SuspicionReason.None && Navigator.Distance(guard.Body.Place, place) <= CameraAlertDistance)
            {
                guard.Chase(place);
            }
        }

        if (Guards.All(guard => guard.State is not (GuardState.Chase or GuardState.Search)))
        {
            IsAlarm = false;
            _incident = false;
            Suspicion = SuspicionAfterAlarm;
            _events.Publish(new AlarmEnded());
        }
    }

    private void UpdateObservation(float dt)
    {
        var place = Agent.Body.Place;
        for (var i = 0; i < Staff.Count; i++)
        {
            var body = Staff[i].Body;
            var near = Agent.IsVisible
                && !body.IsOnStairs
                && body.Place.Floor == place.Floor
                && MathF.Abs(body.Place.X - place.X) <= ObserveDistance
                && Map.IsClear(place.Floor, place.X, body.Place.X, _doorIsOpen);
            if (!near || Dossier.IsObserved(i))
            {
                continue;
            }

            _observing[i] += dt;
            if (_observing[i] >= ObserveSeconds)
            {
                Dossier.Observe(i);
                _events.Publish(new SuspectObserved(i));
            }
        }
    }

    private void CheckEndings()
    {
        if (Phase == MissionPhase.Over)
        {
            return;
        }

        var place = Agent.Body.Place;
        foreach (var guard in Guards)
        {
            // A new outfit put on out of sight works: the guard runs right past the agent.
            var canGrab = (guard.SeesAgent && OddThing != SuspicionReason.None) || (guard.KnowsHidingPlace && Agent.HidingIn is not null);
            if (guard is { State: GuardState.Chase, IsStartled: false } && canGrab && IsTouching(guard.Body, place, CaptureDistance))
            {
                End(EndCause.Captured);
                return;
            }
        }

        if (Phase == MissionPhase.Pursuit)
        {
            var spy = Staff[Case.SpyIndex].Body;
            if (Agent.IsVisible && Agent.DazedLeft <= 0f && IsTouching(spy, place, ArrestDistance))
            {
                Expose(Case.SpyIndex);
            }
            else if (IsTouching(spy, Map.Exit, ReachDistance))
            {
                End(EndCause.SpyEscaped);
            }
        }
        else if (Phase == MissionPhase.Leaving && Agent.IsVisible && IsTouching(Agent.Body, Map.Exit, ReachDistance))
        {
            End(EndCause.Completed);
        }
    }

    private static bool IsTouching(Walker body, Place place, float distance) =>
        !body.IsOnStairs && body.Place.Floor == place.Floor && MathF.Abs(body.Place.X - place.X) <= distance;

    private bool IsUseful(Spot spot) => spot.Kind switch
    {
        SpotKind.Desk => !_searched.Contains(spot),
        SpotKind.Rack => Agent.Outfit != spot.Outfit || Agent.WantedLeft > 0f,
        _ => true,
    };

    private void End(EndCause cause)
    {
        if (Phase == MissionPhase.Over)
        {
            return;
        }

        Phase = MissionPhase.Over;
        Result = new MissionResult(cause, ElapsedSeconds, Rules.ParSeconds, _alarms, _wrongAccusations, Dossier.Found.Count, Dossier.TotalClues);
        _events.Publish(new MissionEnded(Result));
    }
}
