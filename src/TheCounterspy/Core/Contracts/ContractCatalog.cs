using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Contracts;

/// <summary>The contracts of the campaign, in story order.</summary>
public enum ContractId
{
    /// <summary>A small startup: learn to search, to hide and to make noise.</summary>
    Startup,

    /// <summary>An advertising agency: disguises, witnesses and light switches.</summary>
    Agency,

    /// <summary>A bank: elevators, and a paper in the vault.</summary>
    Bank,

    /// <summary>A laboratory: cameras, blind in the dark.</summary>
    Laboratory,

    /// <summary>A corporate tower: safes, slow and noisy.</summary>
    Tower,

    /// <summary>The spies' own headquarters: darkness, and a spy who hunts the agent.</summary>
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
                Staff = 4,
                Papers = 2,
                Guards = 1,
                GuardKind = GuardKind.Rookie,
                SuspicionFactor = 0.5f,
                StaffRoamChance = 0f,
                HeadStartSeconds = 5f,
                ParSeconds = 110f,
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
                Staff = 5,
                Papers = 3,
                Guards = 2,
                GuardKind = GuardKind.Officer,
                SuspicionFactor = 0.85f,
                StaffRoamChance = 0f,
                ParSeconds = 160f,
            },
            new FloorPlan[]
            {
                new("#..k.e.iD..S...C.Di.e..k.Dik.e.#", "OOOOOOOOOPPPPPPPPPOOOOOOOOOOOOOO"),
                new("#.o..eiD...S..k..g.Di.e.S..C.k.#", "OOOOOOOOPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E....g..i.S.C..Di...j..S...e..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Bank,
            3,
            new MissionRules
            {
                Staff = 6,
                Papers = 3,
                Guards = 3,
                GuardKind = GuardKind.Officer,
                SuspicionFactor = 0.75f,
                ParSeconds = 190f,
            },
            new FloorPlan[]
            {
                new("#.ki.S.Di.e..k.L..Dig..K..D.C..#", "OOOOOOOOOOOOOOOOOOOSSSSSSSSSSSSS"),
                new("#.s..S.Ce.iD.i.L.g..Di.e..S..k.#", "OOOOOOOOOOOOPPPPPPPPPOOOOOOOOOOO"),
                new("#.o..S..kiD.ei.L...Di.k...S.e..#", "PPPPPPPPPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E...S...i.D.i.L..g..Di..C..e..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Laboratory,
            5,
            new MissionRules
            {
                Staff = 6,
                Papers = 3,
                Guards = 3,
                GuardKind = GuardKind.Officer,
                SuspicionFactor = 0.75f,
                ParSeconds = 200f,
            },
            new FloorPlan[]
            {
                new("#.kS.ie.D.iV..k.S..Di.k.e..DL.C#", "TTTTTTTTTTTTTTTTTTTTTTTTTTTTPPPP"),
                new("#..S.kiD.ie..g..S.C..Di.V.k.L.e#", "TTTTTTTTOOOOOOOOOOOOOOTTTTTTTTTT"),
                new("#.CS..eiD.ki.V..S..g.Di.t...L.k#", "PPPPPPPPPOOOOOOOOOOOOOOOOOOOOOOO"),
                new("#E.S..i.D.io..C...g...Di.e..L..#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Tower,
            8,
            new MissionRules
            {
                Staff = 8,
                Papers = 4,
                Guards = 3,
                GuardKind = GuardKind.Officer,
                SuspicionFactor = 0.8f,
                ParSeconds = 260f,
            },
            new FloorPlan[]
            {
                new("#.X.i.D.L.ie..S..DiV..k.Cg.D.k.#", "SSSSSSSOOOOOOOOOOOSSSSSSSSSSSSSS"),
                new("#.e..k..L.i.D.S.ie..D.Si.X..C..#", "TTTTTTTTTTTTTOOOOOOOOTTTTTTTTTTT"),
                new("#.C.is..L.D.igS...e..DSi.e.V.k.#", "SSSSSSSSSSSPPPPPPPPPPPOOOOOOOOOO"),
                new("#.t.i.D.L.i..eS..k.Di.S..g.e.k.#", "OOOOOOOPPPPPPPPPPPPPOOOOOOOOOOOO"),
                new("#E...i..L...C..Di.g...S..o.D.e.#", "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP"),
            }),
        new ContractDefinition(
            ContractId.Headquarters,
            11,
            new MissionRules
            {
                Staff = 8,
                Papers = 3,
                Guards = 3,
                GuardKind = GuardKind.Veteran,
                SuspicionFactor = 0.85f,
                IsDark = true,
                SpyHunts = true,
                ParSeconds = 230f,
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
