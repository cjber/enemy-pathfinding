using System;

namespace EnemyPathfinding.Common;

/// <summary>
/// Pure stuck detection: compares distance to the target over time and checks current horizontal
/// blocking, so pathfinding only takes over when vanilla movement stops making progress.
/// </summary>
public sealed class StuckTracker
{
    public const int ActivationTicks = 30;
    public const float ProgressPixels = 6f;

    public int NoProgressTicks { get; private set; }

    public float BestDistance { get; private set; } = float.PositiveInfinity;

    private bool hasBaseline;

    public void Reset()
    {
        NoProgressTicks = 0;
        BestDistance = float.PositiveInfinity;
        hasBaseline = false;
    }

    /// <summary>Drops only the distance baseline so a fresh path is judged from the current position.</summary>
    public void ResetProgress()
    {
        NoProgressTicks = 0;
        BestDistance = float.PositiveInfinity;
        hasBaseline = false;
    }

    /// <summary>
    /// Advances one tick. Returns true when the enemy is grounded, blocked this tick and has made
    /// no progress toward the player for the requested number of ticks.
    /// </summary>
    public bool Observe(bool pursuing, bool grounded, bool blocked, float distance, int activationTicks = ActivationTicks)
    {
        if (!pursuing)
        {
            Reset();
            return false;
        }

        if (!hasBaseline || distance < BestDistance - ProgressPixels)
        {
            BestDistance = distance;
            hasBaseline = true;
            NoProgressTicks = 0;
        }
        else
        {
            if (NoProgressTicks < int.MaxValue / 2)
                NoProgressTicks++;
        }

        return grounded && blocked && NoProgressTicks >= Math.Max(1, activationTicks);
    }
}
