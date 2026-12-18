using System;
using System.Collections.Generic;

namespace EnemyPathfinding.Common;

/// <summary>
/// Pure rules for Lure Totems: which totem draws an enemy, when the player outbids it, and how long
/// an enemy stays at one before it goes back to hunting.
/// </summary>
public static class LureRules
{
    /// <summary>Ticks an enemy stands at a totem before it loses interest (6 seconds).</summary>
    public const int HoldTicks = 360;

    /// <summary>Ticks an enemy ignores every totem after losing interest (15 seconds).</summary>
    public const int IgnoreTicks = 900;

    /// <summary>How long an enemy ignores totems after finding no route to one, so it goes back to the player.</summary>
    public const int UnreachableIgnoreTicks = 600;

    /// <summary>Within this many tiles the player is the better target and totems are ignored.</summary>
    public const int PlayerOverrideTiles = 10;

    /// <summary>An enemy this close to a totem (horizontally) counts as having arrived.</summary>
    public const int ArriveTiles = 2;

    /// <summary>Vertical slack, in tiles, when deciding an enemy stands at a totem.</summary>
    public const int ArriveRiseTiles = 3;

    /// <summary>Index of the totem nearest the enemy inside the search range, or -1.</summary>
    public static int Nearest(IReadOnlyList<TilePoint> totems, int tileX, int feetTileY, int rangeTiles)
    {
        int best = -1;
        int bestDistance = int.MaxValue;
        for (int i = 0; i < totems.Count; i++)
        {
            int dx = Math.Abs(totems[i].X - tileX);
            int dy = Math.Abs(totems[i].Y - feetTileY);
            if (dx > rangeTiles || dy > rangeTiles)
                continue;
            int distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }
        return best;
    }

    /// <summary>True when the enemy should head for a totem rather than the player.</summary>
    public static bool PrefersTotem(float playerDistanceTiles, bool ignoring)
    {
        return !ignoring && playerDistanceTiles > PlayerOverrideTiles;
    }

    public static bool HasArrived(int tileX, int feetTileY, TilePoint totem)
    {
        return Math.Abs(tileX - totem.X) <= ArriveTiles && Math.Abs(feetTileY - totem.Y) <= ArriveRiseTiles;
    }
}

/// <summary>Per-enemy timers for standing at a totem and ignoring totems afterwards.</summary>
public sealed class LureHold
{
    public int HeldTicks { get; private set; }

    public int IgnoreTicksLeft { get; private set; }

    public bool Ignoring => IgnoreTicksLeft > 0;

    public void Tick()
    {
        if (IgnoreTicksLeft > 0)
            IgnoreTicksLeft--;
    }

    /// <summary>Counts one tick at the totem. Returns false once the enemy loses interest.</summary>
    public bool Hold()
    {
        HeldTicks++;
        if (HeldTicks < LureRules.HoldTicks)
            return true;
        HeldTicks = 0;
        IgnoreTicksLeft = LureRules.IgnoreTicks;
        return false;
    }

    /// <summary>Stops heading for totems for a while after finding no route to one.</summary>
    public void GiveUp()
    {
        HeldTicks = 0;
        IgnoreTicksLeft = LureRules.UnreachableIgnoreTicks;
    }

    /// <summary>Forgets the time held, for when the enemy is pulled away from the totem.</summary>
    public void Release()
    {
        HeldTicks = 0;
    }

    public void Reset()
    {
        HeldTicks = 0;
        IgnoreTicksLeft = 0;
    }
}
