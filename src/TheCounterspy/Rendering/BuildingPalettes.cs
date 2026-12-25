using Microsoft.Xna.Framework;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.Contracts;

namespace TheCounterspy.Rendering;

/// <summary>Colors of one building. Each contract keeps its own look whatever the menu theme.</summary>
/// <param name="SkyTop">Sky above.</param>
/// <param name="SkyBottom">Sky at the horizon.</param>
/// <param name="Skyline">Buildings in the distance.</param>
/// <param name="Facade">Outer walls, roof and slabs.</param>
/// <param name="FacadeEdge">Light edge of the walls.</param>
/// <param name="Wall">Paint of the rooms, before the tint of the zone.</param>
/// <param name="Furniture">Desks, lockers and door frames.</param>
public sealed record BuildingPalette(
    Color SkyTop,
    Color SkyBottom,
    Color Skyline,
    Color Facade,
    Color FacadeEdge,
    Color Wall,
    Color Furniture);

/// <summary>The palette of every building and the colors of the zones.</summary>
public static class BuildingPalettes
{
    /// <summary>Palette of a contract.</summary>
    /// <param name="contract">Which contract.</param>
    public static BuildingPalette Get(ContractId contract) => contract switch
    {
        ContractId.Agency => new BuildingPalette(
            new Color(60, 36, 82), new Color(214, 112, 98), new Color(70, 42, 86), new Color(84, 54, 72),
            new Color(146, 98, 116), new Color(232, 214, 200), new Color(134, 90, 78)),
        ContractId.Bank => new BuildingPalette(
            new Color(28, 54, 78), new Color(124, 162, 170), new Color(52, 82, 102), new Color(86, 82, 72),
            new Color(150, 144, 124), new Color(222, 214, 190), new Color(110, 78, 52)),
        ContractId.Laboratory => new BuildingPalette(
            new Color(10, 34, 50), new Color(44, 110, 122), new Color(20, 56, 72), new Color(70, 88, 98),
            new Color(130, 156, 168), new Color(214, 226, 230), new Color(108, 126, 138)),
        ContractId.Tower => new BuildingPalette(
            new Color(12, 14, 40), new Color(66, 58, 120), new Color(26, 26, 66), new Color(48, 52, 82),
            new Color(100, 108, 156), new Color(198, 202, 220), new Color(84, 80, 112)),
        ContractId.Headquarters => new BuildingPalette(
            new Color(6, 8, 16), new Color(30, 34, 52), new Color(14, 16, 28), new Color(44, 44, 52),
            new Color(92, 92, 104), new Color(150, 152, 164), new Color(80, 72, 70)),
        _ => new BuildingPalette(
            new Color(86, 150, 206), new Color(214, 232, 236), new Color(150, 186, 210), new Color(92, 104, 120),
            new Color(160, 174, 188), new Color(240, 234, 220), new Color(176, 130, 86)),
    };

    /// <summary>Signature color of a zone: the stripe under the ceiling and the badge of the legend.</summary>
    /// <param name="zone">Which zone.</param>
    public static Color ZoneColor(Zone zone) => zone switch
    {
        Zone.Office => new Color(40, 150, 120),
        Zone.Tech => new Color(60, 110, 210),
        Zone.Security => new Color(204, 58, 62),
        _ => new Color(136, 140, 148),
    };
}
