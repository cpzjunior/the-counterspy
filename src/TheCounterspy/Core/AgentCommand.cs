namespace TheCounterspy.Core;

/// <summary>
/// What a controller (keyboard, gamepad or bot) wants the agent to do in one step. Controllers
/// only ask; the mission applies the same limits to all of them.
/// </summary>
/// <param name="Move">From -1 (left) to 1 (right).</param>
/// <param name="Run">True to run.</param>
/// <param name="Vertical">1 for up, -1 for down, 0 for neither; held, not tapped.</param>
/// <param name="Interact">True on the step the action button goes down.</param>
/// <param name="Accuse">True on the step the accuse button goes down.</param>
public readonly record struct AgentCommand(float Move, bool Run = false, int Vertical = 0, bool Interact = false, bool Accuse = false)
{
    /// <summary>Do nothing.</summary>
    public static AgentCommand None { get; } = new(0f);
}
