using System;

namespace EnemyPathfinding.Common;

/// <summary>Pure geometry and jump rules for following a tile waypoint path.</summary>
public static class PathSteering
{
    public const float TileSize = 16f;
    public const float HorizontalDeadzone = 2.5f;
    public const float WaypointRadiusX = 6f;
    public const float WaypointRadiusY = 12f;
    // Keeps the whole body past the rim once horizontal steering stops in the deadzone.
    public const float LedgeClearance = 2f;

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

    /// <summary>
    /// X past the ledge edge for a downward step to an adjacent column. An airborne enemy keeps it until
    /// its feet land, since turning back any sooner lets vanilla step it up onto the ledge again.
    /// False for level ground, higher waypoints and gap jumps.
    /// </summary>
    public static bool TryLedgeDropX(TilePoint previous, TilePoint waypoint, float feetY, float bodyWidth, bool grounded, out float targetX)
    {
        if (!IsLedgeDrop(previous, waypoint)
            || WaypointFeetY(waypoint) - feetY <= (grounded ? WaypointRadiusY : 0f))
        {
            targetX = 0f;
            return false;
        }
        int away = Math.Sign(waypoint.X - previous.X);
        float edge = WaypointCenterX(waypoint) - away * TileSize * 0.5f;
        targetX = edge + away * (bodyWidth * 0.5f + HorizontalDeadzone + LedgeClearance);
        return true;
    }

    /// <summary>
    /// True once a body stands on the floor below a ledge, over any part of the waypoint's column. The
    /// ledge wall can hold a wide body's centre outside WaypointRadiusX for good.
    /// </summary>
    public static bool LandedLedgeDrop(TilePoint previous, TilePoint waypoint, float centerX, float feetY, float bodyWidth)
    {
        // A half block floor sits half a tile below the waypoint's floor line.
        float below = feetY - WaypointFeetY(waypoint);
        return IsLedgeDrop(previous, waypoint)
            && below > -1f
            && below < TileSize * 0.5f + 1f
            && MathF.Abs(WaypointCenterX(waypoint) - centerX) < (bodyWidth + TileSize) * 0.5f;
    }

    private static bool IsLedgeDrop(TilePoint previous, TilePoint waypoint)
    {
        return Math.Abs(waypoint.X - previous.X) == 1 && previous.Y < waypoint.Y;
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
