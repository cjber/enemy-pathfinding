using System;

namespace EnemyPathfinding.Common;

/// <summary>
/// Caps how many route plans start in one game tick. Plans over the cap are not failures: the enemy
/// stays stuck and asks again next tick, so a crowd of blocked enemies spreads its planning out.
/// </summary>
public sealed class PlanBudget
{
    private long tick = -1;
    private int used;

    public bool TryTake(long currentTick, int maxPerTick)
    {
        if (currentTick != tick)
        {
            tick = currentTick;
            used = 0;
        }
        if (used >= Math.Max(1, maxPerTick))
            return false;
        used++;
        return true;
    }
}
