namespace TheCounterspy.Core.Controllers;

/// <summary>Decides what the agent does: a person with a device, or a bot.</summary>
public interface IAgentController
{
    /// <summary>The command for the next step.</summary>
    /// <param name="mission">The mission, to look at.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    AgentCommand GetCommand(Mission mission, float deltaSeconds);
}
