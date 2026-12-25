using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Building;

/// <summary>Who is supposed to be in a part of the building.</summary>
public enum Zone
{
    /// <summary>Lobby and corridors: anyone may be here.</summary>
    Public,

    /// <summary>Offices: employees and cleaners.</summary>
    Office,

    /// <summary>Laboratories and server rooms: technicians.</summary>
    Tech,

    /// <summary>Vaults and security rooms: guards only.</summary>
    Security,
}

/// <summary>What can be done at a <see cref="Spot"/>.</summary>
public enum SpotKind
{
    /// <summary>A desk or cabinet to search; it may hold a paper.</summary>
    Desk,

    /// <summary>A locker to hide in.</summary>
    Locker,

    /// <summary>A clothes rack with a disguise.</summary>
    Rack,

    /// <summary>The light switch of a room.</summary>
    Switch,

    /// <summary>A safe: slow and noisy to open, but it always holds a paper.</summary>
    Safe,
}

/// <summary>A point of the building: a floor (0 is the ground floor) and a horizontal position.</summary>
/// <param name="Floor">Floor number, from the ground up.</param>
/// <param name="X">Distance from the left edge of the building, in arena pixels.</param>
public readonly record struct Place(int Floor, float X);

/// <summary>Something fixed the agent can use.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Place">Where it stands.</param>
/// <param name="Outfit">The disguise it holds; only meaningful for racks.</param>
/// <param name="AlwaysHasPaper">True if a paper is always here instead of being drawn.</param>
public sealed record Spot(SpotKind Kind, Place Place, Outfit Outfit = Outfit.Visitor, bool AlwaysHasPaper = false);

/// <summary>One floor of a building, written as two strings of <see cref="BuildingMap.Columns"/> characters.</summary>
/// <param name="Layout">What stands in each cell (legend in <see cref="BuildingMap.Parse"/>).</param>
/// <param name="Zones">Zone of each cell: P, O, T or S.</param>
public sealed record FloorPlan(string Layout, string Zones);

/// <summary>
/// The unchanging part of a building: walls, doors, stairs, elevators and furniture, seen from
/// the side. What changes during a mission (open doors, moving elevators) lives in <see cref="Mission"/>.
/// </summary>
public sealed class BuildingMap
{
    /// <summary>Cells per floor.</summary>
    public const int Columns = 32;

    /// <summary>Width of a cell, in arena pixels.</summary>
    public const float CellSize = 40f;

    /// <summary>Width of the building, in arena pixels.</summary>
    public const float Width = Columns * CellSize;

    /// <summary>Half the width of a person: how close to a wall anyone can stand.</summary>
    public const float BodyRadius = 12f;

    private readonly bool[,] _walls;
    private readonly Zone[,] _zones;

    private BuildingMap(int floors)
    {
        Floors = floors;
        _walls = new bool[floors, Columns];
        _zones = new Zone[floors, Columns];
    }

    /// <summary>Number of floors.</summary>
    public int Floors { get; }

    /// <summary>The street door: where the agent comes in and must get out.</summary>
    public Place Exit { get; private set; }

    /// <summary>Doors. They block the view while closed.</summary>
    public List<Place> Doors { get; } = new();

    /// <summary>Stair landings. Landings in the same column of neighboring floors are connected.</summary>
    public List<Place> Stairs { get; } = new();

    /// <summary>Elevator doors: one entry per floor a shaft serves.</summary>
    public List<Place> ElevatorStops { get; } = new();

    /// <summary>Desks, lockers and racks.</summary>
    public List<Spot> Spots { get; } = new();

    /// <summary>Where cameras hang.</summary>
    public List<Place> Cameras { get; } = new();

    /// <summary>Where guards may start.</summary>
    public List<Place> GuardStarts { get; } = new();

    /// <summary>Where employees may start.</summary>
    public List<Place> StaffStarts { get; } = new();

    /// <summary>
    /// Builds a map from text, top floor first, as it looks on paper. Typos fail loudly here
    /// instead of becoming strange levels.
    /// </summary>
    /// <remarks>
    /// Legend: <c>#</c> wall, <c>.</c> floor, <c>D</c> door, <c>S</c> stairs, <c>L</c> elevator,
    /// <c>k</c> desk, <c>K</c> desk that always holds a paper, <c>X</c> safe, <c>C</c> locker, <c>E</c> exit, <c>V</c> camera, <c>g</c> guard,
    /// <c>e</c> employee, and the racks <c>j</c> (cleaner), <c>o</c> (office), <c>t</c>
    /// (technician) and <c>s</c> (guard uniform). <c>i</c> is a light switch.
    /// </remarks>
    /// <param name="plans">The floors, top first.</param>
    public static BuildingMap Parse(IReadOnlyList<FloorPlan> plans)
    {
        var map = new BuildingMap(plans.Count);
        var exits = 0;
        for (var row = 0; row < plans.Count; row++)
        {
            var floor = plans.Count - 1 - row;
            var plan = plans[row];
            if (plan.Layout.Length != Columns || plan.Zones.Length != Columns)
            {
                throw new FormatException($"Floor {floor}: expected {Columns} characters, got {plan.Layout.Length} and {plan.Zones.Length}.");
            }

            for (var column = 0; column < Columns; column++)
            {
                map._zones[floor, column] = ParseZone(plan.Zones[column]);
                var place = new Place(floor, CenterOf(column));
                switch (plan.Layout[column])
                {
                    case '#': map._walls[floor, column] = true; break;
                    case '.': break;
                    case 'D': map.Doors.Add(place); break;
                    case 'S': map.Stairs.Add(place); break;
                    case 'L': map.ElevatorStops.Add(place); break;
                    case 'k': map.Spots.Add(new Spot(SpotKind.Desk, place)); break;
                    case 'K': map.Spots.Add(new Spot(SpotKind.Desk, place, AlwaysHasPaper: true)); break;
                    case 'X': map.Spots.Add(new Spot(SpotKind.Safe, place, AlwaysHasPaper: true)); break;
                    case 'C': map.Spots.Add(new Spot(SpotKind.Locker, place)); break;
                    case 'j': map.Spots.Add(new Spot(SpotKind.Rack, place, Outfit.Cleaner)); break;
                    case 'o': map.Spots.Add(new Spot(SpotKind.Rack, place, Outfit.Office)); break;
                    case 't': map.Spots.Add(new Spot(SpotKind.Rack, place, Outfit.Technician)); break;
                    case 's': map.Spots.Add(new Spot(SpotKind.Rack, place, Outfit.Guard)); break;
                    case 'i': map.Spots.Add(new Spot(SpotKind.Switch, place)); break;
                    case 'V': map.Cameras.Add(place); break;
                    case 'g': map.GuardStarts.Add(place); break;
                    case 'e': map.StaffStarts.Add(place); break;
                    case 'E': map.Exit = place; exits++; break;
                    default: throw new FormatException($"Floor {floor}, column {column}: unknown character '{plan.Layout[column]}'.");
                }
            }

            if (!map._walls[floor, 0] || !map._walls[floor, Columns - 1])
            {
                throw new FormatException($"Floor {floor}: both ends must be walls.");
            }
        }

        if (exits != 1)
        {
            throw new FormatException($"A building needs exactly one exit, found {exits}.");
        }

        return map;
    }

    /// <summary>Center of a column, in arena pixels.</summary>
    /// <param name="column">Column index.</param>
    public static float CenterOf(int column) => (column + 0.5f) * CellSize;

    /// <summary>Column that contains a position (clamped to the building).</summary>
    /// <param name="x">Horizontal position.</param>
    public static int ColumnOf(float x) => Math.Clamp((int)(x / CellSize), 0, Columns - 1);

    /// <summary>True if a cell is solid wall.</summary>
    /// <param name="floor">Floor.</param>
    /// <param name="column">Column.</param>
    public bool IsWall(int floor, int column) => _walls[floor, column];

    /// <summary>Zone of a cell.</summary>
    /// <param name="floor">Floor.</param>
    /// <param name="column">Column.</param>
    public Zone ZoneOf(int floor, int column) => _zones[floor, column];

    /// <summary>Zone at a place.</summary>
    /// <param name="place">Where.</param>
    public Zone ZoneAt(Place place) => _zones[place.Floor, ColumnOf(place.X)];

    /// <summary>The stretch between the two nearest walls: everything reachable without changing floor.</summary>
    /// <param name="place">Any walkable place.</param>
    /// <returns>Lowest and highest position a person can stand at.</returns>
    public (float Left, float Right) SpanAt(Place place)
    {
        var column = ColumnOf(place.X);
        var left = column;
        while (left > 0 && !_walls[place.Floor, left - 1])
        {
            left--;
        }

        var right = column;
        while (right < Columns - 1 && !_walls[place.Floor, right + 1])
        {
            right++;
        }

        return (left * CellSize + BodyRadius, (right + 1) * CellSize - BodyRadius);
    }

    /// <summary>The room around a place: the stretch between the nearest walls or doors, open or not.</summary>
    /// <param name="place">Any walkable place.</param>
    /// <returns>Left and right edges of the room.</returns>
    public (float Left, float Right) RoomAt(Place place)
    {
        var (left, right) = SpanAt(place);
        left -= BodyRadius;
        right += BodyRadius;
        foreach (var door in Doors.Where(door => door.Floor == place.Floor))
        {
            if (door.X <= place.X)
            {
                left = MathF.Max(left, door.X);
            }
            else
            {
                right = MathF.Min(right, door.X);
            }
        }

        return (left, right);
    }

    /// <summary>Moves along a floor, stopping at walls.</summary>
    /// <param name="from">Start.</param>
    /// <param name="deltaX">Distance to move.</param>
    public float Walk(Place from, float deltaX)
    {
        var (left, right) = SpanAt(from);
        return Math.Clamp(from.X + deltaX, left, right);
    }

    /// <summary>True if stairs lead from a landing up (1) or down (-1).</summary>
    /// <param name="landing">A stair landing.</param>
    /// <param name="direction">1 for up, -1 for down.</param>
    public bool StairsLead(Place landing, int direction) => Stairs.Contains(landing with { Floor = landing.Floor + direction });

    /// <summary>
    /// True if nothing blocks the view between two points of a floor: no wall and no closed door.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="from">First position.</param>
    /// <param name="to">Second position.</param>
    /// <param name="doorIsOpen">State of each door, in the order of <see cref="Doors"/>.</param>
    public bool IsClear(int floor, float from, float to, IReadOnlyList<bool> doorIsOpen)
    {
        var left = MathF.Min(from, to);
        var right = MathF.Max(from, to);
        for (var column = ColumnOf(left); column <= ColumnOf(right); column++)
        {
            if (_walls[floor, column])
            {
                return false;
            }
        }

        for (var i = 0; i < Doors.Count; i++)
        {
            if (Doors[i].Floor == floor && !doorIsOpen[i] && Doors[i].X > left && Doors[i].X < right)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>How far one can see along a floor before a wall or a closed door.</summary>
    /// <param name="from">Position of the eyes.</param>
    /// <param name="facing">1 for right, -1 for left.</param>
    /// <param name="range">Longest distance of interest.</param>
    /// <param name="doorIsOpen">State of each door.</param>
    /// <returns>Position where the view ends.</returns>
    public float SightEnd(Place from, int facing, float range, IReadOnlyList<bool> doorIsOpen)
    {
        var (left, right) = SpanAt(from);
        var end = Math.Clamp(from.X + facing * range, left - BodyRadius, right + BodyRadius);
        for (var i = 0; i < Doors.Count; i++)
        {
            var door = Doors[i];
            var ahead = (door.X - from.X) * facing;
            if (door.Floor == from.Floor && !doorIsOpen[i] && ahead > 0f && ahead < MathF.Abs(end - from.X))
            {
                end = door.X;
            }
        }

        return end;
    }

    /// <summary>Everything that can hold a paper: desks and safes.</summary>
    public IEnumerable<Spot> PaperSpots => Spots.Where(spot => spot.Kind is SpotKind.Desk or SpotKind.Safe);

    /// <summary>Spots of a kind.</summary>
    /// <param name="kind">Which kind.</param>
    public IEnumerable<Spot> SpotsOf(SpotKind kind) => Spots.Where(spot => spot.Kind == kind);

    private static Zone ParseZone(char character) => character switch
    {
        'P' => Zone.Public,
        'O' => Zone.Office,
        'T' => Zone.Tech,
        'S' => Zone.Security,
        _ => throw new FormatException($"Unknown zone '{character}'."),
    };
}
