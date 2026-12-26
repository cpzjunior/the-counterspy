using System;
using Microsoft.Xna.Framework.Input;
using TheCounterspy.Core;
using TheCounterspy.Core.Controllers;

namespace TheCounterspy.Input;

/// <summary>
/// The player's controller. Keyboard, gamepad and touch work at the same time: whichever is used
/// moves the agent, so a gamepad plugged in halfway through a mission just works.
/// </summary>
public sealed class PlayerController : IAgentController
{
    private const float DeadZone = 0.3f;

    /// <summary>A stick must point clearly up or down to use the stairs, not by accident while walking.</summary>
    private const float VerticalDeadZone = 0.65f;

    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public PlayerController(InputState input)
    {
        _input = input;
    }

    /// <summary>The fingers, whose stick is also drawn.</summary>
    public AgentTouch Touch { get; } = new();

    /// <inheritdoc />
    public AgentCommand GetCommand(Mission mission, float deltaSeconds)
    {
        var touch = Touch.Read(_input.Touches, deltaSeconds);
        if (_input.UsingTouch)
        {
            return touch;
        }

        var move = Axis(Keys.Left, Keys.A, Buttons.DPadLeft, Keys.Right, Keys.D, Buttons.DPadRight);
        var vertical = Axis(Keys.Down, Keys.S, Buttons.DPadDown, Keys.Up, Keys.W, Buttons.DPadUp);
        var stick = _input.Pad.ThumbSticks.Left;
        if (move == 0f && MathF.Abs(stick.X) > DeadZone)
        {
            move = stick.X;
        }

        if (vertical == 0f && MathF.Abs(stick.Y) > VerticalDeadZone)
        {
            vertical = MathF.Sign(stick.Y);
            move = 0f;
        }

        var run = _input.IsDown(Keys.LeftShift) || _input.IsDown(Keys.RightShift)
            || _input.IsDown(Buttons.RightShoulder) || _input.IsDown(Buttons.RightTrigger);
        return new AgentCommand(move, run, (int)vertical, _input.Interact, _input.Noise);
    }

    private float Axis(Keys low, Keys lowAlternative, Buttons lowButton, Keys high, Keys highAlternative, Buttons highButton)
    {
        var value = 0f;
        if (_input.IsDown(low) || _input.IsDown(lowAlternative) || _input.IsDown(lowButton))
        {
            value -= 1f;
        }

        if (_input.IsDown(high) || _input.IsDown(highAlternative) || _input.IsDown(highButton))
        {
            value += 1f;
        }

        return value;
    }
}
