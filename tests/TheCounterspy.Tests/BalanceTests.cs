using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.Controllers;
using TheCounterspy.Core.Simulation;
using Xunit;

namespace TheCounterspy.Tests;

/// <summary>
/// Quick versions of the balance simulation (the full one is described in the contracts
/// chapter). They guard the difficulty curve against accidental changes: a "harmless" tweak
/// that makes the first contract hard fails here.
/// </summary>
public class BalanceTests
{
    private const int Runs = 30;

    [Fact]
    public void The_first_contract_is_easy_even_for_the_weak_bot()
    {
        var report = BalanceSimulator.Measure(ContractCatalog.Get(ContractId.Startup), BotProfile.Weak, Runs);

        Assert.True(report.CompletionRate >= 0.7, $"The weak bot completed only {report.CompletionRate:P0}.");
    }

    [Fact]
    public void Disguises_and_care_pay_off_later()
    {
        foreach (var id in new[] { ContractId.Agency, ContractId.Bank, ContractId.Laboratory, ContractId.Tower })
        {
            var contract = ContractCatalog.Get(id);
            var weak = BalanceSimulator.Measure(contract, BotProfile.Weak, Runs);
            var strong = BalanceSimulator.Measure(contract, BotProfile.Strong, Runs);

            Assert.True(strong.CompletionRate > weak.CompletionRate, $"{id}: strong {strong.CompletionRate:P0} vs weak {weak.CompletionRate:P0}.");
        }
    }

    [Fact]
    public void The_last_contract_is_still_hard_for_the_strong_bot()
    {
        var report = BalanceSimulator.Measure(ContractCatalog.Get(ContractId.Headquarters), BotProfile.Strong, Runs);

        Assert.InRange(report.CompletionRate, 0.2, 0.75);
    }

    [Fact]
    public void No_simulated_mission_gets_stuck()
    {
        foreach (var contract in ContractCatalog.All)
        {
            Assert.Equal(0, BalanceSimulator.Measure(contract, BotProfile.Medium, Runs).TimedOut);
        }
    }

    [Fact]
    public void A_simulated_mission_is_repeatable()
    {
        var contract = ContractCatalog.Get(ContractId.Agency);

        Assert.Equal(BalanceSimulator.PlayOnce(contract, BotProfile.Medium, 7), BalanceSimulator.PlayOnce(contract, BotProfile.Medium, 7));
    }
}
