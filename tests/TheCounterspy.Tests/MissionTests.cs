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
    public void Office_clothes_make_searching_look_like_work()
    {
        var conduct = Innocent with { Outfit = Outfit.Office, Zone = Zone.Office, IsTampering = true };

        Assert.Equal(0f, SuspicionRules.Judge(conduct, 100f).PerSecond);
        Assert.True(SuspicionRules.Judge(conduct with { Outfit = Outfit.Cleaner }, 100f).PerSecond > 0f);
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
    public void Searching_the_desk_takes_time_and_finds_the_clue()
    {
        var events = new EventBus();
        var found = new List<ClueFound>();
        events.Subscribe<ClueFound>(found.Add);
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet, events: events);

        mission.Use(5);
        mission.Run(AgentCommand.None, Mission.SearchSeconds / 2f);
        Assert.Empty(found);

        mission.Run(AgentCommand.None, Mission.SearchSeconds);
        Assert.Single(found);
        Assert.True(mission.Dossier.HasAllClues);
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
        Assert.False(mission.Dossier.HasAllClues);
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
    public void Standing_near_a_suspect_fills_the_dossier()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);
        mission.Agent.Body.Teleport(mission.Staff[0].Body.Place);

        mission.Run(AgentCommand.None, Mission.ObserveSeconds + 0.2f);

        Assert.True(mission.Dossier.IsObserved(0));
    }

    [Fact]
    public void Accusing_the_spy_and_reaching_the_exit_completes_the_mission()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);

        Accuse(mission, mission.Case.SpyIndex);
        Assert.Equal(MissionPhase.Leaving, mission.Phase);

        mission.Run(new AgentCommand(-1f), 20f);
        Assert.Equal(EndCause.Completed, mission.Result!.Cause);
        Assert.Equal(MissionResult.MaxStars, mission.Result.Stars);
    }

    [Fact]
    public void The_exit_does_nothing_before_the_spy_is_exposed()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);

        mission.Run(AgentCommand.None, 3f);

        Assert.Equal(MissionPhase.Investigating, mission.Phase);
    }

    [Fact]
    public void Two_wrong_accusations_blow_the_cover()
    {
        var mission = TestBuildings.Create(TestBuildings.Floor(Room), TestBuildings.Quiet);
        var innocent = (mission.Case.SpyIndex + 1) % mission.Staff.Count;

        Accuse(mission, innocent);
        Assert.Equal(1, mission.MistakesLeft);
        Assert.Null(mission.Result);

        Accuse(mission, innocent);
        Assert.Equal(EndCause.CoverBlown, mission.Result!.Cause);
        Assert.Equal(0, mission.Result.Stars);
    }

    [Fact]
    public void A_fleeing_spy_must_be_caught()
    {
        var rules = TestBuildings.Quiet with { SpyFlees = true };
        var caught = TestBuildings.Create(TestBuildings.Floor(Room), rules);
        Accuse(caught, caught.Case.SpyIndex);
        Assert.Equal(MissionPhase.Pursuit, caught.Phase);
        caught.Run(new AgentCommand(-1f, Run: true), 8f);
        Assert.NotEqual(EndCause.SpyEscaped, caught.Result?.Cause);

        var lost = TestBuildings.Create(TestBuildings.Floor(Room), rules);
        Accuse(lost, lost.Case.SpyIndex);
        lost.Run(AgentCommand.None, 30f);
        Assert.Equal(EndCause.SpyEscaped, lost.Result!.Cause);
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
        Assert.Equal(first.Case.SpyIndex, second.Case.SpyIndex);
    }

    [Fact]
    public void Every_quick_mission_can_be_created()
    {
        foreach (var contract in ContractCatalog.All)
        {
            for (var suspects = 4; suspects <= 8; suspects++)
            {
                var quick = new QuickMissionSettings { Contract = contract.Id, Suspects = suspects, PlantedClue = true, IsDark = true, Guards = GuardLevel.Alert };

                Assert.Equal(suspects, TestBuildings.Create(contract.CreateMap(), quick.ToRules(contract), suspects).Staff.Count);
            }
        }
    }

    private static void Accuse(Mission mission, int index)
    {
        // Several suspects may stand together: keep trying until the right one is the nearest.
        for (var i = 0; i < 60 * 60 && mission.SuspectInReach != index; i++)
        {
            mission.Update(TestBuildings.Step, AgentCommand.None);
            mission.Agent.Body.Teleport(mission.Staff[index].Body.Place);
        }

        var before = (mission.Phase, mission.MistakesLeft);
        for (var i = 0; i < 60 * 5 && before == (mission.Phase, mission.MistakesLeft); i++)
        {
            mission.Agent.Body.Teleport(mission.Staff[index].Body.Place);
            mission.Update(TestBuildings.Step, new AgentCommand(0f, Accuse: mission.Agent.Action == AgentAction.None && mission.SuspectInReach == index));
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
        mission.Agent.Body.Teleport(new Place(0, 700f));

        mission.Run(AgentCommand.None, 40f);

        Assert.Null(mission.Result);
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
        var guard = mission.Guards[0].Body;
        guard.Facing = 1;
        mission.Agent.Body.Teleport(guard.Place with { X = guard.Place.X + 150f });
        mission.Run(AgentCommand.None, 0.5f);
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
        var perfect = new MissionResult(EndCause.Completed, 50f, 80f, 0, 0, 2, 2);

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

        var update = campaign.Record(ContractId.Startup, new MissionResult(EndCause.Completed, 500f, 80f, 2, 0, 2, 2));

        Assert.Equal(new[] { ContractId.Agency }, update.Unlocked);
    }

    [Fact]
    public void A_failed_mission_gives_nothing()
    {
        var result = new MissionResult(EndCause.Captured, 10f, 80f, 0, 0, 2, 2);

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
