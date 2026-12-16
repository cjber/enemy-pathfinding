using System;

namespace EnemyPathfinding.Common;

/// <summary>Pure geometry and jump rules for following a tile waypoint path.</summary>
public static class PathSteering
{
    public const float TileSize = 16f;
    public const float HorizontalDeadzone = 2.5f;
    public const float WaypointRadiusX = 6f;
    public const float WaypointRadiusY = 12f;

    public static float WaypointCenterX(TilePoint waypoint) => waypoint.X * TileSize + TileSize * 0.5f;

    public static float WaypointFeetY(TilePoint waypoint) => (waypoint.Y + 1) * TileSize;

    public static int DirectionTo(float currentX, float targetX)
    {
        float delta = targetX - currentX;
        if (delta > HorizontalDeadzone)
            return 1;
        if (delta < -HorizontalDeadzone)
            return -1;
        return 0;
    }

    /// <summary>Whole tiles the waypoint floor is above the current feet position; 0 when level or below.</summary>
    public static int RiseTiles(float feetY, TilePoint waypoint)
    {
        float delta = feetY - WaypointFeetY(waypoint);
        if (delta <= TileSize * 0.5f)
            return 0;
        return (int)MathF.Ceiling((delta - TileSize * 0.25f) / TileSize);
    }

    public static bool ReachedWaypoint(float centerX, float feetY, TilePoint waypoint)
    {
        return MathF.Abs(WaypointCenterX(waypoint) - centerX) <= WaypointRadiusX
            && MathF.Abs(WaypointFeetY(waypoint) - feetY) <= WaypointRadiusY;
    }

    public static bool ShouldJump(bool grounded, bool blocked, float centerX, float feetY, TilePoint waypoint, float gravity)
    {
        if (!grounded)
            return false;
        int rise = RiseTiles(feetY, waypoint);
        if (rise >= 1)
            return true;
        return blocked && MathF.Abs(WaypointCenterX(waypoint) - centerX) > WaypointRadiusX;
    }

    /// <summary>
    /// Upward speed that clears riseTiles tiles of height with a full tile of margin. Terraria
    /// applies gravity after AI, so the discrete jump apex is slightly higher than v^2/(2g).
    /// </summary>
    public static float JumpVelocity(int riseTiles, float gravity)
    {
        if (riseTiles < 1)
            riseTiles = 1;
        if (gravity <= 0f)
            gravity = 0.4f;
        float height = riseTiles * TileSize + TileSize;
        float velocity = MathF.Sqrt(2f * gravity * height);
        return Math.Clamp(velocity, 4.5f, 8.5f);
    }
}
