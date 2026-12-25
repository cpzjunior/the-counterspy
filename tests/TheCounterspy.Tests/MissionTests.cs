using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.Events;
using TheCounterspy.Core.People;
using TheCounterspy.Settings;
using Xunit;

namespace TheCounterspy.Tests;

public class SuspicionTests
{
    private static readonly Conduct Innocent = new(Outfit.Visitor, Zone.Public, false, false, false);

    [Fact]
    public void Walking_where_the_outfit_belongs_is_never_suspicious()
    {
        foreach (var outfit in Enum.GetValues<Outfit>())
        {
            foreach (var zone in OutfitCatalog.Get(outfit).Clearance)
            {
                Assert.Equal(SuspicionReason.None, SuspicionRules.Judge(Innocent with { Outfit = outfit, Zone = zone }, 200f).Reason);
            }
        }
    }

    [Fact]
    public void Each_kind_of_odd_conduct_has_its_reason()
    {
        Assert.Equal(SuspicionReason.Trespassing, SuspicionRules.Judge(Innocent with { Zone = Zone.Office }, 200f).Reason);
        Assert.Equal(SuspicionReason.Running, SuspicionRules.Judge(Innocent with { IsRunning = true }, 200f).Reason);
        Assert.Equal(SuspicionReason.Tampering, SuspicionRules.Judge(Innocent with { IsTampering = true }, 200f).Reason);
        Assert.Equal(SuspicionReason.Wanted, SuspicionRules.Judge(Innocent with { IsWanted = true }, 200f).Reason);
    }

    [Fact]
    public void Office_clothes_make_searching_look_less_odd()
    {
        var conduct = Innocent with { Outfit = Outfit.Office, Zone = Zone.Office, IsTampering = true };

        Assert.True(SuspicionRules.Judge(conduct, 100f).PerSecond < SuspicionRules.Judge(conduct with { Outfit = Outfit.Cleaner }, 100f).PerSecond);
    }

    [Fact]
    public void A_guard_uniform_fails_up_close_but_not_on_camera()
    {
        var conduct = Innocent with { Outfit = Outfit.Guard, Zone = Zone.Security };

        Assert.Equal(SuspicionReason.Impostor, SuspicionRules.Judge(conduct, 40f).Reason);
        Assert.Equal(SuspicionReason.None, SuspicionRules.Judge(conduct, 150f).Reason);
        Assert.Equal(SuspicionReason.None, SuspicionRules.Judge(conduct, null).Reason);
    }

    [Fact]
    public void Distance_makes_observers_less_sure()
    {
        Assert.True(SuspicionRules.DistanceFactor(20f, 240f) > SuspicionRules.DistanceFactor(220f, 240f));
    }
}

public class MissionTests
{
    /// <summary>Exit, a desk, a locker, a rack and a door; staff on the far right.</summary>
    private const string Room = "#E...k...C...o......D.....e....#";

    [Fact]
    public void Searching_the_desk_takes_time_and_finds_the_paper()
    {
        var events = new EventBus();
        var found = new List<PaperTaken>();
        events.Subscribe<PaperTaken>(found.Add);
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet, events: events);

        mission.Use(5);
        mission.Run(AgentCommand.None, Mission.SearchSeconds / 2f);
        Assert.Empty(found);

        mission.Run(AgentCommand.None, Mission.SearchSeconds);
        Assert.Single(found);
        Assert.Equal(MissionPhase.Leaving, mission.Phase);
        Assert.Null(mission.SpotInReach);
    }

    [Fact]
    public void Walking_away_cancels_the_search()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);

        mission.Use(5);
        mission.Run(AgentCommand.None, 1f);
        mission.Run(new AgentCommand(1f), 0.1f);
        mission.Run(AgentCommand.None, Mission.SearchSeconds);

        Assert.Equal(AgentAction.None, mission.Agent.Action);
        Assert.Equal(0, mission.PapersTaken);
    }

    [Fact]
    public void A_rack_changes_the_outfit()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);

        mission.Use(13);
        mission.Run(AgentCommand.None, Mission.ChangeSeconds + 0.1f);

        Assert.Equal(Outfit.Office, mission.Agent.Outfit);
    }

    [Fact]
    public void Nobody_sees_the_agent_in_a_locker()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);

        mission.Use(9);
        Assert.False(mission.Agent.IsVisible);

        mission.Run(AgentCommand.None, 0.2f);
        mission.Update(TestBuildings.Step, new AgentCommand(0f, Interact: true));
        Assert.True(mission.Agent.IsVisible);
    }

    [Fact]
    public void Stairs_take_one_flight_per_press()
    {
        var map = TestBuildings.Floors(
            "#....S.......................k.#",
            "#....S.........................#",
            "#E...S.......................e.#");
        var mission = TestBuildings.Create(map, TestBuildings.Quiet);
        mission.Agent.Body.Teleport(map.Stairs.Single(stairs => stairs.Floor == 0));

        mission.Run(new AgentCommand(0f, Vertical: 1), Walker.StairSeconds * 3f);
        Assert.Equal(1, mission.Agent.Body.Place.Floor);

        mission.Run(AgentCommand.None, 0.1f);
        mission.Run(new AgentCommand(0f, Vertical: 1), 0.5f);
        Assert.Equal(2, mission.Agent.Body.Place.Floor);
    }

    [Fact]
    public void Holding_up_at_the_elevator_rides_to_the_top_out_of_sight()
    {
        var map = TestBuildings.Floors(
            "#....L.......................k.#",
            "#....L.........................#",
            "#E...L.......................e.#");
        var mission = TestBuildings.Create(map, TestBuildings.Quiet);
        mission.Agent.Body.Teleport(new Place(0, BuildingMap.CenterOf(5)));

        mission.Run(new AgentCommand(0f, Vertical: 1), 0.3f);
        Assert.False(mission.Agent.IsVisible);

        mission.Run(new AgentCommand(0f, Vertical: 1), 3f);
        Assert.Equal(2, mission.Agent.Body.Place.Floor);
        Assert.True(mission.Agent.IsVisible);

        mission.Run(new AgentCommand(1f), 0.5f);
        Assert.Null(mission.Agent.Riding);
    }

    [Fact]
    public void An_elevator_on_another_floor_comes_when_called()
    {
        var map = TestBuildings.Floors(
            "#....L.......................k.#",
            "#E...L.......................e.#");
        var mission = TestBuildings.Create(map, TestBuildings.Quiet);
        mission.Agent.Body.Teleport(new Place(1, BuildingMap.CenterOf(5)));

        mission.Run(new AgentCommand(0f, Vertical: -1), 3f);

        Assert.Equal(0, mission.Agent.Body.Place.Floor);
    }

    [Fact]
    public void Same_seed_and_commands_replay_the_same_mission()
    {
        var contract = ContractCatalog.Get(ContractId.Bank);
        var first = TestBuildings.Create(contract.CreateMap(), contract.Rules, 42);
        var second = TestBuildings.Create(contract.CreateMap(), contract.Rules, 42);

        first.Run(new AgentCommand(0.5f), 30f);
        second.Run(new AgentCommand(0.5f), 30f);

        Assert.Equal(first.Guards.Select(guard => guard.Body.Place), second.Guards.Select(guard => guard.Body.Place));
        Assert.Equal(first.Staff.Select(person => person.Body.Place), second.Staff.Select(person => person.Body.Place));
        Assert.Equal(first.Staff.Select(person => person.Name), second.Staff.Select(person => person.Name));
    }

    [Fact]
    public void Every_quick_mission_can_be_created()
    {
        foreach (var contract in ContractCatalog.All)
        {
            for (var papers = QuickMissionSettings.MinPapers; papers <= QuickMissionSettings.MaxPapers; papers++)
            {
                var quick = new QuickMissionSettings { Contract = contract.Id, Papers = papers, IsDark = true, Guards = GuardLevel.Alert };

                Assert.Equal(papers, TestBuildings.Create(contract.CreateMap(), quick.ToRules(contract), papers).Rules.Papers);
            }
        }
    }
}

public class GuardTests
{
    /// <summary>A long restricted corridor with one guard and a locker near the exit.</summary>
    private const string Corridor = "#E.C.....g.................e..k#";
    private const string Restricted = "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS";
    private static readonly MissionRules OneGuard = TestBuildings.Quiet with { Guards = 1 };

    [Fact]
    public void Trespassing_in_view_raises_the_alarm_and_ends_in_capture()
    {
        var events = new EventBus();
        var alarms = 0;
        events.Subscribe<AlarmRaised>(_ => alarms++);
        var mission = TestBuildings.Create(TestBuildings.Floor(Corridor, Restricted), OneGuard, events: events);
        var guard = mission.Guards[0].Body;
        mission.Agent.Body.Teleport(guard.Place with { X = guard.Place.X + 120f });

        mission.Run(AgentCommand.None, 40f);

        Assert.Equal(EndCause.Captured, mission.Result!.Cause);
        Assert.Equal(1, alarms);
    }

    [Fact]
    public void The_right_outfit_in_the_same_place_goes_unnoticed()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Corridor), OneGuard);

        Watch(mission, 150f, 5f);

        Assert.True(mission.Guards[0].SeesAgent);
        Assert.Equal(0f, mission.Suspicion);
    }

    [Fact]
    public void Guards_do_not_see_behind_them_nor_through_closed_doors()
    {
        var map = TestBuildings.Floor("#E............D............e..k#");
        var guard = new Guard(GuardCatalog.Get(GuardKind.Officer), new Place(0, 480f), new Random(1));
        guard.Body.Facing = 1;

        Assert.True(guard.CanSee(map, new[] { false }, new Place(0, 540f)));
        Assert.False(guard.CanSee(map, new[] { false }, new Place(0, 420f)));
        Assert.False(guard.CanSee(map, new[] { false }, new Place(0, 640f)));
        Assert.True(guard.CanSee(map, new[] { true }, new Place(0, 640f)));
    }

    [Fact]
    public void Suspicion_fades_out_of_sight()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Corridor, Restricted), OneGuard);
        Watch(mission, 150f, 0.5f);
        var peak = mission.Suspicion;
        Assert.True(peak > 0f);

        mission.Use(3);
        mission.Run(AgentCommand.None, 4f);

        Assert.True(mission.Suspicion < peak);
    }

    [Fact]
    public void Guards_give_up_when_the_agent_hides_unseen()
    {
        var events = new EventBus();
        var ended = 0;
        events.Subscribe<AlarmEnded>(_ => ended++);
        var mission = TestBuildings.Create(TestBuildings.Floor(Corridor, Restricted), OneGuard, events: events);
        var guard = mission.Guards[0].Body;
        guard.Facing = 1;
        mission.Agent.Body.Teleport(guard.Place with { X = guard.Place.X + 100f });
        for (var i = 0; i < 60 * 20 && !mission.IsAlarm; i++)
        {
            mission.Update(TestBuildings.Step, AgentCommand.None);
        }

        Assert.True(mission.IsAlarm);

        // Out of the guard's sight for one step, then into the locker.
        mission.Agent.Body.Teleport(new Place(0, BuildingMap.CenterOf(3)));
        guard.Teleport(new Place(0, 900f));
        guard.Facing = 1;
        mission.Update(TestBuildings.Step, AgentCommand.None);
        mission.Use(3);
        mission.Run(AgentCommand.None, 25f);

        Assert.Null(mission.Result);
        Assert.Equal(1, ended);
    }

    /// <summary>Keeps the guard looking at the agent from a fixed distance.</summary>
    private static void Watch(Mission mission, float distance, float seconds)
    {
        var guard = mission.Guards[0].Body;
        for (var time = 0f; time < seconds; time += TestBuildings.Step)
        {
            guard.Teleport(new Place(0, 500f));
            guard.Facing = 1;
            mission.Agent.Body.Teleport(new Place(0, 500f + distance));
            mission.Update(TestBuildings.Step, AgentCommand.None);
        }
    }

    [Fact]
    public void Running_away_beats_every_guard()
    {
        Assert.All(Enum.GetValues<GuardKind>(), kind => Assert.True(GuardCatalog.Get(kind).RunSpeed < Agent.RunSpeed));
    }
}

public class ProgressTests
{
    [Fact]
    public void Only_better_results_add_stars()
    {
        var campaign = new CampaignProgress();
        var perfect = new MissionResult(EndCause.Completed, 50f, 80f, 0, 2, 2, "Ana");

        Assert.Equal(3, campaign.Record(ContractId.Startup, perfect).NewStars);
        Assert.Equal(0, campaign.Record(ContractId.Startup, perfect with { Alarms = 1, Seconds = 90f }).NewStars);
        Assert.Equal(3, campaign.TotalStars);
        Assert.Equal(50f, campaign.RecordOf(ContractId.Startup).BestSeconds);
    }

    [Fact]
    public void Stars_unlock_contracts()
    {
        var campaign = new CampaignProgress();
        Assert.True(campaign.IsUnlocked(ContractId.Startup));
        Assert.False(campaign.IsUnlocked(ContractId.Agency));

        var update = campaign.Record(ContractId.Startup, new MissionResult(EndCause.Completed, 500f, 80f, 2, 2, 2, "Ana"));

        Assert.Equal(new[] { ContractId.Agency }, update.Unlocked);
    }

    [Fact]
    public void A_failed_mission_gives_nothing()
    {
        var result = new MissionResult(EndCause.Captured, 10f, 80f, 0, 2, 2, "Ana");

        Assert.Equal(0, result.Stars);
        Assert.Equal(0f, Recorded(result).BestSeconds);
    }

    [Fact]
    public void Sanitize_repairs_impossible_values()
    {
        var campaign = new CampaignProgress();
        campaign.Records[ContractId.Startup] = new ContractRecord { Stars = 99, BestSeconds = float.NaN, Completed = 4, Attempts = 1 };
        campaign.Records[(ContractId)77] = new ContractRecord();

        campaign.Sanitize();

        var record = Assert.Single(campaign.Records).Value;
        Assert.Equal((3, 0f, 4), (record.Stars, record.BestSeconds, record.Attempts));
    }

    private static ContractRecord Recorded(MissionResult result)
    {
        var campaign = new CampaignProgress();
        campaign.Record(ContractId.Startup, result);
        return campaign.RecordOf(ContractId.Startup);
    }
}

/// <summary>Papers, pressure and the lockdown, plus the tools to survive them.</summary>
public class LockdownTests
{
    private static readonly MissionRules OneGuard = TestBuildings.Quiet with { Guards = 1 };
    private static readonly MissionRules TwoGuards = TestBuildings.Quiet with { Guards = 2 };

    private static readonly float HeadStart = TestBuildings.Quiet.HeadStartSeconds;

    /// <summary>Exit, one desk, a locker and guards far away; the staff is behind a wall.</summary>
    private const string OneDesk = "#E..k...C.S...........gg...#..e#";

    [Fact]
    public void The_last_paper_locks_the_building_down_after_a_head_start()
    {
        var events = new EventBus();
        var alarms = 0;
        events.Subscribe<AlarmRaised>(_ => alarms++);
        var mission = Create(TwoGuards, OneDesk, events);
        TakePaper(mission, 4);

        Assert.Equal(MissionPhase.Leaving, mission.Phase);
        Assert.True(mission.IsAlarm);
        Assert.True(mission.HeadStartLeft > 0f);
        Assert.False(mission.IsExitWatched);

        mission.Run(AgentCommand.None, 0.1f);
        mission.Use(8);
        mission.Run(AgentCommand.None, HeadStart);
        Assert.True(mission.IsExitWatched);
        Assert.Equal(0, alarms);
    }

    [Fact]
    public void The_guard_at_the_exit_always_leaves_in_the_end()
    {
        var mission = Create(TwoGuards, OneDesk);
        TakePaper(mission, 4);
        mission.Use(8);

        mission.Run(AgentCommand.None, HeadStart + Mission.ExitWatchSeconds + 1f);

        Assert.Null(mission.Result);
        Assert.False(mission.IsExitWatched);
        Assert.False(mission.IsAlarm);
    }

    [Fact]
    public void A_noise_lures_the_guard_away_from_the_exit()
    {
        var mission = Create(TwoGuards, OneDesk);
        TakePaper(mission, 4);
        mission.Use(8);
        mission.Run(AgentCommand.None, HeadStart + 8f);
        var guard = mission.Guards.Single(guard => guard.State == GuardState.Guarding);

        mission.Update(TestBuildings.Step, new AgentCommand(0f, Interact: true));
        mission.Update(TestBuildings.Step, new AgentCommand(0f, Noise: true));

        Assert.NotEqual(GuardState.Guarding, guard.State);
        Assert.True(mission.NoiseCooldownLeft > 0f);
    }

    [Fact]
    public void Getting_out_with_the_papers_completes_the_mission_without_a_trace()
    {
        var mission = Create(TestBuildings.Quiet, OneDesk);
        TakePaper(mission, 4);
        mission.Run(new AgentCommand(-1f), 10f);

        Assert.Equal(EndCause.Completed, mission.Result!.Cause);
        Assert.True(mission.Result.GhostStar);
    }

    [Fact]
    public void The_exit_does_nothing_before_the_last_paper()
    {
        var mission = Create(TestBuildings.Quiet, OneDesk);

        mission.Run(AgentCommand.None, 3f);

        Assert.Equal(MissionPhase.Stealing, mission.Phase);
    }

    [Fact]
    public void A_lone_guard_hunts_instead_of_watching_the_exit()
    {
        var mission = Create(OneGuard, OneDesk);
        TakePaper(mission, 4);
        mission.Use(8);

        mission.Run(AgentCommand.None, HeadStart + 0.2f);

        Assert.False(mission.IsExitWatched);
        Assert.Equal(GuardState.Chase, mission.Guards[0].State);
    }

    [Fact]
    public void A_safe_remembers_its_progress_and_clicks_loudly()
    {
        var events = new EventBus();
        var clicks = 0;
        events.Subscribe<NoiseMade>(noise => clicks += noise.IsSafe ? 1 : 0);
        var mission = Create(TestBuildings.Quiet, "#E..X...C.S................#..e#", events);

        mission.Use(4);
        mission.Run(AgentCommand.None, Mission.CrackSeconds * 0.6f);
        mission.Run(new AgentCommand(1f), 0.05f);
        var safe = mission.Map.SpotsOf(SpotKind.Safe).Single();
        Assert.InRange(mission.SafeProgress(safe), 0.5f, 0.7f);
        Assert.True(clicks >= 1);

        mission.Use(4);
        mission.Run(AgentCommand.None, Mission.CrackSeconds * 0.5f);
        Assert.Equal(1, mission.PapersTaken);
    }

    [Fact]
    public void Fixed_papers_are_always_where_the_map_says()
    {
        var map = TestBuildings.Floor("#E..k.k.k..K..k..k.........X.e.#");
        for (var seed = 0; seed < 30; seed++)
        {
            var mission = TestBuildings.Create(map, TestBuildings.Quiet with { Papers = 2 }, seed);
            mission.Use(11);
            mission.Run(AgentCommand.None, Mission.SearchSeconds + 0.1f);

            Assert.Equal(1, mission.PapersTaken);
        }
    }

    [Fact]
    public void A_camera_sees_nothing_in_a_dark_room()
    {
        var map = TestBuildings.Floor("#E..i.V.....k................e.#", new string('S', BuildingMap.Columns));
        var lit = TestBuildings.Create(map, TestBuildings.Quiet);
        var dark = TestBuildings.Create(map, TestBuildings.Quiet);
        dark.Use(4);
        foreach (var mission in new[] { lit, dark })
        {
            mission.Agent.Body.Teleport(new Place(0, BuildingMap.CenterOf(6)));
            mission.Run(AgentCommand.None, SecurityCamera.PeriodSeconds);
        }

        Assert.True(lit.IsAlarm || lit.Suspicion > 0f);
        Assert.Equal(0f, dark.Suspicion);
    }

    [Fact]
    public void The_spy_hunts_after_the_last_paper_and_catches_who_stands_still()
    {
        var events = new EventBus();
        var revealed = 0;
        events.Subscribe<SpyRevealed>(_ => revealed++);
        var mission = Create(TestBuildings.Quiet with { SpyHunts = true }, "#E..k...C.S...................e#", events);
        Assert.Null(mission.Hunter);
        TakePaper(mission, 4);

        mission.Run(AgentCommand.None, 30f);

        Assert.Equal(1, revealed);
        Assert.Equal(EndCause.CaughtBySpy, mission.Result!.Cause);
    }

    [Fact]
    public void The_spy_does_not_find_an_agent_who_hid_in_time()
    {
        var mission = Create(TestBuildings.Quiet with { SpyHunts = true }, "#E..k...C.S...................e#");
        TakePaper(mission, 4);
        mission.Use(8);

        mission.Run(AgentCommand.None, 60f);

        Assert.Null(mission.Result);
    }

    [Fact]
    public void The_spy_is_faster_than_guards_and_slower_than_the_agent()
    {
        Assert.All(Enum.GetValues<GuardKind>(), kind => Assert.True(GuardCatalog.Get(kind).RunSpeed < SpyHunter.RunSpeed));
        Assert.True(SpyHunter.RunSpeed < Agent.RunSpeed);
    }

    [Fact]
    public void Guards_get_sharper_with_each_paper()
    {
        var guard = new Guard(GuardCatalog.Get(GuardKind.Officer), new Place(0, 500f), new Random(1));
        var before = guard.SightRange;

        guard.Pressure = 2;

        Assert.True(guard.SightRange > before);
    }

    [Fact]
    public void A_disguise_fails_slowly_up_close_only()
    {
        var conduct = new Conduct(Outfit.Office, Zone.Office, false, false, false);

        Assert.Equal(SuspicionReason.CloseLook, SuspicionRules.Judge(conduct, 60f).Reason);
        Assert.Equal(SuspicionReason.None, SuspicionRules.Judge(conduct, 150f).Reason);
        Assert.True(SuspicionRules.Judge(conduct with { IsTampering = true }, 150f).PerSecond > 0f);
    }

    [Fact]
    public void An_employee_who_sees_the_search_calls_a_guard()
    {
        var events = new EventBus();
        var calls = 0;
        events.Subscribe<WitnessCalled>(_ => calls++);
        var mission = Create(OneGuard, "#E..k..........#...g......S...e#", events, 3);
        var witness = mission.Staff[0].Body;

        mission.Use(4);
        for (var i = 0; i < 60; i++)
        {
            witness.Teleport(new Place(0, BuildingMap.CenterOf(6)));
            witness.Facing = -1;
            mission.Update(TestBuildings.Step, AgentCommand.None);
        }

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Darkness_shortens_the_view_only_inside_the_room()
    {
        var mission = Create(TestBuildings.Quiet, "#E....i.......D...........k..e.#");
        mission.Use(6);

        Assert.True(mission.IsDark(new Place(0, BuildingMap.CenterOf(2))));
        Assert.False(mission.IsDark(new Place(0, BuildingMap.CenterOf(20))));

        var guard = new Guard(GuardCatalog.Get(GuardKind.Officer), new Place(0, 300f), new Random(1));
        guard.Body.Facing = 1;
        Assert.True(guard.CanSee(mission.Map, mission.DoorIsOpen, new Place(0, 450f)));
        Assert.False(guard.CanSee(mission.Map, mission.DoorIsOpen, new Place(0, 450f), isDark: true));
        Assert.True(guard.CanSee(mission.Map, mission.DoorIsOpen, new Place(0, 340f), isDark: true));
    }

    [Fact]
    public void A_guard_comes_to_turn_the_light_back_on()
    {
        var mission = Create(OneGuard, "#E.C..i.......D.....g.....k..e.#");
        mission.Use(6);
        Assert.Single(mission.DarkRooms);

        mission.Run(AgentCommand.None, 0.1f);
        mission.Use(3);
        mission.Run(AgentCommand.None, Mission.DarkSeconds + 15f);

        Assert.Empty(mission.DarkRooms);
    }

    [Fact]
    public void Every_desk_and_safe_has_a_way_to_disappear()
    {
        // The head start must be enough to reach stairs, an elevator or a locker.
        foreach (var contract in ContractCatalog.All)
        {
            var map = contract.CreateMap();
            var navigator = new Navigator(map);
            foreach (var desk in map.PaperSpots)
            {
                var refuge = map.SpotsOf(SpotKind.Locker).Select(spot => spot.Place).Concat(map.Stairs).Concat(map.ElevatorStops).Min(place => navigator.Distance(desk.Place, place));

                Assert.True(refuge <= Agent.RunSpeed * contract.Rules.HeadStartSeconds, $"{contract.Id}: {desk.Place} is a dead end.");
            }
        }
    }

    private static Mission Create(MissionRules rules, string floor, EventBus? events = null, int seed = 1) =>
        TestBuildings.Create(TestBuildings.Floor(floor), rules, seed, events);

    private static void TakePaper(Mission mission, int column)
    {
        mission.Use(column);
        mission.Run(AgentCommand.None, Mission.SearchSeconds + 0.05f);
    }
}
