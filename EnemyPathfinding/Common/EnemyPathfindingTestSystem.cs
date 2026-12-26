using System;
using System.Collections.Generic;
using EnemyPathfinding.Content;
using Microsoft.Xna.Framework;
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
            Check("maximum drop defaults to 18 tiles", config.MaxFallTiles == 18);
            Check("stuck delay defaults to 30 ticks", config.StuckTicks == 30);
            Check("route plans per tick default to 2", config.MaxPlansPerTick == 2);
            Check("liquid avoidance defaults to on", config.AvoidLiquids);
            Check("excluded enemies defaults to empty", config.ExcludedNpcs != null && config.ExcludedNpcs.Count == 0);
        }

        Check("server config name is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.DisplayName"));
        Check("enable setting label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.Enabled.Label"));
        Check("enable setting tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.Enabled.Tooltip"));
        Check("search range label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.SearchRangeTiles.Label"));
        Check("search range tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.SearchRangeTiles.Tooltip"));
        Check("maximum jump label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxJumpTiles.Label"));
        Check("maximum jump tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxJumpTiles.Tooltip"));
        Check("maximum drop label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxFallTiles.Label"));
        Check("maximum drop tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxFallTiles.Tooltip"));
        Check("stuck delay label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.StuckTicks.Label"));
        Check("stuck delay tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.StuckTicks.Tooltip"));
        Check("route plans per tick label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxPlansPerTick.Label"));
        Check("route plans per tick tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.MaxPlansPerTick.Tooltip"));
        Check("liquid avoidance label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.AvoidLiquids.Label"));
        Check("liquid avoidance tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.AvoidLiquids.Tooltip"));
        Check("excluded enemies label is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.ExcludedNpcs.Label"));
        Check("excluded enemies tooltip is localised", IsLocalised("Mods.EnemyPathfinding.Configs.EnemyPathfindingConfig.ExcludedNpcs.Tooltip"));
        Check("lure totem item is named", IsLocalised("Mods.EnemyPathfinding.Items.LureTotem.DisplayName"));
        Check("lure totem item has a tooltip", IsLocalised("Mods.EnemyPathfinding.Items.LureTotem.Tooltip"));
        Check("lure totem tile has a map entry", IsLocalised("Mods.EnemyPathfinding.Tiles.LureTotemTile.MapEntry"));
        Check("surveyor's lens is named", IsLocalised("Mods.EnemyPathfinding.Items.SurveyorsLens.DisplayName"));
        Check("surveyor's lens has a tooltip", IsLocalised("Mods.EnemyPathfinding.Items.SurveyorsLens.Tooltip"));

        var totemItem = new Item();
        totemItem.SetDefaults(ModContent.ItemType<LureTotem>());
        Check("the lure totem item places the totem tile", totemItem.createTile == ModContent.TileType<LureTotemTile>());
        var lensItem = new Item();
        lensItem.SetDefaults(ModContent.ItemType<SurveyorsLens>());
        Check("the surveyor's lens is an accessory", lensItem.accessory);
        Check("the lure totem has a recipe", HasRecipe(ModContent.ItemType<LureTotem>()));
        Check("the surveyor's lens has a recipe", HasRecipe(ModContent.ItemType<SurveyorsLens>()));

        Check("eligibility rule accepts a fighter-AI ground enemy", EnemyRules.IsEligible(true, 100, false, false, false, false, false, false, EnemyRules.FighterAiStyle, false, false));
        Check("eligibility rule rejects an excluded enemy", !EnemyRules.IsEligible(true, 100, false, false, false, false, false, false, EnemyRules.FighterAiStyle, false, false, excluded: true));
        Check("eligibility rule rejects an immortal enemy", !EnemyRules.IsEligible(true, 100, false, false, false, false, false, false, EnemyRules.FighterAiStyle, false, false, immortal: true));
        Check("eligibility rule rejects an enemy that takes no damage", !EnemyRules.IsEligible(true, 100, false, false, false, false, false, false, EnemyRules.FighterAiStyle, false, false, dontTakeDamage: true));

        var backoff = new NavigatorState();
        backoff.RecordPlanFailure(60, 300);
        bool firstFailure = backoff.FailureCount == 1 && backoff.CooldownTicks == 60;
        backoff.RecordPlanFailure(60, 300);
        Check("failed plans back off exponentially", firstFailure && backoff.FailureCount == 2 && backoff.CooldownTicks == 120);

        if (system != null)
        {
            Check("no stale routes after world load", system.ActiveRouteCount == 0);
            RunWorldChecks(system, Check);
        }

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    private static void RunWorldChecks(EnemyPathfindingSystem system, Action<string, bool> check)
    {
        int arenaX = Math.Clamp(Main.spawnTileX - 25, 10, Main.maxTilesX - 80);
        int baseY = 80;
        int width = 50;
        int top = baseY - 25;
        ushort stone = TileID.Stone;
        ushort platform = TileID.Platforms;

        ClearArena(arenaX - 4, top, width + 8, 50);

        // Wall and ledge: the route must sample solid tiles and climb a three tile ledge.
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, baseY, stone);
        for (int x = arenaX + 10; x <= arenaX + 16; x++)
        {
            for (int y = baseY - 3; y < baseY; y++)
                SetTile(x, y, stone);
        }
        bool ledgePlanned = system.TryPlanRoute(
            arenaX + 4, baseY - 1, arenaX + 13, baseY - 4, 3, 3, 60, 4, 18, true, false,
            out List<TilePoint> ledgePath,
            out TilePoint ledgeGoal);
        check(
            "world planner routes up a three tile ledge",
            ledgePlanned && ledgeGoal == new TilePoint(arenaX + 13, baseY - 4)
            && ledgePath.Count >= 2 && Math.Abs(ledgePath[^1].X - (arenaX + 13)) <= 1 && ledgePath[^1].Y == baseY - 4);

        // Gap: the route must jump across missing floor tiles.
        ClearArena(arenaX - 4, top, width + 8, 50);
        for (int x = arenaX; x < arenaX + width; x++)
        {
            if (x == arenaX + 10 || x == arenaX + 11)
                continue;
            SetTile(x, baseY, stone);
        }
        bool gapPlanned = system.TryPlanRoute(
            arenaX + 4, baseY - 1, arenaX + 18, baseY - 1, 3, 3, 60, 4, 18, true, false,
            out List<TilePoint> gapPath,
            out _);
        check("world planner jumps a gap in the floor", gapPlanned && HasLongStep(gapPath));

        // Platform: a platform-only floor must still count as ground.
        ClearArena(arenaX - 4, top, width + 8, 50);
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, baseY, stone);
        for (int x = arenaX + 8; x <= arenaX + 12; x++)
            SetTile(x, baseY, platform);
        bool platformPlanned = system.TryPlanRoute(
            arenaX + 4, baseY - 1, arenaX + 18, baseY - 1, 3, 3, 60, 4, 18, true, false,
            out List<TilePoint> platformPath,
            out _);
        check(
            "world planner walks across a platform floor",
            platformPlanned && platformPath.Count >= 2 && platformPath.Exists(p => p.X >= arenaX + 8 && p.X <= arenaX + 12));

        // Liquid: a pool wider than a jump must be avoided when enabled and crossed when disabled.
        ClearArena(arenaX - 4, top, width + 8, 50);
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, baseY, stone);
        for (int x = arenaX + 8; x <= arenaX + 15; x++)
            SetLiquid(x, baseY - 1, 255);
        bool avoided = system.TryPlanRoute(
            arenaX + 4, baseY - 1, arenaX + 22, baseY - 1, 3, 3, 60, 4, 18, true, false,
            out List<TilePoint> avoidedPath,
            out _);
        bool crossed = system.TryPlanRoute(
            arenaX + 4, baseY - 1, arenaX + 22, baseY - 1, 3, 3, 60, 4, 18, false, false,
            out List<TilePoint> crossedPath,
            out _);
        check("world planner avoids a wide liquid pool", !avoided && avoidedPath.Count == 0);
        check("world planner crosses liquid when avoidance is off", crossed && crossedPath.Count >= 2);

        // Door: a closed door in a wall is a route for door openers and a wall for the rest.
        ClearArena(arenaX - 4, top, width + 8, 50);
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, baseY, stone);
        for (int y = baseY - 13; y < baseY; y++)
            SetTile(arenaX + 20, y, stone);
        for (int y = baseY - 3; y < baseY; y++)
            SetTile(arenaX + 20, y, TileID.ClosedDoor);
        bool doorPlanned = system.TryPlanRoute(
            arenaX + 15, baseY - 1, arenaX + 25, baseY - 1, 3, 3, 60, 4, 18, true, true,
            out List<TilePoint> doorPath,
            out _);
        bool doorBlocked = system.TryPlanRoute(
            arenaX + 15, baseY - 1, arenaX + 25, baseY - 1, 3, 3, 60, 4, 18, true, false,
            out List<TilePoint> blockedPath,
            out _);
        check("world planner routes through a closed door for door openers", doorPlanned && doorPath.Exists(p => p.X == arenaX + 20));
        check("world planner treats a closed door as a wall otherwise", !doorBlocked && blockedPath.Count == 0);

        // Lure totem: the system finds a placed totem by its lower cell and the planner reaches it over a wall.
        ClearArena(arenaX - 4, top, width + 8, 50);
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, baseY, stone);
        for (int x = arenaX + 12; x <= arenaX + 13; x++)
        {
            for (int y = baseY - 3; y < baseY; y++)
                SetTile(x, y, stone);
        }
        int totemX = arenaX + 20;
        PlaceTotem(totemX, baseY - 1);
        var totems = ModContent.GetInstance<LureTotemSystem>();
        totems.Refresh(new[] { (arenaX + 4, baseY - 2) });
        check("the lure totem system finds a placed totem", totems.Totems.Count == 1 && totems.Totems[0] == new TilePoint(totemX, baseY - 1) && totems.IsTotem(totems.Totems[0]));
        check("an enemy far from the player picks the totem", LureRules.Nearest(totems.Totems, arenaX + 4, baseY - 1, 60) == 0);
        bool totemPlanned = system.TryPlanRoute(
            arenaX + 4, baseY - 1, totemX, baseY - 1, 3, 1, 60, 4, 18, true, false,
            out List<TilePoint> totemPath,
            out TilePoint totemGoal);
        check("world planner routes over a wall to a lure totem", totemPlanned && totemGoal == new TilePoint(totemX, baseY - 1) && totemPath.Exists(p => p.X == arenaX + 12 || p.X == arenaX + 13));
        Tile broken = Main.tile[totemX, baseY - 1];
        broken.HasTile = false;
        totems.Refresh(new[] { (arenaX + 4, baseY - 2) });
        check("a broken totem leaves the list", totems.Totems.Count == 0);

        ClearArena(arenaX - 4, top, width + 8, 50);

        // Totem checks run the zombie's full update with a stand-in player, below the sky layer so it
        // falls with normal gravity. The game tick stands still here, so the plan cap must not run out.
        int lureY = (int)(Main.worldSurface * 0.7);
        ClearArena(arenaX - 4, lureY - 25, width + 8, 30);
        for (int x = arenaX; x < arenaX + width; x++)
            SetTile(x, lureY, stone);
        bool wasDay = Main.dayTime;
        Player player = Main.player[0];
        bool wasActive = player.active;
        Vector2 wasAt = player.position;
        EnemyPathfindingConfig config = ModContent.GetInstance<EnemyPathfindingConfig>();
        int maxPlans = config.MaxPlansPerTick;
        Main.dayTime = false;
        player.active = true;
        player.position = new Vector2((arenaX + 40) * 16, lureY * 16 - player.height);
        config.MaxPlansPerTick = int.MaxValue;

        // Lure release: standing at a totem must not read to vanilla AI as being stuck, or the enemy
        // walks away from the player afterwards.
        int lureX = arenaX + 15;
        PlaceTotem(lureX, lureY - 1);
        totems.Refresh(new[] { (lureX, lureY - 2) });
        int lured = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("EnemyPathfindingTest"), (lureX - 3) * 16, lureY * 16, NPCID.Zombie);
        NPC zombie = Main.npc[lured];
        LureHold hold = zombie.GetGlobalNPC<EnemyPathfindingGlobalNPC>().Slot.Lure;
        for (int tick = 0; tick < 900 && !hold.Ignoring; tick++)
            zombie.UpdateNPC(lured);
        bool released = hold.Ignoring;
        for (int tick = 0; tick < 120; tick++)
            zombie.UpdateNPC(lured);
        check("an enemy released by a totem heads back to the player", released && zombie.Center.X > (lureX + 2) * 16);
        zombie.active = false;

        // Pit: an enemy wider than a tile must clear the rim on either side to drop in to the totem.
        ClearArena(arenaX - 4, lureY - 25, width + 8, 25);
        int pitX = arenaX + 15;
        for (int x = arenaX; x < arenaX + width; x++)
        {
            for (int y = lureY; y <= lureY + 4; y++)
            {
                if (y < lureY + 4 && x >= pitX - 4 && x < pitX + 4)
                    Main.tile[x, y].ClearEverything();
                else
                    SetTile(x, y, stone);
            }
        }
        PlaceTotem(pitX, lureY + 3);
        totems.Refresh(new[] { (pitX, lureY + 2) });
        foreach (int start in new[] { -9, 9 })
        {
            int diver = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("EnemyPathfindingTest"), (pitX + start) * 16, lureY * 16, NPCID.Zombie);
            NPC npc = Main.npc[diver];
            float pitFloor = (lureY + 4) * 16;
            for (int tick = 0; tick < 300 && npc.Bottom.Y < pitFloor; tick++)
                npc.UpdateNPC(diver);
            check($"an enemy drops into a pit from the {(start < 0 ? "left" : "right")} to reach a totem", npc.Bottom.Y >= pitFloor);
            npc.active = false;
        }

        config.MaxPlansPerTick = maxPlans;
        player.active = wasActive;
        player.position = wasAt;
        Main.dayTime = wasDay;
        ClearArena(arenaX - 4, lureY - 25, width + 8, 30);
        totems.Refresh(new[] { (pitX, lureY + 2) });
        ClearArena(arenaX - 4, top, width + 8, 50);

        // Slot reuse: a fresh spawn in a freed NPC slot must not inherit the dead enemy's route.
        int first = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("EnemyPathfindingTest"), (arenaX + 5) * 16, (baseY - 5) * 16, NPCID.Zombie);
        if (first >= 0 && first < Main.maxNPCs)
        {
            NavigatorSlot slot = Main.npc[first].GetGlobalNPC<EnemyPathfindingGlobalNPC>().Slot;
            slot.State.SetPath(new List<TilePoint> { new(arenaX, baseY - 1), new(arenaX + 3, baseY - 1) }, new TilePoint(arenaX + 3, baseY - 1));
            bool routed = system.ActiveRouteCount == 1;
            Main.npc[first].active = false;
            int second = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("EnemyPathfindingTest"), (arenaX + 6) * 16, (baseY - 5) * 16, NPCID.Zombie);
            check(
                "a new spawn in a freed slot starts without a route",
                routed && second == first && !Main.npc[second].GetGlobalNPC<EnemyPathfindingGlobalNPC>().Slot.State.Active && system.ActiveRouteCount == 0);
            Main.npc[second].active = false;
        }
        else
        {
            check("test zombie spawned for the slot reuse check", false);
        }
    }

    private static void ClearArena(int left, int top, int width, int height)
    {
        int right = Math.Min(Main.maxTilesX, left + width);
        int bottom = Math.Min(Main.maxTilesY, top + height);
        for (int x = Math.Max(0, left); x < right; x++)
        {
            for (int y = Math.Max(0, top); y < bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                tile.HasTile = false;
                tile.TileType = TileID.Dirt;
                tile.IsActuated = false;
                tile.LiquidAmount = 0;
            }
        }
    }

    private static void SetTile(int x, int y, ushort type)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = type;
        tile.IsActuated = false;
        tile.LiquidAmount = 0;
    }

    private static void PlaceTotem(int x, int feetY)
    {
        ushort type = (ushort)ModContent.TileType<LureTotemTile>();
        for (int cell = 0; cell < 2; cell++)
        {
            Tile tile = Main.tile[x, feetY - 1 + cell];
            tile.HasTile = true;
            tile.TileType = type;
            tile.TileFrameX = 0;
            tile.TileFrameY = (short)(cell * LureTotemTile.BottomFrameY);
        }
    }

    private static bool HasRecipe(int itemType)
    {
        foreach (Recipe recipe in Main.recipe)
        {
            if (recipe.createItem.type == itemType)
                return true;
        }
        return false;
    }

    private static void SetLiquid(int x, int y, byte amount)
    {
        Tile tile = Main.tile[x, y];
        tile.LiquidAmount = amount;
    }

    private static bool HasLongStep(List<TilePoint> path)
    {
        for (int i = 1; i < path.Count; i++)
        {
            if (Math.Abs(path[i].X - path[i - 1].X) > 1)
                return true;
        }
        return false;
    }

    // Language.Exists is true for a key with an empty value, so a missing translation that tModLoader
    // filled in with "" would pass; compare the text instead.
    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
