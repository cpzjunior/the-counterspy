using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Events;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>Where a mission is.</summary>
public enum MissionPhase
{
    /// <summary>Looking for the papers.</summary>
    Stealing,

    /// <summary>Every paper is in the agent's pocket: get out.</summary>
    Leaving,

    /// <summary>Finished, one way or another.</summary>
    Over,
}

/// <summary>
/// One mission from the street door and back: movement, elevators, doors, searching, disguises,
/// light, noise, witnesses, suspicion and the lockdown after the last paper. It knows nothing
/// about screens or sound; it publishes events and lets others react.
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

    /// <summary>Distance at which a guard grabs the agent.</summary>
    public const float CaptureDistance = 24f;

    /// <summary>Seconds to search a desk.</summary>
    public const float SearchSeconds = 2f;

    /// <summary>Seconds to open a safe. The progress stays if the agent has to stop.</summary>
    public const float CrackSeconds = 5f;

    /// <summary>Seconds between two clicks of a safe being opened.</summary>
    public const float SafeClickSeconds = 1.5f;

    /// <summary>How far the clicks of a safe carry.</summary>
    public const float SafeNoiseDistance = 240f;

    /// <summary>Seconds to change clothes.</summary>
    public const float ChangeSeconds = 1.5f;

    /// <summary>Seconds an outfit stays wanted after an alarm. Changing clothes ends it at once.</summary>
    public const float WantedSeconds = 20f;

    /// <summary>Suspicion left when the guards give up a chase.</summary>
    public const float SuspicionAfterAlarm = 40f;

    /// <summary>Seconds a guard watches the exit during a lockdown.</summary>
    public const float ExitWatchSeconds = 30f;

    /// <summary>How far a noise carries along a floor. Doors do not stop it.</summary>
    public const float NoiseDistance = 380f;

    /// <summary>Seconds between two noises.</summary>
    public const float NoiseCooldownSeconds = 4f;

    /// <summary>Distance at which an employee notices somebody snooping.</summary>
    public const float WitnessDistance = 160f;

    /// <summary>The same distance when the agent wears office clothes, which look the part.</summary>
    public const float WitnessDistanceOffice = 80f;

    /// <summary>Seconds of snooping in view until an employee calls a guard.</summary>
    public const float WitnessSeconds = 0.6f;

    /// <summary>Seconds until a guard is sent to turn a light back on.</summary>
    public const float DarkSeconds = 8f;

    private const int LockdownSweeps = 2;
    private const float WitnessRestSeconds = 8f;
    private const float ExitPostDistance = 70f;
    private const float DoorOpenDistance = 32f;
    private const float CameraAlertDistance = 500f;

    private readonly IEventBus _events;
    private readonly bool[] _doorIsOpen;
    private readonly float[] _witnessing;
    private readonly HashSet<Spot> _papers = new();
    private readonly HashSet<Spot> _searched = new();
    private readonly Dictionary<Spot, float> _safeProgress = new();
    private readonly Dictionary<Spot, float> _lightsOff = new();
    private readonly List<Elevator> _elevators = new();
    private readonly Random _random;
    private readonly int _spyIndex;
    private Navigator? _spyNavigator;
    private Spot? _actionSpot;
    private float _untilClick;
    private Place _lastDesk;
    private bool _verticalReleased = true;
    private float _sinceOddLook = float.MaxValue;
    private bool _incident;
    private int _alarms;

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

        _random = random;
        Agent = new Agent(map.Exit);
        _doorIsOpen = new bool[map.Doors.Count];
        _witnessing = new float[rules.Staff];
        HidePapers(random);

        var starts = StaffRoster.Shuffled(map.StaffStarts, random);
        Staff = StaffRoster.Draw(rules.Staff, random)
            .Select((person, i) => new Employee(person.Name, person.Traits, starts[i % starts.Count], rules.StaffRoamChance, random))
            .ToArray();
        _spyIndex = random.Next(Staff.Count);
        Guards = StaffRoster.Shuffled(map.GuardStarts, random)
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

    /// <summary>Papers stolen so far.</summary>
    public int PapersTaken { get; private set; }

    /// <summary>The spy, once they stop pretending; null before that and in most contracts.</summary>
    public SpyHunter? Hunter { get; private set; }

    /// <summary>The player's character.</summary>
    public Agent Agent { get; }

    /// <summary>The employees.</summary>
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

    /// <summary>Seconds left of the head start of the lockdown; 0 otherwise.</summary>
    public float HeadStartLeft { get; private set; }

    /// <summary>Seconds until the agent can make another noise.</summary>
    public float NoiseCooldownLeft { get; private set; }

    /// <summary>True while a guard has orders to watch the exit.</summary>
    public bool IsExitWatched => Guards.Any(guard => guard.HasPost);

    /// <summary>The rooms whose light is off, as their switches.</summary>
    public IEnumerable<Spot> DarkRooms => _lightsOff.Keys;

    /// <summary>How it ended; null until then.</summary>
    public MissionResult? Result { get; private set; }

    /// <summary>True if the light is off at a place.</summary>
    /// <param name="place">Where.</param>
    public bool IsDark(Place place)
    {
        foreach (var spot in _lightsOff.Keys)
        {
            if (spot.Place.Floor == place.Floor)
            {
                var (left, right) = Map.RoomAt(spot.Place);
                if (place.X >= left && place.X <= right)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Where the view of a guard ends: a wall, a closed door, their range, or the dark.</summary>
    /// <param name="guard">The guard.</param>
    public float SightEndOf(Guard guard)
    {
        var place = guard.Body.Place;
        var end = Map.SightEnd(place, guard.Body.Facing, guard.SightRange, _doorIsOpen);
        if (_lightsOff.Count == 0)
        {
            return end;
        }

        const float sample = 10f;
        for (var distance = Guard.DarkSightRange; distance < MathF.Abs(end - place.X); distance += sample)
        {
            var x = place.X + guard.Body.Facing * distance;
            if (IsDark(place with { X = x }))
            {
                return x;
            }
        }

        return end;
    }

    /// <summary>True if an employee would notice the agent snooping right now.</summary>
    /// <param name="index">Which employee.</param>
    public bool IsWitness(int index)
    {
        var body = Staff[index].Body;
        var place = Agent.Body.Place;
        var ahead = (place.X - body.Place.X) * body.Facing;
        var reach = IsDark(place) ? Guard.DarkSightRange
            : Agent.Outfit == Outfit.Office ? WitnessDistanceOffice : WitnessDistance;
        return Agent.IsVisible
            && !body.IsOnStairs
            && body.Place.Floor == place.Floor
            && ahead >= 0f && ahead <= reach
            && Map.IsClear(place.Floor, body.Place.X, place.X, _doorIsOpen);
    }

    /// <summary>How far a safe is open, from 0 to 1.</summary>
    /// <param name="safe">The safe.</param>
    public float SafeProgress(Spot safe) => _safeProgress.GetValueOrDefault(safe);

    /// <summary>True if a desk was already searched, or a safe emptied.</summary>
    /// <param name="spot">The desk or safe.</param>
    public bool IsSearched(Spot spot) => _searched.Contains(spot);

    /// <summary>The spot the agent could use now, or null.</summary>
    public Spot? SpotInReach => !Agent.IsVisible
        ? Agent.HidingIn
        : Map.Spots
            .Where(spot => spot.Place.Floor == Agent.Body.Place.Floor && MathF.Abs(spot.Place.X - Agent.Body.Place.X) <= ReachDistance && IsUseful(spot))
            .MinBy(spot => MathF.Abs(spot.Place.X - Agent.Body.Place.X));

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

        UpdateHunter(dt);
        UpdateLights(dt);
        UpdateSuspicion(dt);
        UpdateWitnesses(dt);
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
        NoiseCooldownLeft = MathF.Max(0f, NoiseCooldownLeft - dt);
        Agent.IsRunning = false;
        if (command.Vertical == 0)
        {
            _verticalReleased = true;
        }

        if (body.IsOnStairs || Agent.Riding is { IsMoving: true })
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

        if (command.Noise && NoiseCooldownLeft <= 0f)
        {
            MakeNoise();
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

        if (command.Interact && Agent.Action == AgentAction.None && SpotInReach is { } spot)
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
            case SpotKind.Safe:
                StartAction(AgentAction.Cracking, spot);
                Agent.ActionProgress = SafeProgress(spot);
                _untilClick = SafeClickSeconds;
                break;
            case SpotKind.Rack:
                StartAction(AgentAction.Changing, spot);
                break;
            case SpotKind.Switch:
                SwitchLight(spot);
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

                Hunter?.WatchHiding(spot.Place);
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

        Agent.ActionProgress += dt / Agent.Action switch
        {
            AgentAction.Searching => SearchSeconds,
            AgentAction.Changing => ChangeSeconds,
            _ => CrackSeconds,
        };
        if (Agent.Action == AgentAction.Cracking)
        {
            _safeProgress[_actionSpot!] = Agent.ActionProgress;
            _untilClick -= dt;
            if (_untilClick <= 0f)
            {
                _untilClick = SafeClickSeconds;
                Alert(Agent.Body.Place, SafeNoiseDistance, isSafe: true);
            }
        }

        if (Agent.ActionProgress < 1f)
        {
            return;
        }

        var (action, spot) = (Agent.Action, _actionSpot);
        CancelAction();
        switch (action)
        {
            case AgentAction.Changing:
                Agent.Outfit = spot!.Outfit;
                Agent.WantedLeft = 0f;
                _events.Publish(new OutfitChanged(spot.Outfit, spot.Place));
                break;
            default:
                FinishSearch(spot!);
                break;
        }
    }

    /// <summary>Puts the papers in the building: the fixed ones first, the rest at random.</summary>
    private void HidePapers(Random random)
    {
        var spots = Map.PaperSpots.ToList();
        if (spots.Count < Rules.Papers)
        {
            throw new ArgumentException($"The building has {spots.Count} desks and safes for {Rules.Papers} papers.");
        }

        foreach (var spot in StaffRoster.Shuffled(spots, random).OrderByDescending(spot => spot.AlwaysHasPaper).Take(Rules.Papers))
        {
            _papers.Add(spot);
        }
    }

    private void FinishSearch(Spot spot)
    {
        _searched.Add(spot);
        if (!_papers.Contains(spot))
        {
            _events.Publish(new SearchedNothing(spot.Place));
            return;
        }

        PapersTaken++;
        _lastDesk = spot.Place;
        TakePaper(spot.Place);
    }

    /// <summary>Each paper raises the pressure; the last one locks the building down.</summary>
    private void TakePaper(Place place)
    {
        foreach (var guard in Guards)
        {
            guard.Pressure = Math.Min(2, PapersTaken);
        }

        _events.Publish(new PaperTaken(place, PapersTaken, Rules.Papers));
        if (PapersTaken < Rules.Papers)
        {
            return;
        }

        // The agent planned for everything but this, so it does not count as an alarm.
        Phase = MissionPhase.Leaving;
        IsAlarm = true;
        Suspicion = SuspicionRules.AlarmLevel;
        Agent.WantedLeft = WantedSeconds;
        HeadStartLeft = Rules.HeadStartSeconds;
        _events.Publish(new LockdownStarted(Rules.HeadStartSeconds));
    }

    /// <summary>The head start is over: one guard runs to the exit and the rest to the empty desk.</summary>
    private void LockDown()
    {
        // A lone guard has no time to stand at the exit.
        var watcher = Guards.Count > 1 ? Guards.MinBy(guard => Navigator.Distance(guard.Body.Place, Map.Exit)) : null;
        var inside = Map.Exit.X < BuildingMap.Width / 2f ? ExitPostDistance : -ExitPostDistance;
        foreach (var guard in Guards)
        {
            if (guard == watcher)
            {
                guard.Post(Map.Exit with { X = Map.Exit.X + inside }, ExitWatchSeconds);
            }
            else
            {
                guard.Sweeps = LockdownSweeps;
                guard.Chase(_lastDesk);
            }
        }

        if (Rules.SpyHunts)
        {
            RevealSpy();
        }
    }

    /// <summary>The spy knew all along, and now drops the act.</summary>
    private void RevealSpy()
    {
        _spyNavigator = new Navigator(Map, withElevators: true);
        Staff[_spyIndex].StartHunting();
        Hunter = new SpyHunter(Staff[_spyIndex].Body, _lastDesk, _random);
        _events.Publish(new SpyRevealed(_spyIndex));
    }

    private void UpdateHunter(float dt)
    {
        if (Hunter is null)
        {
            return;
        }

        var before = Hunter.Body.Place;
        Hunter.Update(Map, _spyNavigator!, _doorIsOpen, Agent, IsDark(Agent.Body.Place), dt);
        var after = Hunter.Body.Place;
        if (after.Floor != before.Floor && Agent.Riding is null)
        {
            // The car goes along, so the player sees which way the spy went.
            _elevators.Find(car => MathF.Abs(car.X - after.X) < 1f)?.Send(after.Floor);
        }
    }

    private void MakeNoise()
    {
        NoiseCooldownLeft = NoiseCooldownSeconds;
        Alert(Agent.Body.Place, NoiseDistance, isSafe: false);
    }

    /// <summary>Everybody who hears a noise comes to look.</summary>
    private void Alert(Place place, float distance, bool isSafe)
    {
        _events.Publish(new NoiseMade(place, isSafe));
        bool Hears(Walker body) => !body.IsOnStairs && body.Place.Floor == place.Floor && MathF.Abs(body.Place.X - place.X) <= distance;
        foreach (var guard in Guards.Where(guard => Hears(guard.Body)))
        {
            guard.Investigate(place);
        }

        if (Hunter is not null && Hears(Hunter.Body))
        {
            Hunter.Hear(place);
        }
    }

    private void SwitchLight(Spot spot)
    {
        var isOn = _lightsOff.Remove(spot);
        if (!isOn)
        {
            _lightsOff[spot] = DarkSeconds;
        }

        _events.Publish(new LightChanged(spot.Place, isOn));
    }

    /// <summary>A dark room does not go unnoticed: after a while the nearest free guard comes to the switch.</summary>
    private void UpdateLights(float dt)
    {
        foreach (var spot in _lightsOff.Keys.ToArray())
        {
            if (Guards.Any(guard => guard.State != GuardState.Chase && IsTouching(guard.Body, spot.Place, ReachDistance)))
            {
                SwitchLight(spot);
                continue;
            }

            _lightsOff[spot] -= dt;
            if (_lightsOff[spot] > 0f)
            {
                continue;
            }

            _lightsOff[spot] = DarkSeconds;
            Guards.Where(guard => guard.State is GuardState.Patrol or GuardState.Investigate)
                .MinBy(guard => Navigator.Distance(guard.Body.Place, spot.Place))
                ?.Investigate(spot.Place);
        }
    }

    private void UpdateWitnesses(float dt)
    {
        var isSnooping = Agent.Action != AgentAction.None;
        for (var i = 0; i < Staff.Count; i++)
        {
            if (!isSnooping || Staff[i].AlarmedLeft > 0f || !IsWitness(i))
            {
                _witnessing[i] = 0f;
                continue;
            }

            _witnessing[i] += dt;
            if (_witnessing[i] < WitnessSeconds)
            {
                continue;
            }

            Staff[i].CallGuard(WitnessRestSeconds);
            Guards.Where(guard => guard.State is GuardState.Patrol or GuardState.Investigate)
                .MinBy(guard => Navigator.Distance(guard.Body.Place, Agent.Body.Place))
                ?.Investigate(Agent.Body.Place);
            _events.Publish(new WitnessCalled(i));
        }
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
            Agent.IsRunning && Agent.Body.IsMoving,
            Agent.Action != AgentAction.None);

        var isDark = IsDark(place);
        var reason = SuspicionReason.None;
        var gain = 0f;
        foreach (var guard in Guards)
        {
            guard.SeesAgent = Agent.IsVisible && guard.CanSee(Map, _doorIsOpen, place, isDark);
            if (!guard.SeesAgent)
            {
                continue;
            }

            var distance = MathF.Abs(guard.Body.Place.X - place.X);
            var (why, rate) = SuspicionRules.Judge(conduct, distance);
            Notice(why, rate * SuspicionRules.DistanceFactor(distance, guard.SightRange));
        }

        foreach (var camera in Cameras)
        {
            if (Agent.IsVisible && !isDark && camera.Covers(place) && Map.IsClear(place.Floor, camera.Place.X, place.X, _doorIsOpen))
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
            UpdateAlarm(dt);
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
            // Only the alarms before the last paper cost the star: the last one is unavoidable.
            _alarms += Phase == MissionPhase.Leaving ? 0 : 1;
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

    private void UpdateAlarm(float dt)
    {
        if (HeadStartLeft > 0f)
        {
            HeadStartLeft = MathF.Max(0f, HeadStartLeft - dt);
            if (HeadStartLeft <= 0f)
            {
                LockDown();
            }

            return;
        }

        Agent.WantedLeft = Agent.WantedLeft > 0f ? WantedSeconds : 0f;
        var place = Agent.Body.Place;
        var onCamera = Agent.IsVisible && !IsDark(place) && Cameras.Any(camera => camera.Covers(place) && Map.IsClear(place.Floor, camera.Place.X, place.X, _doorIsOpen));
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

        if (Hunter is not null
            && (Hunter.SeesAgent || (Hunter.KnowsHidingPlace && Agent.HidingIn is not null))
            && IsTouching(Hunter.Body, place, CaptureDistance))
        {
            End(EndCause.CaughtBySpy);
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
        SpotKind.Desk or SpotKind.Safe => !_searched.Contains(spot),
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
        Result = new MissionResult(cause, ElapsedSeconds, Rules.ParSeconds, _alarms, PapersTaken, Rules.Papers, Staff[_spyIndex].Name);
        _events.Publish(new MissionEnded(Result));
    }
}
