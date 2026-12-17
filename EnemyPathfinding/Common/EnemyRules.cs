namespace EnemyPathfinding.Common;

/// <summary>
/// Pure eligibility rules deciding which enemies the mod may steer. Keeps vanilla fighter-AI
/// ground enemies and leaves bosses, town NPCs, critters, flying enemies, enemies in liquids,
/// confused enemies and custom AI alone.
/// </summary>
public static class EnemyRules
{
    public const int FighterAiStyle = 3;

    // The two lists below mirror vanilla NPC.AI_003_Fighters (Terraria 1.4.4), which hardcodes by NPC
    // type which fighters try a closed door. Planning has to agree with it, or a route would lead
    // an enemy into a door vanilla never opens, or around one it would open on its own.

    /// <summary>Types whose fighter AI ignores doors completely (vanilla flag8), so a door is a wall to them.</summary>
    private static bool IgnoresDoors(int type)
    {
        return type is 343 or 47 or 67 or 109 or 110 or 111 or 120 or 163 or 164 or 239 or 168 or 199 or 206
            or (>= 214 and <= 220) or 226 or 243 or 251 or 257 or 258 or (>= 290 and <= 293) or (>= 305 and <= 309)
            or (>= 348 and <= 351) or 379 or (>= 430 and <= 436) or 591 or (>= 380 and <= 383) or 386 or 391
            or (>= 449 and <= 452) or 466 or 464 or 166 or 469 or 468 or 471 or 470 or 480 or 481 or 482 or 411
            or 424 or 409 or (>= 494 and <= 506) or 425 or 427 or 426 or 428 or 580 or 508 or 415 or 419 or 520
            or (>= 524 and <= 527) or 528 or 529 or 530 or 532 or 582 or 624 or 631;
    }

    /// <summary>Types that try a door but never get it open outside a Blood Moon (vanilla flag23).</summary>
    private static bool OpensDoorsOnlyInBloodMoon(int type)
    {
        return type is 3 or 430 or 590 or 331 or 332 or 132 or 161 or (>= 186 and <= 189) or 200 or 223
            or 320 or 321 or 319 or 21 or 324 or 323 or 322 or 44 or 196 or 167 or 77 or 197 or 202 or 203
            or (>= 449 and <= 452) or 481 or 201 or 635;
    }

    /// <summary>
    /// True when this fighter opens or breaks a closed door in its way, so the planner may route
    /// through it. Types missing from both vanilla lists, including modded ones, open doors. The rare
    /// graveyard roll that lets a zombie open a door by chance is ignored: it cannot be planned on.
    /// </summary>
    public static bool CanPassClosedDoors(int npcType, bool bloodMoon, bool getGoodWorld)
    {
        if (IgnoresDoors(npcType))
            return false;
        if (OpensDoorsOnlyInBloodMoon(npcType))
            return bloodMoon && !getGoodWorld;
        return true;
    }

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
