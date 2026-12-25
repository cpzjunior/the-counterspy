using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheCounterspy.Core;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;
using TheCounterspy.Localization;

namespace TheCounterspy.Rendering;

/// <summary>Draws the building cut open like a doll's house: sky, rooms, doors, stairs, elevators and furniture.</summary>
public static class BuildingArt
{
    /// <summary>Text size of the zone names under the ceilings.</summary>
    internal const float ZoneTextScale = 0.38f;

    private const float DoorHeight = 78f;
    private const float StripeHeight = 16f;

    private static readonly Color Shade = new(20, 20, 30);

    /// <summary>Sky, distant buildings and street.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="palette">Colors of the building.</param>
    /// <param name="roof">Screen height of the roof; the city shows above it.</param>
    /// <param name="time">Seconds, for the blinking windows.</param>
    public static void DrawSky(Renderer renderer, BuildingPalette palette, float roof, float time)
    {
        const int bands = 16;
        for (var i = 0; i < bands; i++)
        {
            var color = Color.Lerp(palette.SkyTop, palette.SkyBottom, i / (float)(bands - 1));
            renderer.FillRect(0f, 80f + i * 40f, 1280f, 40f, color);
        }

        DrawSkyline(renderer, palette.Skyline, Color.Lerp(palette.Skyline, new Color(255, 230, 150), 0.45f), roof + 330f, time);
        renderer.FillRect(0f, BuildingLayout.GroundY, 1280f, 20f, Shade);
    }

    /// <summary>A row of buildings with some lit windows. Also used behind the menus.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="wall">Color of the buildings.</param>
    /// <param name="window">Color of the lit windows.</param>
    /// <param name="ground">Screen height of the street.</param>
    /// <param name="time">Seconds; a window changes now and then.</param>
    public static void DrawSkyline(Renderer renderer, Color wall, Color window, float ground, float time)
    {
        for (var i = 0; i < 16; i++)
        {
            // Hash instead of Random: the picture must be the same in every frame.
            var height = 180f + Hash(i, 1) % 340;
            var x = i * 84f - 20f;
            renderer.FillRect(x, ground - height, 76f, height, wall);
            for (var row = 0; row < height / 28f - 1f; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    if (Hash(i * 100 + row * 3 + column, (int)(time / 9f + Hash(row, i) % 9)) % 5 == 0)
                    {
                        renderer.FillRect(x + 12f + column * 20f, ground - height + 14f + row * 28f, 10f, 14f, window);
                    }
                }
            }
        }
    }

    /// <summary>The rooms: walls, zone stripes with their names, slabs and roof.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="map">The building.</param>
    /// <param name="layout">Where it is on screen.</param>
    /// <param name="palette">Its colors.</param>
    /// <param name="text">Translations (zone names).</param>
    public static void DrawRooms(Renderer renderer, BuildingMap map, BuildingLayout layout, BuildingPalette palette, Localizer text)
    {
        for (var floor = 0; floor < map.Floors; floor++)
        {
            var ceiling = layout.CeilingY(floor);
            var bottom = layout.FloorY(floor);
            for (var column = 0; column < BuildingMap.Columns; column++)
            {
                var x = column * BuildingMap.CellSize;
                if (map.IsWall(floor, column))
                {
                    renderer.FillRect(x, ceiling, BuildingMap.CellSize, bottom - ceiling, palette.Facade);
                    renderer.FillRect(column == 0 ? x + BuildingMap.CellSize - 4f : x, ceiling, 4f, bottom - ceiling, palette.FacadeEdge);
                    continue;
                }

                var zone = map.ZoneOf(floor, column);
                var color = BuildingPalettes.ZoneColor(zone);
                renderer.FillRect(x, ceiling, BuildingMap.CellSize, bottom - ceiling, Color.Lerp(palette.Wall, color, zone == Zone.Public ? 0.06f : 0.2f));
                renderer.FillRect(x, bottom - 14f, BuildingMap.CellSize, 14f, Color.Lerp(palette.Wall, Shade, 0.28f));
                renderer.FillRect(x, ceiling, BuildingMap.CellSize, StripeHeight, color);
            }

            DrawZoneNames(renderer, map, floor, ceiling, text);
            renderer.FillRect(0f, bottom, 1280f, BuildingLayout.Slab, palette.Facade);
            renderer.FillRect(0f, bottom, 1280f, 2f, palette.FacadeEdge);
        }

        renderer.FillRect(0f, layout.RoofY, 1280f, BuildingLayout.Slab, palette.Facade);
        renderer.FillRect(0f, layout.RoofY, 1280f, 2f, palette.FacadeEdge);
    }

    /// <summary>Doors, stairs, elevators, furniture and the exit.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="layout">Where the building is on screen.</param>
    /// <param name="palette">Its colors.</param>
    /// <param name="time">Seconds, for animation.</param>
    public static void DrawFixtures(Renderer renderer, Mission mission, BuildingLayout layout, BuildingPalette palette, float time)
    {
        var map = mission.Map;
        foreach (var stairs in map.Stairs)
        {
            DrawStairs(renderer, layout.ToScreen(stairs), map.StairsLead(stairs, 1), map.StairsLead(stairs, -1), palette);
        }

        foreach (var elevator in mission.Elevators)
        {
            for (var floor = elevator.Lowest; floor <= elevator.Highest; floor++)
            {
                DrawElevatorDoor(renderer, new Vector2(elevator.X, layout.FloorY(floor)), elevator, floor);
            }
        }

        DrawExit(renderer, layout.ToScreen(map.Exit), mission.Phase == MissionPhase.Leaving, time);
        foreach (var spot in map.Spots)
        {
            var feet = layout.ToScreen(spot.Place);
            switch (spot.Kind)
            {
                case SpotKind.Desk: DrawDesk(renderer, feet, mission.IsSearched(spot), palette, time); break;
                case SpotKind.Safe: DrawSafe(renderer, feet, mission.IsSearched(spot), mission.SafeProgress(spot), time); break;
                case SpotKind.Switch: DrawSwitch(renderer, feet, mission.IsDark(spot.Place)); break;
                case SpotKind.Locker: DrawLocker(renderer, feet, mission.Agent.HidingIn == spot); break;
                default: DrawRack(renderer, feet, spot.Outfit); break;
            }
        }

        for (var i = 0; i < map.Doors.Count; i++)
        {
            DrawDoor(renderer, layout.ToScreen(map.Doors[i]), mission.DoorIsOpen[i], palette);
        }

        foreach (var camera in mission.Cameras)
        {
            DrawCamera(renderer, camera, layout, time);
        }
    }

    /// <summary>Shades the rooms whose light is off. Drawn over the people, who become silhouettes.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="layout">Where the building is on screen.</param>
    public static void DrawDarkRooms(Renderer renderer, Mission mission, BuildingLayout layout)
    {
        foreach (var spot in mission.DarkRooms)
        {
            var (left, right) = mission.Map.RoomAt(spot.Place);
            var ceiling = layout.CeilingY(spot.Place.Floor);
            renderer.FillRect(left, ceiling, right - left, layout.FloorY(spot.Place.Floor) - ceiling, new Color(8, 10, 24) * 0.68f);
        }
    }

    /// <summary>Adds what a guard can see as a cone, from the eyes to the floor ahead.</summary>
    /// <param name="cones">Where the triangles are added.</param>
    /// <param name="mission">The mission.</param>
    /// <param name="guard">The guard.</param>
    /// <param name="layout">Where the building is on screen.</param>
    public static void AddGuardCone(List<VertexPositionColor> cones, Mission mission, Guard guard, BuildingLayout layout)
    {
        var place = guard.Body.Place;
        var end = mission.SightEndOf(guard);
        var reach = MathF.Abs(end - place.X) / guard.SightRange;
        var eyes = layout.ToScreen(place) + new Vector2(guard.Body.Facing * 6f, -50f);
        var room = layout.FloorHeight - BuildingLayout.Slab;

        // The cone opens until it touches the floor at full range; a door cuts it short.
        Span<Vector2> ends = stackalloc Vector2[] { new(end, eyes.Y - (room - 54f) * reach), new(end, eyes.Y), new(end, eyes.Y + 48f * reach) };
        var edge = 1f - reach * 0.75f;
        Span<float> strengths = stackalloc float[] { edge * 0.7f, edge, edge * 0.7f };
        Renderer.AddBeam(cones, eyes, ends, strengths);
    }

    /// <summary>Adds the stretch of floor a camera watches.</summary>
    /// <param name="cones">Where the triangles are added.</param>
    /// <param name="mission">The mission; a camera in a dark room sees nothing.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="layout">Where the building is on screen.</param>
    public static void AddCameraCone(List<VertexPositionColor> cones, Mission mission, SecurityCamera camera, BuildingLayout layout)
    {
        if (mission.IsDark(camera.Place))
        {
            return;
        }

        var lens = new Vector2(camera.Place.X, layout.CeilingY(camera.Place.Floor) + StripeHeight + 8f);
        var floor = layout.FloorY(camera.Place.Floor);
        Span<Vector2> ends = stackalloc Vector2[] { new(camera.AimX - SecurityCamera.HalfWidth, floor), new(camera.AimX, floor), new(camera.AimX + SecurityCamera.HalfWidth, floor) };
        Span<float> strengths = stackalloc float[] { 0.6f, 0.8f, 0.6f };
        Renderer.AddBeam(cones, lens, ends, strengths);
    }

    private static void DrawZoneNames(Renderer renderer, BuildingMap map, int floor, float ceiling, Localizer text)
    {
        var column = 0;
        while (column < BuildingMap.Columns)
        {
            var start = column;
            var zone = map.ZoneOf(floor, start);
            while (column < BuildingMap.Columns && map.ZoneOf(floor, column) == zone)
            {
                column++;
            }

            var left = MathF.Max(start, 1) * BuildingMap.CellSize;
            var right = MathF.Min(column, BuildingMap.Columns - 1) * BuildingMap.CellSize;
            renderer.DrawText(renderer.UiFont, text.Get($"zone.{zone}"), new Vector2((left + right) / 2f, ceiling + 1f), Color.White, TextAlign.Center, ZoneTextScale);
        }
    }

    private static void DrawStairs(Renderer renderer, Vector2 feet, bool up, bool down, BuildingPalette palette)
    {
        renderer.FillRect(feet.X - 24f, feet.Y - DoorHeight, 48f, DoorHeight, palette.Facade);
        renderer.FillRect(feet.X - 20f, feet.Y - DoorHeight + 4f, 40f, DoorHeight - 4f, new Color(44, 46, 60));
        for (var i = 0; i < 5; i++)
        {
            renderer.FillRect(feet.X - 20f + i * 8f, feet.Y - 10f - i * 9f, 40f - i * 8f, 4f, new Color(150, 154, 170));
        }

        var arrow = new Color(255, 214, 90);
        if (up)
        {
            DrawArrow(renderer, new Vector2(feet.X + (down ? -9f : 0f), feet.Y - DoorHeight + 15f), -1f, arrow);
        }

        if (down)
        {
            DrawArrow(renderer, new Vector2(feet.X + (up ? 9f : 0f), feet.Y - DoorHeight + 15f), 1f, arrow);
        }
    }

    private static void DrawArrow(Renderer renderer, Vector2 center, float direction, Color color)
    {
        renderer.DrawLine(center + new Vector2(-6f, -3f * direction), center + new Vector2(0f, 4f * direction), 3f, color);
        renderer.DrawLine(center + new Vector2(6f, -3f * direction), center + new Vector2(0f, 4f * direction), 3f, color);
    }

    private static void DrawElevatorDoor(Renderer renderer, Vector2 feet, Elevator elevator, int floor)
    {
        renderer.FillRect(feet.X - 24f, feet.Y - DoorHeight, 48f, DoorHeight, new Color(96, 104, 118));
        if (elevator.IsAt(floor))
        {
            renderer.FillRect(feet.X - 20f, feet.Y - DoorHeight + 14f, 40f, DoorHeight - 14f, new Color(250, 236, 196));
            renderer.FillRect(feet.X - 20f, feet.Y - 32f, 40f, 3f, new Color(190, 160, 110));
        }
        else
        {
            renderer.FillRect(feet.X - 20f, feet.Y - DoorHeight + 14f, 40f, DoorHeight - 14f, new Color(168, 176, 190));
            renderer.FillRect(feet.X - 1f, feet.Y - DoorHeight + 14f, 2f, DoorHeight - 14f, new Color(70, 76, 90));
        }

        // The lamp shows where the car is: green here, amber on its way.
        var lamp = elevator.IsAt(floor) ? new Color(90, 230, 120) : elevator.IsMoving ? new Color(255, 190, 60) : new Color(120, 50, 50);
        renderer.FillCircle(new Vector2(feet.X, feet.Y - DoorHeight + 7f), 4f, lamp);
    }

    private static void DrawExit(Renderer renderer, Vector2 feet, bool isOpen, float time)
    {
        renderer.FillRect(feet.X - 20f, feet.Y - DoorHeight, 40f, DoorHeight, new Color(60, 44, 36));
        var glass = isOpen ? Color.Lerp(new Color(110, 240, 140), Color.White, 0.3f + 0.3f * MathF.Sin(time * 6f)) : new Color(150, 190, 214);
        renderer.FillRect(feet.X - 15f, feet.Y - DoorHeight + 18f, 30f, DoorHeight - 18f, glass);
        renderer.FillRect(feet.X - 20f, feet.Y - DoorHeight, 40f, 13f, new Color(30, 150, 80));
        DrawExitArrow(renderer, new Vector2(feet.X, feet.Y - DoorHeight + 6.5f));
    }

    private static void DrawExitArrow(Renderer renderer, Vector2 center)
    {
        renderer.FillRect(center.X - 5f, center.Y - 1.5f, 13f, 3f, Color.White);
        renderer.DrawLine(center + new Vector2(-9f, 0f), center + new Vector2(-3f, -4f), 2.5f, Color.White);
        renderer.DrawLine(center + new Vector2(-9f, 0f), center + new Vector2(-3f, 4f), 2.5f, Color.White);
    }

    private static void DrawDesk(Renderer renderer, Vector2 feet, bool searched, BuildingPalette palette, float time)
    {
        var dark = Color.Lerp(palette.Furniture, Shade, 0.4f);
        renderer.FillRect(feet.X - 24f, feet.Y - 30f, 48f, 6f, palette.Furniture);
        renderer.FillRect(feet.X - 21f, feet.Y - 24f, 18f, 24f, dark);
        renderer.FillRect(feet.X + 17f, feet.Y - 24f, 4f, 24f, dark);
        renderer.FillRect(feet.X - 18f, feet.Y - 19f, 12f, 2f, palette.Furniture);
        renderer.FillRect(feet.X - 18f, feet.Y - 11f, 12f, 2f, palette.Furniture);

        // The screen is on until somebody has searched the desk.
        renderer.FillRect(feet.X - 1f, feet.Y - 48f, 22f, 16f, Shade);
        renderer.FillRect(feet.X + 1f, feet.Y - 46f, 18f, 12f, searched ? new Color(60, 64, 76) : new Color(130, 220, 255));
        renderer.FillRect(feet.X + 8f, feet.Y - 33f, 5f, 4f, Shade);
        if (!searched)
        {
            var center = new Vector2(feet.X - 10f, feet.Y - 44f + MathF.Sin(time * 3f + feet.X) * 2.5f);
            renderer.FillCircle(center, 9f, Shade);
            renderer.FillCircle(center, 7.5f, new Color(255, 206, 84));
            renderer.DrawRing(center + new Vector2(-1f, -1f), 3f, 1.8f, Shade);
            renderer.DrawLine(center + new Vector2(1f, 1f), center + new Vector2(4.5f, 4.5f), 2f, Shade);
        }
    }

    private static void DrawSafe(Renderer renderer, Vector2 feet, bool isOpen, float progress, float time)
    {
        var steel = new Color(92, 100, 116);
        renderer.FillRect(feet.X - 20f, feet.Y - 44f, 40f, 44f, Shade);
        renderer.FillRect(feet.X - 18f, feet.Y - 42f, 36f, 38f, isOpen ? new Color(30, 32, 40) : steel);
        if (isOpen)
        {
            // The door hangs open, and the inside is empty.
            renderer.FillRect(feet.X + 18f, feet.Y - 42f, 8f, 38f, steel);
            return;
        }

        // The dial turns as far as the safe is open, so an interrupted job is visible.
        var dial = new Vector2(feet.X, feet.Y - 23f);
        var angle = progress * MathF.Tau * 2f;
        renderer.FillCircle(dial, 11f, Shade);
        renderer.FillCircle(dial, 9f, Color.Lerp(new Color(214, 218, 226), new Color(255, 206, 84), progress));
        renderer.DrawLine(dial, dial + new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * 8f, 2.5f, Shade);
        var center = new Vector2(feet.X, feet.Y - 58f + MathF.Sin(time * 3f + feet.X) * 2.5f);
        renderer.FillCircle(center, 9f, Shade);
        renderer.FillCircle(center, 7.5f, new Color(255, 206, 84));
        renderer.FillRect(center.X - 3f, center.Y - 4f, 6f, 8f, Shade);
    }

    private static void DrawSwitch(Renderer renderer, Vector2 feet, bool isOff)
    {
        renderer.FillRect(feet.X - 6f, feet.Y - 48f, 12f, 17f, Shade);
        renderer.FillRect(feet.X - 4.5f, feet.Y - 46.5f, 9f, 14f, new Color(244, 244, 236));
        renderer.FillRect(feet.X - 2f, feet.Y - (isOff ? 39f : 45f), 4f, 6f, isOff ? new Color(200, 60, 60) : new Color(60, 180, 90));
    }

    private static void DrawLocker(Renderer renderer, Vector2 feet, bool occupied)
    {
        renderer.FillRect(feet.X - 17f, feet.Y - 72f, 34f, 72f, Shade);
        renderer.FillRect(feet.X - 15f, feet.Y - 70f, 30f, 68f, new Color(104, 132, 138));
        for (var i = 0; i < 3; i++)
        {
            renderer.FillRect(feet.X - 9f, feet.Y - 62f + i * 6f, 18f, 3f, Shade);
        }

        renderer.FillRect(feet.X + 8f, feet.Y - 36f, 3f, 9f, Shade);
        if (occupied)
        {
            // Two eyes in the slits: the player should never lose track of the agent.
            renderer.FillCircle(new Vector2(feet.X - 4f, feet.Y - 54f), 3f, Color.White);
            renderer.FillCircle(new Vector2(feet.X + 4f, feet.Y - 54f), 3f, Color.White);
            renderer.FillCircle(new Vector2(feet.X - 4f, feet.Y - 54f), 1.3f, Shade);
            renderer.FillCircle(new Vector2(feet.X + 4f, feet.Y - 54f), 1.3f, Shade);
        }
    }

    private static void DrawRack(Renderer renderer, Vector2 feet, Outfit outfit)
    {
        var look = PeopleArt.Agent(outfit);
        var metal = new Color(80, 84, 96);
        renderer.FillRect(feet.X - 20f, feet.Y - 66f, 40f, 4f, metal);
        renderer.FillRect(feet.X - 20f, feet.Y - 66f, 3f, 66f, metal);
        renderer.FillRect(feet.X + 17f, feet.Y - 66f, 3f, 66f, metal);
        renderer.DrawLine(new Vector2(feet.X, feet.Y - 64f), new Vector2(feet.X, feet.Y - 58f), 2f, metal);
        renderer.FillRect(feet.X - 13f, feet.Y - 58f, 26f, 28f, Shade);
        renderer.FillRect(feet.X - 11f, feet.Y - 56f, 22f, 24f, look.Coat);
        renderer.FillRect(feet.X - 9f, feet.Y - 30f, 8f, 20f, look.Trousers);
        renderer.FillRect(feet.X + 1f, feet.Y - 30f, 8f, 20f, look.Trousers);
        if (look.Cap is { } cap)
        {
            renderer.FillRect(feet.X - 9f, feet.Y - 74f, 18f, 7f, cap);
        }
    }

    private static void DrawDoor(Renderer renderer, Vector2 feet, bool isOpen, BuildingPalette palette)
    {
        var frame = Color.Lerp(palette.Furniture, Shade, 0.45f);
        renderer.FillRect(feet.X - 5f, feet.Y - DoorHeight - 6f, 10f, 6f, frame);
        if (isOpen)
        {
            // Seen from the side, an open door shows its whole face.
            renderer.FillRect(feet.X - 3f, feet.Y - DoorHeight, 30f, DoorHeight, frame * 0.5f);
            renderer.FillRect(feet.X, feet.Y - DoorHeight + 3f, 25f, DoorHeight - 5f, palette.Furniture * 0.5f);
        }
        else
        {
            renderer.FillRect(feet.X - 5f, feet.Y - DoorHeight, 10f, DoorHeight, frame);
            renderer.FillRect(feet.X - 3f, feet.Y - DoorHeight, 6f, DoorHeight, palette.Furniture);
            renderer.FillRect(feet.X - 6f, feet.Y - 38f, 12f, 4f, new Color(240, 210, 110));
        }
    }

    private static void DrawCamera(Renderer renderer, SecurityCamera camera, BuildingLayout layout, float time)
    {
        var mount = new Vector2(camera.Place.X, layout.CeilingY(camera.Place.Floor) + StripeHeight);
        var target = new Vector2(camera.AimX, layout.FloorY(camera.Place.Floor));
        var angle = MathF.Atan2(target.Y - mount.Y, target.X - mount.X);
        renderer.FillRect(mount.X - 3f, mount.Y, 6f, 6f, Shade);
        renderer.FillRotatedRect(mount + new Vector2(0f, 9f), new Vector2(22f, 11f), angle, Shade);
        renderer.FillRotatedRect(mount + new Vector2(0f, 9f), new Vector2(18f, 7f), angle, new Color(210, 214, 222));
        renderer.FillCircle(mount + new Vector2(0f, 9f), 2.5f, time % 1f < 0.5f ? new Color(255, 60, 60) : new Color(120, 30, 30));
    }

    private static int Hash(int a, int b)
    {
        var value = unchecked((uint)(a * 374761393 + b * 668265263));
        value = (value ^ (value >> 13)) * 1274126177u;
        return (int)((value ^ (value >> 16)) & 0x7FFFFFFF);
    }
}
