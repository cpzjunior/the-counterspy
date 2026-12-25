using System;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.People;
using TheCounterspy.Settings;
using Xunit;

namespace TheCounterspy.Tests;

public class BuildingTests
{
    [Fact]
    public void A_floor_with_the_wrong_length_is_rejected()
    {
        Assert.Throws<FormatException>(() => TestBuildings.Floor("#E...#"));
    }

    [Fact]
    public void An_unknown_character_is_rejected()
    {
        Assert.Throws<FormatException>(() => TestBuildings.Floor("#E............x............e..k#"));
    }

    [Fact]
    public void Walls_stop_people_and_split_a_floor()
    {
        var map = TestBuildings.Floor("#E.............#...........e..k#");

        var (left, right) = map.SpanAt(map.Exit);

        Assert.Equal(40f + BuildingMap.BodyRadius, left);
        Assert.Equal(15 * 40f - BuildingMap.BodyRadius, right);
        Assert.Equal(right, map.Walk(map.Exit, 5000f));
    }

    [Fact]
    public void Closed_doors_block_the_view_and_open_ones_do_not()
    {
        var map = TestBuildings.Floor("#E............D...........e...k#");

        Assert.False(map.IsClear(0, 100f, 900f, new[] { false }));
        Assert.True(map.IsClear(0, 100f, 900f, new[] { true }));
        Assert.Equal(map.Doors[0].X, map.SightEnd(new Place(0, 500f), 1, 300f, new[] { false }));
    }

    [Fact]
    public void A_room_ends_at_the_nearest_wall_or_door()
    {
        var map = TestBuildings.Floor("#E...D......D............e...k.#");

        Assert.Equal((map.Doors[0].X, map.Doors[1].X), map.RoomAt(new Place(0, BuildingMap.CenterOf(8))));
        Assert.Equal(40f, map.RoomAt(map.Exit).Left);
    }

    [Fact]
    public void Navigator_changes_floors_through_the_right_stairs()
    {
        // The upper floor is split by a wall: only the stairs on the right lead to its right half.
        var map = TestBuildings.Floors(
            "#....S.........#..........S..k.#",
            "#E...S....................S..e.#");
        var navigator = new Navigator(map);

        var step = navigator.NextStep(map.Exit, new Place(1, BuildingMap.CenterOf(29)));

        Assert.Equal(new RouteStep(BuildingMap.CenterOf(26), 1, step!.Value.Distance), step);
    }

    [Fact]
    public void Only_the_routes_of_the_spy_use_elevators()
    {
        var map = TestBuildings.Floors(
            "#....L.......................k.#",
            "#E...L.......................e.#");
        var upstairs = new Place(1, 600f);

        Assert.Null(new Navigator(map).NextStep(map.Exit, upstairs));
        Assert.NotNull(new Navigator(map, withElevators: true).NextStep(map.Exit, upstairs));
    }

    [Fact]
    public void Navigator_reports_unreachable_places()
    {
        var map = TestBuildings.Floors(
            "#............................k.#",
            "#E...........................e.#");

        Assert.Null(new Navigator(map).NextStep(map.Exit, new Place(1, 200f)));
    }

    [Fact]
    public void Walker_follows_a_route_across_floors()
    {
        var building = TestBuildings.Floors(
            "#....S.......................k.#",
            "#....S.....S.................e.#",
            "#E.........S...................#");
        var navigator = new Navigator(building);
        var walker = new Walker(building.Exit);
        var target = new Place(2, 900f);

        var arrived = false;
        for (var i = 0; i < 60 * 60 && !arrived; i++)
        {
            walker.Tick(TestBuildings.Step);
            arrived = walker.GoTo(building, navigator, target, 100f, TestBuildings.Step);
        }

        Assert.True(arrived);
        Assert.Equal(2, walker.Place.Floor);
        Assert.InRange(walker.Place.X, 896f, 904f);
    }

    [Fact]
    public void Elevator_ignores_new_orders_while_moving()
    {
        var elevator = new Elevator(100f, 0, 3, 0);
        elevator.Send(2);
        elevator.Update(0.1f);
        elevator.Send(0);

        for (var i = 0; i < 300; i++)
        {
            elevator.Update(TestBuildings.Step);
        }

        Assert.True(elevator.IsAt(2));
    }
}

/// <summary>Every contract must be playable: a typo in a map is a failing test, not a strange level.</summary>
public class ContractTests
{
    public static TheoryData<ContractId> Ids => new(Enum.GetValues<ContractId>());

    [Theory]
    [MemberData(nameof(Ids))]
    public void Everything_is_reachable_on_foot(ContractId id)
    {
        var map = ContractCatalog.Get(id).CreateMap();
        var navigator = new Navigator(map);

        var places = map.Spots.Select(spot => spot.Place).Concat(map.StaffStarts).Concat(map.GuardStarts).Concat(map.ElevatorStops);

        Assert.All(places, place => Assert.True(float.IsFinite(navigator.Distance(map.Exit, place)), $"{place} is out of reach."));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void There_is_room_for_the_people_and_the_papers(ContractId id)
    {
        var contract = ContractCatalog.Get(id);
        var map = contract.CreateMap();

        Assert.True(map.GuardStarts.Count >= contract.Rules.Guards);
        // The quick mission can ask for more papers than the contract.
        Assert.True(map.PaperSpots.Count() >= Math.Max(contract.Rules.Papers, QuickMissionSettings.MaxPapers));
        Assert.True(map.PaperSpots.Count(spot => spot.AlwaysHasPaper) <= QuickMissionSettings.MinPapers);
        Assert.True(contract.Rules.Staff <= StaffRoster.MaxStaff);
        Assert.Contains(map.Spots, spot => spot.Kind == SpotKind.Locker);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Elevator_shafts_have_no_gaps(ContractId id)
    {
        foreach (var shaft in ContractCatalog.Get(id).CreateMap().ElevatorStops.GroupBy(stop => stop.X))
        {
            Assert.Equal(shaft.Count(), shaft.Max(stop => stop.Floor) - shaft.Min(stop => stop.Floor) + 1);
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Every_landing_leads_somewhere(ContractId id)
    {
        var map = ContractCatalog.Get(id).CreateMap();

        Assert.All(map.Stairs, landing => Assert.True(map.StairsLead(landing, 1) || map.StairsLead(landing, -1), $"{landing} leads nowhere."));
    }

    [Fact]
    public void Two_stars_per_contract_are_enough_to_reach_the_end()
    {
        for (var i = 0; i < ContractCatalog.All.Count; i++)
        {
            Assert.True(ContractCatalog.All[i].StarsToUnlock <= i * 2 + 1, $"{ContractCatalog.All[i].Id} asks for too many stars.");
        }

        Assert.Equal(0, ContractCatalog.All[0].StarsToUnlock);
    }
}
