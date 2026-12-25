using System;

namespace TheCounterspy.Core.Building;

/// <summary>
/// An elevator car. It answers calls, carries the agent one floor at a time, and hides whoever
/// is inside while it moves.
/// </summary>
public sealed class Elevator
{
    /// <summary>Speed, in floors per second.</summary>
    public const float FloorsPerSecond = 1.25f;

    private int _target;

    /// <summary>Creates a car parked at a floor.</summary>
    /// <param name="x">Horizontal position of the shaft.</param>
    /// <param name="lowest">Lowest floor served.</param>
    /// <param name="highest">Highest floor served.</param>
    /// <param name="start">Where the car waits.</param>
    public Elevator(float x, int lowest, int highest, int start)
    {
        X = x;
        Lowest = lowest;
        Highest = highest;
        _target = Math.Clamp(start, lowest, highest);
        Level = _target;
    }

    /// <summary>Horizontal position of the shaft.</summary>
    public float X { get; }

    /// <summary>Lowest floor served.</summary>
    public int Lowest { get; }

    /// <summary>Highest floor served.</summary>
    public int Highest { get; }

    /// <summary>Height of the car, in floors; whole numbers mean it is aligned with a floor.</summary>
    public float Level { get; private set; }

    /// <summary>True while between floors, with the doors closed.</summary>
    public bool IsMoving => Level != _target;

    /// <summary>The floor the car is at (or nearest to).</summary>
    public int Floor => (int)MathF.Round(Level);

    /// <summary>True if the car is stopped at a floor with the doors open.</summary>
    /// <param name="floor">Which floor.</param>
    public bool IsAt(int floor) => !IsMoving && _target == floor;

    /// <summary>Sends the car to a floor. Ignored while it is moving, so a ride is never hijacked.</summary>
    /// <param name="floor">Where to go; clamped to the floors served.</param>
    public void Send(int floor)
    {
        if (!IsMoving)
        {
            _target = Math.Clamp(floor, Lowest, Highest);
        }
    }

    /// <summary>Moves the car.</summary>
    /// <param name="deltaSeconds">Step duration.</param>
    public void Update(float deltaSeconds)
    {
        var step = FloorsPerSecond * deltaSeconds;
        Level = MathF.Abs(_target - Level) <= step ? _target : Level + MathF.Sign(_target - Level) * step;
    }
}
