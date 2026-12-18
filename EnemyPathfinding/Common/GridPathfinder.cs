using System;
using System.Collections.Generic;

namespace EnemyPathfinding.Common;

public readonly record struct PathSettings(
    int BodyHeight = 3,
    int MaxJump = 3,
    int MaxFall = 18,
    int GoalRadiusX = 1,
    int GoalRadiusY = 1,
    int MaxNodes = 3500);

/// <summary>
/// A* over stand cells (feet tiles) on a tile grid. Enemies walk across floors, jump up to MaxJump
/// tiles higher onto an adjacent column, and step off ledges to fall to the first floor below.
/// Pure logic with no Terraria types so it runs in tests without tModLoader.
/// </summary>
public static class GridPathfinder
{
    private const int MaxGapJump = 3;
    private const int MaxGapDrop = 6;

    public static List<TilePoint> FindPath(PathGrid grid, TilePoint start, TilePoint goal, PathSettings settings)
    {
        var result = new List<TilePoint>();
        if (settings.BodyHeight <= 0 || settings.MaxJump < 0 || settings.MaxFall < 0 || settings.MaxNodes <= 0)
            return result;
        if (!grid.IsStand(start.X, start.Y, settings.BodyHeight))
            return result;

        if (IsGoal(start, goal, settings))
        {
            result.Add(start);
            return result;
        }

        var open = new PriorityQueue<TilePoint, (int Priority, int Sequence)>();
        var gScore = new Dictionary<TilePoint, float> { [start] = 0f };
        var cameFrom = new Dictionary<TilePoint, TilePoint>();
        var closed = new HashSet<TilePoint>();
        var neighbors = new List<(TilePoint Node, float Cost)>(16);
        int sequence = 0;

        open.Enqueue(start, (Heuristic(start, goal, settings), sequence++));

        TilePoint? found = null;
        int expanded = 0;
        while (open.Count > 0 && expanded < settings.MaxNodes)
        {
            TilePoint current = open.Dequeue();
            if (!closed.Add(current))
                continue;
            if (IsGoal(current, goal, settings))
            {
                found = current;
                break;
            }

            expanded++;
            float currentCost = gScore[current];
            neighbors.Clear();
            AddNeighbors(grid, current, settings, neighbors);
            foreach ((TilePoint neighbor, float stepCost) in neighbors)
            {
                if (closed.Contains(neighbor))
                    continue;

                float tentative = currentCost + stepCost;
                if (gScore.TryGetValue(neighbor, out float known) && tentative >= known - 0.0001f)
                    continue;

                gScore[neighbor] = tentative;
                cameFrom[neighbor] = current;
                float estimated = tentative + Heuristic(neighbor, goal, settings);
                open.Enqueue(neighbor, ((int)MathF.Round(estimated * 100f), sequence++));
            }
        }

        if (found is not TilePoint reached)
            return result;

        for (TilePoint node = reached; node != start; node = cameFrom[node])
            result.Add(node);
        result.Add(start);
        result.Reverse();
        return result;
    }

    /// <summary>
    /// The tiles to sample for a route between two cells: the cells' bounding box with room above and
    /// below, and the whole search range either side of it. A route to a floor above can run well past
    /// both cells to reach the stairs, so a narrow horizontal margin cuts those routes off.
    /// </summary>
    public static (int Left, int Right, int Top, int Bottom) SampleBounds(int startX, int startFeetY, int goalX, int goalFeetY, int rangeTiles)
    {
        return (
            Math.Min(startX, goalX) - rangeTiles,
            Math.Max(startX, goalX) + rangeTiles,
            Math.Min(startFeetY, goalFeetY) - 14,
            Math.Max(startFeetY, goalFeetY) + 24);
    }

    /// <summary>
    /// Finds the first stand cell at or below fromFeetTileY (up to maxDrop tiles) in one column.
    /// Stops when a solid tile makes the column impassable.
    /// </summary>
    public static bool TryFindStand(
        PathGrid grid,
        int tileX,
        int fromFeetTileY,
        int bodyHeight,
        int maxDrop,
        out TilePoint stand)
    {
        for (int drop = 0; drop <= maxDrop; drop++)
        {
            int y = fromFeetTileY + drop;
            if (grid.IsStand(tileX, y, bodyHeight))
            {
                stand = new TilePoint(tileX, y);
                return true;
            }
            if (grid.BlocksBody(tileX, y))
                break;
        }

        stand = default;
        return false;
    }

    private static bool IsGoal(TilePoint point, TilePoint goal, PathSettings settings)
    {
        return Math.Abs(point.X - goal.X) <= settings.GoalRadiusX
            && Math.Abs(point.Y - goal.Y) <= settings.GoalRadiusY;
    }

    /// <summary>
    /// Gap jumps cost at least one unit per tile of horizontal travel, so horizontal distance to the
    /// goal section is an admissible lower bound. Vertical movement is free in the estimate.
    /// </summary>
    private static int Heuristic(TilePoint point, TilePoint goal, PathSettings settings)
    {
        int dx = Math.Max(0, Math.Abs(point.X - goal.X) - settings.GoalRadiusX);
        return dx;
    }

    private static void AddNeighbors(PathGrid grid, TilePoint p, PathSettings s, List<(TilePoint, float)> output)
    {
        int bodyHeight = s.BodyHeight;
        for (int direction = -1; direction <= 1; direction += 2)
        {
            int nextX = p.X + direction;

            // Walk across level ground or a platform.
            if (grid.IsStand(nextX, p.Y, bodyHeight))
                output.Add((new TilePoint(nextX, p.Y), 1f));

            // Jump up onto a higher ledge on the next column.
            for (int rise = 1; rise <= s.MaxJump; rise++)
            {
                int nextY = p.Y - rise;
                if (!grid.IsStand(nextX, nextY, bodyHeight))
                    continue;
                if (!HasTakeoffRoom(grid, p.X, p.Y, bodyHeight, rise))
                    continue;
                output.Add((new TilePoint(nextX, nextY), 1.5f + 0.6f * rise));
            }

            // Step off a ledge and fall to the first floor below.
            if (!grid.IsFloor(nextX, p.Y + 1) && grid.HasBodyRoom(nextX, p.Y, bodyHeight))
            {
                for (int drop = 1; drop <= s.MaxFall; drop++)
                {
                    int nextY = p.Y + drop;
                    if (grid.BlocksBody(nextX, nextY))
                        break;
                    if (!ColumnClear(grid, nextX, nextY - bodyHeight + 1, p.Y))
                        break;
                    if (!grid.IsFloor(nextX, nextY + 1))
                        continue;
                    if (grid.IsStand(nextX, nextY, bodyHeight))
                        output.Add((new TilePoint(nextX, nextY), 1.2f + 0.15f * drop));
                    break;
                }
            }

            AddGapJumps(grid, p, direction, s, bodyHeight, output);
        }
    }

    private static void AddGapJumps(PathGrid grid, TilePoint p, int direction, PathSettings s, int bodyHeight, List<(TilePoint, float)> output)
    {
        int maxDrop = Math.Min(s.MaxFall, MaxGapDrop);
        int maxRise = Math.Min(s.MaxJump, 1);
        for (int gap = 1; gap <= MaxGapJump; gap++)
        {
            int landingX = p.X + direction * (gap + 1);
            for (int delta = -maxRise; delta <= maxDrop; delta++)
            {
                int landingY = p.Y + delta;
                if (!grid.IsStand(landingX, landingY, bodyHeight))
                    continue;

                int rise = Math.Max(0, p.Y - landingY);
                int arcRise = Math.Max(1, rise);
                int arcFeetY = p.Y - arcRise;
                if (!HasTakeoffRoom(grid, p.X, p.Y, bodyHeight, arcRise))
                    continue;
                if (arcFeetY < landingY && !grid.HasBodyRoom(landingX, arcFeetY, bodyHeight))
                    continue;

                int topY = arcFeetY - bodyHeight + 1;
                int bottomY = landingY > p.Y ? landingY : arcFeetY;
                if (!GapColumnsClear(grid, p.X, direction, landingX, topY, bottomY))
                    continue;

                float cost = 1.2f * (gap + 1) + 0.4f + 0.5f * rise + 0.15f * Math.Max(0, delta);
                output.Add((new TilePoint(landingX, landingY), cost));
            }
        }
    }

    private static bool GapColumnsClear(PathGrid grid, int fromX, int direction, int toX, int topY, int bottomY)
    {
        for (int x = fromX + direction; x != toX; x += direction)
        {
            for (int y = topY; y <= bottomY; y++)
            {
                if (grid.BlocksBody(x, y))
                    return false;
            }
        }
        return true;
    }

    private static bool HasTakeoffRoom(PathGrid grid, int tileX, int feetTileY, int bodyHeight, int rise)
    {
        for (int i = 0; i < rise; i++)
        {
            if (grid.BlocksBody(tileX, feetTileY - bodyHeight - i))
                return false;
        }
        return true;
    }

    private static bool ColumnClear(PathGrid grid, int tileX, int topY, int bottomY)
    {
        for (int y = topY; y <= bottomY; y++)
        {
            if (grid.BlocksBody(tileX, y))
                return false;
        }
        return true;
    }
}
