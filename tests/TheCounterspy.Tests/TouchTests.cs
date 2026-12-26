using System;
using TheCounterspy.Core;
using TheCounterspy.Input;
using TheCounterspy.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace TheCounterspy.Tests;

public class AgentTouchTests
{
    private const float Frame = 1f / 60f;
    private static readonly Vector2 Left = new(250f, 450f);
    private static readonly Vector2 Right = new(1000f, 450f);

    private readonly AgentTouch _touch = new();

    private AgentCommand Read(params TouchPoint[] touches) => _touch.Read(touches, Frame);

    [Theory]
    [InlineData(40f, 5f, 1f, 0)]
    [InlineData(-40f, 20f, -1f, 0)]
    [InlineData(10f, -50f, 0f, 1)]
    [InlineData(-10f, 50f, 0f, -1)]
    [InlineData(5f, 5f, 0f, 0)]
    public void The_left_thumb_walks_and_uses_the_stairs(float x, float y, float move, int vertical)
    {
        Read(new TouchPoint(1, true, Left));

        var command = Read(new TouchPoint(1, false, Left + new Vector2(x, y)));

        Assert.Equal(new AgentCommand(move, Vertical: vertical), command);
    }

    [Fact]
    public void A_tap_on_the_right_uses_once_and_does_not_run()
    {
        Assert.Equal(AgentCommand.None, Read(new TouchPoint(1, true, Right)));
        Assert.Equal(AgentCommand.None, Read(new TouchPoint(1, false, Right)));
        Assert.True(Read().Interact);
        Assert.False(Read().Interact);
    }

    [Fact]
    public void Holding_the_right_side_runs_and_does_not_use()
    {
        Read(new TouchPoint(1, true, Right));

        Assert.True(_touch.Read(new[] { new TouchPoint(1, false, Right) }, AgentTouch.TapSeconds + Frame).Run);
        Assert.Equal(AgentCommand.None, Read());
    }

    [Fact]
    public void Both_thumbs_work_together()
    {
        Read(new TouchPoint(1, true, Left), new TouchPoint(2, true, Right));

        var command = _touch.Read(new[] { new TouchPoint(1, false, Left + new Vector2(50f, 0f)), new TouchPoint(2, false, Right) }, 0.3f);

        Assert.Equal(new AgentCommand(1f, Run: true), command);
    }

    [Fact]
    public void The_noise_button_makes_one_noise_and_does_not_use()
    {
        var button = TouchLayout.Noise.Center.ToVector2();

        Assert.Equal(new AgentCommand(0f, Noise: true), Read(new TouchPoint(1, true, button)));
        Assert.Equal(AgentCommand.None, Read(new TouchPoint(1, false, button)));
        Assert.Equal(AgentCommand.None, Read());
    }

    [Fact]
    public void The_pause_button_does_not_use()
    {
        Read(new TouchPoint(1, true, TouchLayout.Pause));

        Assert.Equal(AgentCommand.None, Read());
        Assert.False(TouchLayout.IsOnNoise(TouchLayout.Pause));
    }
}

public class TouchStickTests
{
    private static readonly Vector2 Start = new(300f, 400f);

    private readonly TouchStick _stick = new(TouchLayout.IsOnStick);

    private Vector2 Read(Vector2 position, bool started = false, int id = 1) =>
        _stick.Read(new[] { new TouchPoint(id, started, position) });

    [Fact]
    public void It_is_born_under_the_finger_and_a_trembling_finger_does_not_turn()
    {
        Assert.Equal(Vector2.Zero, Read(Start, started: true));
        Assert.Equal(Start, _stick.Center);
        Assert.Equal(Vector2.Zero, Read(Start + new Vector2(10f, -8f)));
        Assert.Equal(new Vector2(0.5f, 0f), Read(Start + new Vector2(TouchStick.Radius / 2f, 0f)));
    }

    [Fact]
    public void Turning_back_answers_at_once_however_far_the_finger_went()
    {
        Read(Start, started: true);
        Assert.Equal(1f, Read(Start + new Vector2(250f, 0f)).X, 3);

        Assert.True(Read(Start + new Vector2(250f - TouchStick.Radius - TouchStick.DeadZone - 1f, 0f)).X < 0f);
    }
}

public class TouchMenuButtonTests
{
    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(TouchLayout.RowsStart + TouchLayout.MenuRoom, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}
