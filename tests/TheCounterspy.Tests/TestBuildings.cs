using System.Linq;
using TheCounterspy.Core;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Events;

namespace TheCounterspy.Tests;

/// <summary>Tiny buildings where a test controls everything that matters.</summary>
internal static class TestBuildings
{
    public const float Step = 1f / 60f;

    private const string AllPublic = "PPPPPPPPPPPPPPPPPPPPPPPPPPPPPPPP";

    /// <summary>Rules without guards, for tests about anything else.</summary>
    public static MissionRules Quiet { get; } = new() { Suspects = 4, TrueClues = 1, Guards = 0, StaffRoamChance = 0f };

    /// <summary>One floor; the layout must have 32 characters.</summary>
    public static BuildingMap Floor(string layout, string? zones = null) => BuildingMap.Parse(new FloorPlan[] { new(layout, zones ?? AllPublic) });

    /// <summary>Several public floors, top first.</summary>
    public static BuildingMap Floors(params string[] layouts) => BuildingMap.Parse(layouts.Select(layout => new FloorPlan(layout, AllPublic)).ToArray());

    /// <summary>Repeats a command for some seconds.</summary>
    public static void Run(this Mission mission, AgentCommand command, float seconds)
    {
        for (var time = 0f; time < seconds && mission.Phase != MissionPhase.Over; time += Step)
        {
            mission.Update(Step, command);
        }
    }

    /// <summary>Puts the agent in a column and uses what is there.</summary>
    public static void Use(this Mission mission, int column, int floor = 0)
    {
        mission.Agent.Body.Teleport(new Place(floor, BuildingMap.CenterOf(column)));
        mission.Update(Step, new AgentCommand(0f, Interact: true));
    }

    public static Mission Create(BuildingMap map, MissionRules rules, int seed = 1, EventBus? events = null) => new(map, rules, events ?? new EventBus(), seed);
}
