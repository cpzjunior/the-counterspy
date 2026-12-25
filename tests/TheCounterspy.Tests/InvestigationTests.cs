using System;
using System.Linq;
using TheCounterspy.Core.Investigation;
using TheCounterspy.Core.People;
using Xunit;

namespace TheCounterspy.Tests;

public class InvestigationTests
{
    [Fact]
    public void Traits_know_their_kind()
    {
        Assert.Equal(TraitKind.Hair, TraitCatalog.KindOf(Trait.HairGray));
        Assert.Equal(TraitKind.Accessory, TraitCatalog.KindOf(Trait.AccessoryGlasses));
        Assert.Equal(TraitKind.Habit, TraitCatalog.KindOf(Trait.HabitWhistling));
        Assert.All(TraitCatalog.Kinds, kind => Assert.All(TraitCatalog.ValuesOf(kind), trait => Assert.StartsWith(kind.ToString(), trait.ToString())));
    }

    [Fact]
    public void Every_case_has_exactly_one_solution()
    {
        // Every size the contracts and the quick mission can ask for.
        foreach (var suspects in Enumerable.Range(CaseFile.MinSuspects, CaseFile.MaxSuspects - CaseFile.MinSuspects + 1))
        {
            foreach (var trueClues in Enumerable.Range(2, 3))
            {
                foreach (var planted in new[] { 0, 1 })
                {
                    for (var seed = 0; seed < 100; seed++)
                    {
                        var file = CaseFile.Create(suspects, trueClues, planted, new Random(seed));
                        var evidence = file.Clues.Select(clue => clue.Trait).ToArray();
                        var fitting = Enumerable.Range(0, suspects).Where(i => CaseFile.Fits(file.Suspects[i], evidence, planted)).ToArray();

                        Assert.Equal(new[] { file.SpyIndex }, fitting);
                        Assert.Equal(trueClues + planted, file.Clues.Count);
                    }
                }
            }
        }
    }

    [Fact]
    public void Without_planted_evidence_every_clue_matters()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var file = CaseFile.Create(6, 4, 0, new Random(seed));
            foreach (var skipped in file.Clues)
            {
                var evidence = file.Clues.Where(clue => clue != skipped).Select(clue => clue.Trait).ToArray();

                Assert.True(file.Suspects.Count(person => CaseFile.Fits(person, evidence, 0)) > 1);
            }
        }
    }

    [Fact]
    public void A_planted_clue_contradicts_an_honest_one()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var file = CaseFile.Create(8, 4, 1, new Random(seed));
            var lie = file.Clues.Single(clue => clue.IsPlanted);

            Assert.NotEqual(lie.Trait, file.Suspects[file.SpyIndex][TraitCatalog.KindOf(lie.Trait)]);
            Assert.Contains(file.Clues, clue => !clue.IsPlanted && TraitCatalog.KindOf(clue.Trait) == TraitCatalog.KindOf(lie.Trait));
        }
    }

    [Fact]
    public void The_dossier_only_crosses_out_people_it_has_observed()
    {
        var file = CaseFile.Create(4, 2, 0, new Random(3));
        var dossier = new Dossier(file);
        foreach (var clue in file.Clues)
        {
            dossier.Add(clue);
        }

        Assert.Equal(SuspectStatus.Unknown, dossier.StatusOf(0));
        Assert.Null(dossier.OnlySuspectLeft);

        for (var i = 0; i < 4; i++)
        {
            dossier.Observe(i);
        }

        Assert.True(dossier.HasAllClues);
        Assert.Equal(file.SpyIndex, dossier.OnlySuspectLeft);
        Assert.Equal(3, Enumerable.Range(0, 4).Count(i => dossier.StatusOf(i) == SuspectStatus.Cleared));
    }
}
