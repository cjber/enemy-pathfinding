namespace EnemyPathfinding.Common;

/// <summary>
/// Pure eligibility rules deciding which enemies the mod may steer. Keeps vanilla fighter-AI
/// ground enemies and leaves bosses, town NPCs, critters, flying enemies, enemies in liquids,
/// confused enemies and custom AI alone.
/// </summary>
public static class EnemyRules
{
    public const int FighterAiStyle = 3;

    public static bool IsEligible(
        bool active,
        int life,
        bool friendly,
        bool townNpc,
        bool boss,
        bool critter,
        bool noGravity,
        bool noTileCollide,
        int aiStyle,
        bool confused,
        bool inLiquid,
        bool excluded = false,
        bool immortal = false,
        bool dontTakeDamage = false)
    {
        if (!active || life <= 0)
            return false;
        if (friendly || townNpc || boss || critter)
            return false;
        if (noGravity || noTileCollide)
            return false;
        if (aiStyle != FighterAiStyle)
            return false;
        if (confused || inLiquid || excluded)
            return false;
        if (immortal || dontTakeDamage)
            return false;
        return true;
    }
}
