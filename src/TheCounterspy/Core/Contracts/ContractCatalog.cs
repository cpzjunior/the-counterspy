using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Contracts;

/// <summary>The contracts of the campaign, in story order.</summary>
public enum ContractId
{
    /// <summary>A small startup: learn to search and to accuse.</summary>
    Startup,

    /// <summary>An advertising agency: disguises and restricted areas.</summary>
    Agency,

    /// <summary>A bank: elevators and more guards.</summary>
    Bank,

    /// <summary>A laboratory: cameras.</summary>
    Laboratory,

    /// <summary>A corporate tower: planted evidence.</summary>
    Tower,

    /// <summary>The spies' own headquarters: darkness, and a spy who runs.</summary>
    Headquarters,
}

/// <summary>A contract: a building, its rules and what it takes to be offered it.</summary>
/// <param name="Id">Which contract.</param>
/// <param name="StarsToUnlock">Total stars needed.</param>
/// <param name="Rules">Numbers of the mission.</param>
/// <param name="Floors">The building, top floor first.</param>
public sealed record ContractDefinition(ContractId Id, int StarsToUnlock, MissionRules Rules, IReadOnlyList<FloorPlan> Floors)
{
    /// <summary>Builds the map of the contract.</summary>
    public BuildingMap CreateMap() => BuildingMap.Parse(Floors);
}

/// <summary>Every contract as data. A new one is a new entry here plus its texts.</summary>
public static class ContractCatalog
{
    /// <summary>The contracts, in story order.</summary>
    public static IReadOnlyList<ContractDefinition> All { get; } = new[]
    {
        new ContractDefinition(
            ContractId.Startup,
            0,
            new MissionRules
            {
                Suspects = 4,
                TrueClues = 2,
                Guards = 1,
                GuardKind = GuardKind.Rookie,
                SuspicionFactor = 0.5f,
                StaffRoamChance = 0f,
                MaxWrongAccusations = 3,
                ParSeconds = 90f,
            },
            new FloorPlan[]
            {
                new("#..k...e..S...D...e...S..k..C..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
                new("#.C..e....S..k.D....g.S..e..k..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
                new("#E........S....C..D...S....e...#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Agency,
            1,
            new MissionRules
            {
                Suspects = 5,
                TrueClues = 3,
                Guards = 2,
                GuardKind = GuardKind.Officer,
                SuspicionFactor = 0.85f,
                StaffRoamChance = 0f,
                ParSeconds = 120f,
            },
            new FloorPlan[]
            {
                new("#..k.e..D..S...C.D..e..k.D.k.e.#", "OOOOOOOOOPPPPPPPPPOOOOOOOOOOOOOO"),
                new("#.o..e.D...S..k..g.D..e.S..C.k.#", "OOOOOOOOPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E....g....S.C..D....j..S...e..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Bank,
            3,
            new MissionRules
            {
                Suspects = 6,
                TrueClues = 3,
                Guards = 3,
                GuardKind = GuardKind.Officer,
                ParSeconds = 140f,
            },
            new FloorPlan[]
            {
                new("#.k..S.D..e..k.L..D.g..k..D.C..#", "OOOOOOOOOOOOOOOOOOOSSSSSSSSSSSSS"),
                new("#.s..S.Ce..D...L.g..D..e..S..k.#", "OOOOOOOOOOOOPPPPPPPPPOOOOOOOOOOO"),
                new("#.o..S..k.D.e..L...D..k...S.e..#", "PPPPPPPPPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E...S.....D...L..g..D...C..e..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Laboratory,
            5,
            new MissionRules
            {
                Suspects = 6,
                TrueClues = 4,
                Guards = 3,
                GuardKind = GuardKind.Officer,
                ParSeconds = 170f,
            },
            new FloorPlan[]
            {
                new("#.kS..e.D..V..k.S..D..k.e..DL.C#", "TTTTTTTTTTTTTTTTTTTTTTTTTTTTPPPP"),
                new("#..S.k.D..e..g..S.C..D..V.k.L.e#", "TTTTTTTTOOOOOOOOOOOOOOTTTTTTTTTT"),
                new("#.CS..e.D.k..V..S..g.D..t...L.k#", "PPPPPPPPPOOOOOOOOOOOOOOOOOOOOOOO"),
                new("#E.S....D..o..C...g...D..e..L..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Tower,
            8,
            new MissionRules
            {
                Suspects = 8,
                TrueClues = 4,
                PlantedClues = 1,
                Guards = 4,
                GuardKind = GuardKind.Officer,
                ParSeconds = 220f,
            },
            new FloorPlan[]
            {
                new("#.k...D.L..e..S..D.V..k..g.D.k.#", "SSSSSSSOOOOOOOOOOOSSSSSSSSSSSSSS"),
                new("#.e..k..L...D.S..e..D.S..k..C..#", "TTTTTTTTTTTTTOOOOOOOOTTTTTTTTTTT"),
                new("#.C..s..L.D..gS...e..DS..e.V.k.#", "SSSSSSSSSSSPPPPPPPPPPPOOOOOOOOOO"),
                new("#.t...D.L....eS..k.D..S..g.e.k.#", "OOOOOOOPPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E......L...C..D..g...S..o.D.e.#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Headquarters,
            11,
            new MissionRules
            {
                Suspects = 8,
                TrueClues = 4,
                Guards = 5,
                GuardKind = GuardKind.Veteran,
                SuspicionFactor = 1.2f,
                IsDark = true,
                SpyFlees = true,
                ParSeconds = 200f,
            },
            new FloorPlan[]
            {
                new("#.k..D..e..C..D.L..D..k.ge.S.k.#", "SSSSSSTTTTTTTTTPPPPPSSSSSSSSSSSS"),
                new("#...S..k.D..e...L.g..D..e..S.C.#", "TTTTTTTTTTOOOOOOOOOOOOOOOOOOOOOO"),
                new("#.s.S..D..S.g...L..e.D..k..S.e.#", "SSSSSSSSPPPPPPPPPPPPPPTTTTTTTTTT"),
                new("#.k.S.e..DS..C..L..g.D..t..S.e.#", "OOOOOOOOOOPPPPPPPPPPPPOOOOOOOOOO"),
                new("#E..S.....D..o..L...D.g...C....#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
    };

    /// <summary>Stars in the whole campaign.</summary>
    public static int MaxStars => All.Count * MissionResult.MaxStars;

    /// <summary>Definition of a contract.</summary>
    /// <param name="id">Which contract.</param>
    public static ContractDefinition Get(ContractId id) => All.First(contract => contract.Id == id);

    /// <summary>The contract after another in story order, or null after the last.</summary>
    /// <param name="id">Which contract.</param>
    public static ContractId? Next(ContractId id) => (int)id + 1 < All.Count ? id + 1 : null;
}
