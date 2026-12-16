using System.Collections.Generic;

namespace EnemyPathfinding.Common;

/// <summary>Per-enemy path state: active path, current waypoint and timers. Pure and testable.</summary>
public sealed class NavigatorState
{
    private readonly List<TilePoint> path = new();

    public IReadOnlyList<TilePoint> Path => path;

    public int WaypointIndex { get; private set; }

    public int CooldownTicks { get; private set; }

    public int PathAgeTicks { get; private set; }

    public TilePoint Goal { get; private set; }

    public bool Active => path.Count > 0 && WaypointIndex < path.Count;

    public TilePoint CurrentWaypoint => path[WaypointIndex];

    public void Reset()
    {
        path.Clear();
        WaypointIndex = 0;
        CooldownTicks = 0;
        PathAgeTicks = 0;
        Goal = default;
    }

    public void Tick()
    {
        if (CooldownTicks > 0)
            CooldownTicks--;
        if (Active)
            PathAgeTicks++;
    }

    public void SetPath(IReadOnlyList<TilePoint> newPath, TilePoint goal)
    {
        path.Clear();
        for (int i = 0; i < newPath.Count; i++)
            path.Add(newPath[i]);
        WaypointIndex = path.Count > 1 ? 1 : 0;
        PathAgeTicks = 0;
        Goal = goal;
    }

    public void ClearPath(int cooldownTicks = 0)
    {
        path.Clear();
        WaypointIndex = 0;
        PathAgeTicks = 0;
        if (cooldownTicks > CooldownTicks)
            CooldownTicks = cooldownTicks;
    }

    /// <summary>Moves to the next waypoint. Returns false when the path is finished or empty.</summary>
    public bool Advance()
    {
        if (!Active)
            return false;
        WaypointIndex++;
        if (WaypointIndex >= path.Count)
        {
            ClearPath();
            return false;
        }
        return true;
    }
}
