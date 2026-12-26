using System;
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

    public int FailureCount { get; private set; }

    public TilePoint Goal { get; private set; }

    public bool Active => path.Count > 0 && WaypointIndex < path.Count;

    public TilePoint CurrentWaypoint => path[WaypointIndex];

    public TilePoint PreviousWaypoint => path[WaypointIndex - 1];

    public void Reset()
    {
        path.Clear();
        WaypointIndex = 0;
        CooldownTicks = 0;
        PathAgeTicks = 0;
        FailureCount = 0;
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
        CooldownTicks = 0;
        PathAgeTicks = 0;
        FailureCount = 0;
        Goal = goal;
    }

    /// <summary>
    /// Records a failed plan and waits longer before trying again, doubling the cooldown up to
    /// maxCooldownTicks so walled-in enemies do not plan every second.
    /// </summary>
    public void RecordPlanFailure(int baseCooldownTicks, int maxCooldownTicks)
    {
        if (FailureCount < 8)
            FailureCount++;
        int shift = Math.Min(FailureCount - 1, 4);
        int baseTicks = Math.Max(1, baseCooldownTicks);
        int maxTicks = Math.Max(baseTicks, maxCooldownTicks);
        int cooldown = Math.Min(maxTicks, baseTicks << shift);
        ClearPath(cooldown);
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
