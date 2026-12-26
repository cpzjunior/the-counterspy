using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core;
using TheCounterspy.Rendering;
using Microsoft.Xna.Framework;

namespace TheCounterspy.Input;

/// <summary>
/// Turns fingers into commands. The left thumb is a stick; the right one, anywhere on its half,
/// uses what is within reach with a tap and runs while it stays down. Running looks suspicious,
/// so it needs a gesture of its own and can't happen by pushing the stick too far.
/// Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class AgentTouch
{
    /// <summary>Longest touch that still counts as a tap; from then on the agent runs.</summary>
    public const float TapSeconds = 0.22f;

    /// <summary>The stick must point clearly up or down to use the stairs, not by accident while walking.</summary>
    private const float VerticalDeadZone = 0.55f;

    private int? _actionFinger;
    private float _actionSeconds;

    /// <summary>The stick, which is also drawn.</summary>
    public TouchStick Stick { get; } = new(TouchLayout.IsOnStick);

    /// <summary>Reads the fingers of one frame.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public AgentCommand Read(IReadOnlyList<TouchPoint> touches, float deltaSeconds)
    {
        var push = Stick.Read(touches);
        var climbs = MathF.Abs(push.Y) > VerticalDeadZone && MathF.Abs(push.Y) > MathF.Abs(push.X);

        // Full speed at any push, like a key. Screen Y grows downward; the building's floors, upward.
        var move = climbs ? 0f : MathF.Sign(push.X);
        var vertical = climbs ? -MathF.Sign(push.Y) : 0;

        var interact = false;
        if (_actionFinger is { } id && !touches.Any(touch => touch.Id == id && !touch.Started))
        {
            interact = _actionSeconds <= TapSeconds;
            _actionFinger = null;
        }

        _actionSeconds += deltaSeconds;
        if (_actionFinger is null && touches.Where(touch => touch.Started && TouchLayout.IsOnActions(touch.Position)).ToArray() is [var first, ..])
        {
            _actionFinger = first.Id;
            _actionSeconds = 0f;
        }

        var run = _actionFinger is not null && _actionSeconds > TapSeconds;
        var noise = touches.Any(touch => touch.Started && TouchLayout.IsOnNoise(touch.Position));
        return new AgentCommand(move, run, vertical, interact, noise);
    }
}
