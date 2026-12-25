using System;
using System.Collections.Generic;
using System.Linq;

namespace TheCounterspy.Core.Building;

/// <summary>The next thing to do on the way to a place.</summary>
/// <param name="X">Walk to this position on the current floor.</param>
/// <param name="StairDirection">Then take the stairs up (1) or down (-1); 0 when the destination is on this stretch.</param>
/// <param name="Distance">Length of the whole route, with stairs counted as walking.</param>
public readonly record struct RouteStep(float X, int StairDirection, float Distance);

/// <summary>
/// Finds the shortest way through the building on foot. Seen from the side, a building is a
/// tiny graph: the only choices are which stairs to take. So instead of searching a grid, the
/// distances between all stair landings are computed once (Floyd-Warshall) and every question
/// is answered by trying each pair of landings.
/// </summary>
/// <remarks>
/// Elevators are normally left out on purpose: guards and employees use the stairs, which makes
/// the elevator the agent's way to shake them off. Only the spy's routes include them.
/// </remarks>
public sealed class Navigator
{
    /// <summary>What a flight of stairs costs, as pixels of walking.</summary>
    public const float StairCost = 110f;

    private readonly BuildingMap _map;
    private readonly List<Place> _landings;
    private readonly float[,] _distance;
    private readonly int[,] _next;

    /// <summary>Prepares the routes of a building.</summary>
    /// <param name="map">The building.</param>
    /// <param name="withElevators">True to use elevators like another flight of stairs.</param>
    public Navigator(BuildingMap map, bool withElevators = false)
    {
        _map = map;
        _landings = withElevators ? map.Stairs.Concat(map.ElevatorStops).ToList() : map.Stairs;
        var count = _landings.Count;
        _distance = new float[count, count];
        _next = new int[count, count];
        for (var a = 0; a < count; a++)
        {
            for (var b = 0; b < count; b++)
            {
                _distance[a, b] = DirectDistance(_landings[a], _landings[b]);
                _next[a, b] = b;
            }
        }

        for (var middle = 0; middle < count; middle++)
        {
            for (var a = 0; a < count; a++)
            {
                for (var b = 0; b < count; b++)
                {
                    var through = _distance[a, middle] + _distance[middle, b];
                    if (through < _distance[a, b])
                    {
                        _distance[a, b] = through;
                        _next[a, b] = _next[a, middle];
                    }
                }
            }
        }
    }

    /// <summary>First step of the shortest route, or null if there is no way on foot.</summary>
    /// <param name="from">Start.</param>
    /// <param name="to">Destination.</param>
    public RouteStep? NextStep(Place from, Place to)
    {
        if (SameSpan(from, to))
        {
            return new RouteStep(to.X, 0, MathF.Abs(to.X - from.X));
        }

        var best = float.PositiveInfinity;
        var first = -1;
        var last = -1;
        for (var a = 0; a < _landings.Count; a++)
        {
            if (!SameSpan(from, _landings[a]))
            {
                continue;
            }

            for (var b = 0; b < _landings.Count; b++)
            {
                if (!SameSpan(to, _landings[b]))
                {
                    continue;
                }

                var total = MathF.Abs(from.X - _landings[a].X) + _distance[a, b] + MathF.Abs(to.X - _landings[b].X);
                if (total < best)
                {
                    best = total;
                    first = a;
                    last = b;
                }
            }
        }

        if (first < 0)
        {
            return null;
        }

        // The route may pass other landings of this floor before it leaves the floor.
        var current = first;
        while (_landings[_next[current, last]].Floor == from.Floor)
        {
            current = _next[current, last];
        }

        var direction = _landings[_next[current, last]].Floor - from.Floor;
        return new RouteStep(_landings[current].X, direction, best);
    }

    /// <summary>Length of the shortest route; infinite if there is none.</summary>
    /// <param name="from">Start.</param>
    /// <param name="to">Destination.</param>
    public float Distance(Place from, Place to) => NextStep(from, to)?.Distance ?? float.PositiveInfinity;

    private bool SameSpan(Place a, Place b)
    {
        if (a.Floor != b.Floor)
        {
            return false;
        }

        var (left, right) = _map.SpanAt(a);
        return b.X >= left - BuildingMap.BodyRadius && b.X <= right + BuildingMap.BodyRadius;
    }

    private float DirectDistance(Place a, Place b)
    {
        if (SameSpan(a, b))
        {
            return MathF.Abs(a.X - b.X);
        }

        return a.X == b.X && Math.Abs(a.Floor - b.Floor) == 1 ? StairCost : float.PositiveInfinity;
    }
}
