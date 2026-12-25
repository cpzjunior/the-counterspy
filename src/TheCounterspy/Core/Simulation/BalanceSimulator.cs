using System;
using System.Linq;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.Controllers;
using TheCounterspy.Core.Events;

namespace TheCounterspy.Core.Simulation;

/// <summary>Summary of many simulated missions of one bot on one contract.</summary>
/// <param name="Contract">Contract played.</param>
/// <param name="Bot">Bot profile name.</param>
/// <param name="Runs">Missions simulated.</param>
/// <param name="CompletionRate">Fraction completed (0 to 1).</param>
/// <param name="GhostRate">Fraction completed without an early alarm.</param>
/// <param name="FastRate">Fraction completed under the par time.</param>
/// <param name="AverageSeconds">Average length of the completed missions.</param>
/// <param name="Captured">Missions that ended in capture.</param>
/// <param name="CaughtBySpy">Missions where the spy caught the agent.</param>
/// <param name="TimedOut">Missions stopped at the time limit.</param>
public sealed record BalanceReport(
    ContractId Contract,
    string Bot,
    int Runs,
    double CompletionRate,
    double GhostRate,
    double FastRate,
    double AverageSeconds,
    int Captured,
    int CaughtBySpy,
    int TimedOut);

/// <summary>
/// Plays contracts with bots, without graphics, as fast as the CPU allows. Used to tune the
/// numbers: the first contract must be easy even for the weak bot, and the last one still hard
/// for the strong bot.
/// </summary>
public static class BalanceSimulator
{
    /// <summary>Simulated missions stop after this many seconds (counted as failures).</summary>
    public const float TimeLimitSeconds = 600f;

    private const float StepSeconds = 1f / 60f;

    /// <summary>Plays one mission to the end.</summary>
    /// <param name="contract">Contract to play.</param>
    /// <param name="bot">Bot profile.</param>
    /// <param name="seed">Seed of the mission and of the bot.</param>
    /// <returns>The result, or null if the time limit was reached.</returns>
    public static MissionResult? PlayOnce(ContractDefinition contract, BotProfile bot, int seed)
    {
        var mission = new Mission(contract.CreateMap(), contract.Rules, new EventBus(), seed);
        var controller = new AgentBot(bot, new Random(seed ^ 0x2F6B));
        while (mission.Phase != MissionPhase.Over && mission.ElapsedSeconds < TimeLimitSeconds)
        {
            mission.Update(StepSeconds, controller.GetCommand(mission, StepSeconds));
        }

        return mission.Result;
    }

    /// <summary>Plays many missions with consecutive seeds and summarizes them.</summary>
    /// <param name="contract">Contract to play.</param>
    /// <param name="bot">Bot profile.</param>
    /// <param name="runs">How many missions.</param>
    /// <param name="firstSeed">Seed of the first mission.</param>
    public static BalanceReport Measure(ContractDefinition contract, BotProfile bot, int runs, int firstSeed = 1)
    {
        var results = Enumerable.Range(firstSeed, runs).AsParallel().AsOrdered().Select(seed => PlayOnce(contract, bot, seed)).ToList();
        var finished = results.OfType<MissionResult>().ToList();
        var completed = finished.Where(result => result.IsCompleted).ToList();
        return new BalanceReport(
            contract.Id,
            bot.Name,
            runs,
            completed.Count / (double)runs,
            completed.Count(result => result.GhostStar) / (double)runs,
            completed.Count(result => result.FastStar) / (double)runs,
            completed.Count == 0 ? 0 : completed.Average(result => result.Seconds),
            finished.Count(result => result.Cause == EndCause.Captured),
            finished.Count(result => result.Cause == EndCause.CaughtBySpy),
            results.Count(result => result is null));
    }
}
