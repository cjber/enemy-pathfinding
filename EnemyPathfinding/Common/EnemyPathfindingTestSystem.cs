using System;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EnemyPathfinding.Common;

/// <summary>
/// Server-side checks run by scripts/smoke.sh when ENEMY_PATHFINDING_TEST=1. They log PASS/FAIL
/// lines that the smoke script reads; the normal game never sets the variable.
/// </summary>
public sealed class EnemyPathfindingTestSystem : ModSystem
{
    private const string Prefix = "ENEMY_PATHFINDING_TEST";

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("ENEMY_PATHFINDING_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int passed = 0;
        int failed = 0;

        void Check(string name, bool ok)
        {
            if (ok)
                passed++;
            else
                failed++;
            Mod.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}");
        }

        EnemyPathfindingSystem system = ModContent.GetInstance<EnemyPathfindingSystem>();
        Check("pathfinding system loaded", system != null);

        EnemyPathfindingConfig config = ModContent.GetInstance<EnemyPathfindingConfig>();
        Check("server config loaded", config != null);
        if (config != null)
        {
            Check("pathfinding enabled by default", config.Enabled);
            Check("search range defaults to 60 tiles", config.SearchRangeTiles == 60);
            Check("maximum jump defaults to 4 tiles", config.MaxJumpTiles == 4);
        }

        EnemyPathfindingClientConfig clientConfig = ModContent.GetInstance<EnemyPathfindingClientConfig>();
        Check("client config loaded", clientConfig != null);
        if (clientConfig != null)
            Check("debug overlay defaults to off", !clientConfig.ShowPathDebug);

        Check("server config name is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.DisplayName"));
        Check("enable setting label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.Enabled.Label"));
        Check("enable setting tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.Enabled.Tooltip"));
        Check("search range label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.SearchRangeTiles.Label"));
        Check("search range tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.SearchRangeTiles.Tooltip"));
        Check("maximum jump label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxJumpTiles.Label"));
        Check("maximum jump tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxJumpTiles.Tooltip"));
        Check("client config name is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingClientConfig.DisplayName"));
        Check("debug overlay label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingClientConfig.ShowPathDebug.Label"));
        Check("debug overlay tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingClientConfig.ShowPathDebug.Tooltip"));

        Check("eligibility rule accepts a fighter-AI ground enemy", EnemyRules.IsEligible(true, 100, false, false, false, false, false, false, EnemyRules.FighterAiStyle, false, false));

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    // Language.Exists is true for a key with an empty value, so a missing translation that tModLoader
    // filled in with "" would pass; compare the text instead.
    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
