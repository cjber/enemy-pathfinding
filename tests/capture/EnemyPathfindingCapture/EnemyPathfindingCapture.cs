using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.UI;

namespace EnemyPathfindingCapture;

public class EnemyPathfindingCaptureMod : Mod
{
}

/// <summary>
/// Test-only client screenshot helper for scripts/capture.sh. It builds a
/// furnished two- and three-storey house on a wooded stretch of a fresh generated world, sends real enemies
/// after an armoured player and saves the game backbuffer while the mod's own routes run.
/// Never packaged with the mod.
/// </summary>
public class EnemyPathfindingCaptureSystem : ModSystem
{
    const string Prefix = "ENEMY_PATHFINDING_CAPTURE";
    const string CapturePlayerName = "Capture";

    static readonly string[] ShotFiles =
    {
        "house-stuck.png",
        "lead-tower-house.png",
        "lure-totem-pit.png",
        "items.png",
        "config.png",
    };

    // The lead is a night scene in a three-storey house; the pit shows a Lure Totem at the bottom of a trap.
    const int StuckShot = 0;
    const int LeadShot = 1;
    const int PitShot = 2;
    const int CraftShot = 3;
    const int ConfigShot = 4;
    const int PitLeft = 8;
    const int PitRight = 18;
    const int PitDepth = 8;
    const int PitTotemX = 13;

    // Share of the frame height above the ground line, which leaves only a few daylit tiles below it.
    const float GroundLine = 0.86f;
    const int ShotTimeout = 2400;

    // House interior spans x 0..HouseWidth-1; floors are FloorHeight tiles tall.
    const int DayHouseWidth = 16;
    const int NightHouseWidth = 30;
    const int FloorHeight = 6;

    bool active;
    bool done;
    string captureDir = "";
    int shotIndex = -1;
    int savedCount;
    int houseWidth = DayHouseWidth;
    int storeys = 2;
    bool night;
    bool anyRouted;
    int timer;
    bool waitingForSave;
    int configFrames;
    int stuckTicks;
    int baseX;
    int groundY;
    Vector2 cameraFocus;
    float zoom = 2.2f;
    readonly List<int> hostiles = new();
    Mod pathMod;
    GlobalNPC pathGlobal;
    FieldInfo slotField;
    FieldInfo stateField;
    PropertyInfo activeProperty;
    object serverConfig;

    public override void Load()
    {
        active = Environment.GetEnvironmentVariable("ENEMY_PATHFINDING_CAPTURE") == "1";
        if (!active)
            return;
        captureDir = Environment.GetEnvironmentVariable("ENEMY_PATHFINDING_CAPTURE_DIR");
        if (string.IsNullOrEmpty(captureDir))
            captureDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "screenshots");
        Directory.CreateDirectory(captureDir);
        Main.OnPostDraw += OnPostDraw;
    }

    public override void Unload()
    {
        if (active)
            Main.OnPostDraw -= OnPostDraw;
    }

    public override void PostSetupContent()
    {
        if (!active || Main.dedServ)
            return;
        string players = Main.PlayerPath;
        if (string.IsNullOrEmpty(players))
            players = Path.Combine(Main.SavePath, "Players");
        string path = Path.Combine(players, CapturePlayerName + ".plr");
        if (File.Exists(path))
            return;
        Directory.CreateDirectory(players);
        var player = new Player { name = CapturePlayerName, difficulty = 0, statLifeMax = 400, statLife = 400, statManaMax = 200, statMana = 200 };
        PlayerFileData.CreateAndSave(player);
        Mod.Logger.Info($"{Prefix} created capture player");
    }

    public override void OnWorldLoad()
    {
        if (!active || Main.dedServ)
            return;
        Mod mod = ModLoader.GetMod("EnemyPathfinding");
        pathMod = mod;
        Assembly assembly = mod.GetType().Assembly;
        pathGlobal = mod.Find<GlobalNPC>("EnemyPathfindingGlobalNPC");
        Type slotType = assembly.GetType("EnemyPathfinding.Common.NavigatorSlot");
        slotField = pathGlobal.GetType().GetField("Slot", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        stateField = slotType.GetField("State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        activeProperty = assembly.GetType("EnemyPathfinding.Common.NavigatorState").GetProperty("Active");
        serverConfig = ConfigInstance(assembly, "EnemyPathfinding.Common.EnemyPathfindingConfig");
        FindForestSite();
        Mod.Logger.Info($"{Prefix} base=({baseX},{groundY})");
    }

    static object ConfigInstance(Assembly assembly, string typeName)
    {
        MethodInfo method = typeof(ModContent).GetMethod(nameof(ModContent.GetInstance)).MakeGenericMethod(assembly.GetType(typeName));
        return method.Invoke(null, null);
    }

    static void SetFlag(object config, string name, bool value) => config.GetType().GetProperty(name).SetValue(config, value);

    bool Staging => active && !done && !Main.dedServ && !Main.gameMenu && shotIndex >= 0;

    public override void ModifyScreenPosition()
    {
        // The game zooms about the screen centre, so the unzoomed view is centred on the focus.
        if (Staging)
            Main.screenPosition = (cameraFocus - new Vector2(Main.screenWidth, Main.screenHeight) / 2f).Floor();
    }

    public override void ModifyTransformMatrix(ref SpriteViewMatrix transform)
    {
        if (Staging)
            transform.Zoom = new Vector2(zoom);
    }

    public override void PostUpdateEverything()
    {
        if (!active || done || Main.dedServ || Main.gameMenu || waitingForSave)
            return;
        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;
        if (shotIndex < 0)
        {
            StartShot(savedCount);
            return;
        }
        Ambient(player);
        timer++;
        if (timer % 120 == 0)
            LogHostiles();
        bool ready = shotIndex switch
        {
            StuckShot => timer > 300 && StuckReady(),
            LeadShot => timer > 20 && LeadReady(),
            PitShot => timer > 20 && PitReady(),
            _ => timer > 90,
        };
        if (ready)
        {
            if (shotIndex == ConfigShot)
            {
                configFrames = 0;
                ((Terraria.ModLoader.Config.ModConfig)serverConfig).Open(null, null, true, false);
            }
            waitingForSave = true;
        }
        else if (timer > ShotTimeout || (night && timer > 1500 && !anyRouted))
        {
            // No frame is saved: a composition that never showed its point must not land.
            Fail($"{ShotFiles[shotIndex]} never reached its moment after {timer} ticks: {string.Join("; ", hostiles.Select(HostileState))}");
        }
    }

    void StartShot(int index)
    {
        shotIndex = index;
        timer = 0;
        stuckTicks = 0;
        hostiles.Clear();
        Main.hideUI = true;
        Main.playerInventory = false;
        Main.chatMonitor.Clear();
        InGameNotificationsTracker.Clear();
        ClearEntities();
        Player player = Main.LocalPlayer;
        for (int i = 0; i < player.inventory.Length; i++) player.inventory[i].SetDefaults(ItemID.None);
        for (int i = 0; i < player.armor.Length; i++) player.armor[i].SetDefaults(ItemID.None);
        // A buff left from the shot before would show its timer under the hotbar.
        for (int i = player.CountBuffs() - 1; i >= 0; i--) player.DelBuff(i);
        player.selectedItem = 0;
        player.inventory[0].SetDefaults(ItemID.SilverBroadsword);
        player.direction = -1;
        // The day house shows enemies with the mod off; every other shot runs it.
        SetFlag(serverConfig, "Enabled", index != StuckShot);
        night = index == LeadShot;
        houseWidth = night ? NightHouseWidth : DayHouseWidth;
        if (index == LeadShot)
        {
            // The lead wears the Surveyor's Lens, which draws the routes.
            player.AddBuff(BuffID.Shine, 60 * 60 * 30);
            player.armor[5].SetDefaults(ItemOf("SurveyorsLens"));
        }
        anyRouted = false;
        storeys = night ? 3 : 2;
        ResetSite();
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        if (index == PitShot)
        {
            BuildPit();
            Frame(player, 3.2f, PitTotemX + 1, -40, 0, 0.36f);
            // One from each side, so they stop on opposite sides of the totem instead of on top of each other.
            SpawnHostile(0, NPCID.Zombie);
            SpawnHostile(26, NPCID.FemaleZombie);
            SpawnHostile(36, NPCID.BaldZombie);
        }
        else if (index == CraftShot || index == ConfigShot)
        {
            BuildWorkshop();
            Stock(player, 0, ItemOf("LureTotem"), 5);
            Stock(player, 1, ItemOf("SurveyorsLens"), 1);
            Stock(player, 2, ItemID.Wood, 80);
            Stock(player, 3, ItemID.Torch, 30);
            Frame(player, 3.4f, 9, 10, 0, 0.84f);
            Main.hideUI = false;
            Main.playerInventory = false;
        }
        else if (index == LeadShot)
        {
            BuildHouse();
            Frame(player, 2.3f, houseWidth / 2, 13, FloorHeight * (storeys - 1));
            // Walkers of one kind, spread out so none overlaps another on the way in.
            SpawnHostile(-4, NPCID.Zombie);
            SpawnHostile(-12, NPCID.FemaleZombie);
            SpawnHostile(-20, NPCID.BaldZombie);
        }
        else
        {
            BuildHouse();
            Frame(player, 2.6f, 8, 13, FloorHeight);
            SpawnHostile(-8, NPCID.GoblinPeon);
            SpawnHostile(-5, NPCID.GoblinPeon);
        }
        WorldGen.RangeFrame(baseX - 12, groundY - 40, baseX + 40, groundY + 14);
        Mod.Logger.Info($"{Prefix} STAGED {ShotFiles[index]}");
    }

    /// <summary>Stands the player on a tile of the site and centres the frame so the ground sits low in the picture.</summary>
    void Frame(Player player, float shotZoom, int focusTileX, int playerTileX, int standRise, float groundLine = GroundLine)
    {
        zoom = shotZoom;
        player.position = new Vector2((baseX + playerTileX) * 16f + 8f - player.width / 2f, (groundY - standRise) * 16f - player.height);
        player.velocity = Vector2.Zero;
        player.fallStart = player.fallStart2 = (int)(player.position.Y / 16f);
        cameraFocus = new Vector2((baseX + focusTileX) * 16f + 8f, groundY * 16f - (groundLine - 0.5f) * Main.screenHeight / zoom);
    }

    void Ambient(Player player)
    {
        Main.dayTime = !night;
        Main.dayRate = 0.0;
        Main.time = night ? 1500.0 : 16200.0;
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.pumpkinMoon = false;
        Main.snowMoon = false;
        if (shotIndex == StuckShot)
        {
            // Goblins only keep chasing a player above ground in daylight while their invasion is on.
            Main.invasionType = InvasionID.GoblinArmy;
            Main.invasionSize = Main.invasionSizeStart = 1000;
            Main.invasionDelay = 0;
            Main.invasionX = Main.spawnTileX;
        }
        else
        {
            Main.invasionType = 0;
            Main.invasionProgress = 0;
            Main.invasionProgressMax = 0;
            Main.invasionProgressIcon = 0;
            Main.invasionProgressWave = 0;
            Main.invasionProgressDisplayLeft = 0;
            Main.invasionProgressAlpha = 0;
        }
        if (Main.raining)
            Main.StopRain();
        player.statLife = player.statLifeMax2;
        player.statMana = player.statManaMax2;
        player.immune = true;
        player.immuneNoBlink = true;
        player.immuneTime = 2;
        foreach (CombatText text in Main.combatText) text.active = false;
        foreach (PopupText text in Main.popupText) text.active = false;
        // Keep the scene to the enemies staged here: no natural spawns wander in, and nothing dies or leaves.
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active)
                continue;
            if (!hostiles.Contains(i))
            {
                npc.active = false;
                continue;
            }
            npc.life = npc.lifeMax;
            npc.timeLeft = 3000;
            npc.despawnEncouraged = false;
        }
    }

    // Readiness: each shot waits for the moment that shows its point.

    /// <summary>True when the enemy is within 2 tiles of the route still ahead of it and that route shows at least three waypoints.</summary>
    bool OnRoute(NPC npc)
    {
        object state = stateField.GetValue(slotField.GetValue(npc.GetGlobalNPC(pathGlobal)));
        var points = (System.Collections.IList)state.GetType().GetProperty("Path").GetValue(state);
        var path = new List<Vector2>();
        foreach (object point in points)
        {
            Type type = point.GetType();
            path.Add(new Vector2((int)type.GetProperty("X").GetValue(point) * 16f + 8f, (int)type.GetProperty("Y").GetValue(point) * 16f + 8f));
        }
        int start = (int)state.GetType().GetProperty("WaypointIndex").GetValue(state);
        if (path.Count - start < 3)
            return false;
        float best = float.MaxValue;
        for (int i = start; i + 1 < path.Count; i++)
        {
            Vector2 from = path[i];
            Vector2 to = path[i + 1];
            Vector2 span = to - from;
            float along = span.LengthSquared() > 0f ? MathHelper.Clamp(Vector2.Dot(npc.Center - from, span) / span.LengthSquared(), 0f, 1f) : 0f;
            best = Math.Min(best, Vector2.Distance(npc.Center, from + span * along));
        }
        return best <= 32f;
    }

    /// <summary>
    /// With the mod off, every goblin has come in, stands on the ground floor under the upper floor and
    /// has stayed there for a while. A goblin that gets upstairs fails the run: the shot would be untrue.
    /// </summary>
    bool StuckReady()
    {
        bool allBelow = true;
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            float tileX = npc.Center.X / 16f - baseX;
            if (npc.active && tileX > 0f && tileX < houseWidth && npc.Bottom.Y < (groundY - FloorHeight + 1) * 16f)
                Fail($"{ShotFiles[shotIndex]}: a goblin reached the upper floor without the mod");
            if (!npc.active || !InFrame(npc.Center, 16f) || npc.velocity.Y != 0f || tileX <= 1f || tileX >= houseWidth)
                allBelow = false;
        }
        stuckTicks = allBelow ? stuckTicks + 1 : 0;
        return stuckTicks >= 240;
    }

    /// <summary>
    /// The lead moment: a routed zombie is on the second floor or higher and still on its route.
    /// </summary>
    bool LeadReady()
    {
        bool climbing = false;
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            if (!npc.active || !InFrame(npc.Center, 10f) || !Routed(npc))
                continue;
            anyRouted = true;
            // Past the first floor gap: standing on the second floor or higher, still following the line.
            if (npc.Bottom.Y <= (groundY - FloorHeight) * 16f + 4f && OnRoute(npc))
                climbing = true;
        }
        return climbing;
    }

    void LogHostiles()
    {
        foreach (int index in hostiles)
        {
            Mod.Logger.Info($"{Prefix} t={timer} {HostileState(index)}");
        }
    }

    string HostileState(int index)
    {
        NPC npc = Main.npc[index];
        bool routed = false;
        try { routed = Routed(npc); } catch (Exception e) { Mod.Logger.Warn($"{Prefix} routed probe failed: {e.Message}"); }
        return $"npc={npc.type} active={npc.active} tile=({npc.Center.X / 16f - baseX:0.0},{groundY - npc.Bottom.Y / 16f:0.0}) vel=({npc.velocity.X:0.0},{npc.velocity.Y:0.0}) routed={routed} {Tracking(npc)}";
    }

    /// <summary>The mod's own stuck tracking for one enemy, so a staging that never plans can be told apart from one that fails to plan.</summary>
    string Tracking(NPC npc)
    {
        try
        {
            object slot = slotField.GetValue(npc.GetGlobalNPC(pathGlobal));
            object tracker = slot.GetType().GetField("Tracker").GetValue(slot);
            object state = stateField.GetValue(slot);
            object noProgress = tracker.GetType().GetProperty("NoProgressTicks").GetValue(tracker);
            object cooldown = state.GetType().GetProperty("CooldownTicks").GetValue(state);
            return $"target={npc.target} collideX={npc.collideX} noProgress={noProgress} cooldown={cooldown}";
        }
        catch (Exception e)
        {
            return $"tracking probe failed: {e.Message}";
        }
    }

    bool Routed(NPC npc)
    {
        object slot = slotField.GetValue(npc.GetGlobalNPC(pathGlobal));
        return (bool)activeProperty.GetValue(stateField.GetValue(slot));
    }

    bool InFrame(Vector2 point, float margin)
    {
        Vector2 offset = point - cameraFocus;
        return Math.Abs(offset.X) <= Main.screenWidth / 2f / zoom - margin && Math.Abs(offset.Y) <= Main.screenHeight / 2f / zoom - margin;
    }

    // Terrain: the site is levelled flat, then the house is built on it.

    static void Wipe(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = false;
        tile.WallType = WallID.None;
        tile.LiquidAmount = 0;
    }

    static void Put(int x, int y, ushort type)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = type;
        tile.Slope = SlopeType.Solid;
        tile.IsHalfBlock = false;
        tile.IsActuated = false;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        tile.LiquidAmount = 0;
    }

    void Wall(int x, int y, ushort wall) => Main.tile[baseX + x, groundY - y].WallType = wall;

    void Solid(int x, int y, ushort type) => Put(baseX + x, groundY - y, type);

    /// <summary>Clears trees and anything else above the site and lays level grass over fresh dirt.</summary>
    void ResetSite()
    {
        for (int x = -48; x <= 44; x++)
        {
            for (int y = groundY - 36; y < groundY; y++)
                Wipe(baseX + x, y);
            Put(baseX + x, groundY, TileID.Grass);
            for (int y = groundY + 1; y <= groundY + 9; y++)
                Put(baseX + x, y, TileID.Dirt);
        }
    }

    /// <summary>A furnished wooden house of two or three storeys: a door and window on the left, stairs of platforms through holes in each floor.</summary>
    void BuildHouse()
    {
        int top = FloorHeight * storeys + 1;
        int right = houseWidth;
        // Walls, floors and roof.
        for (int x = -1; x <= right; x++)
        {
            for (int y = 0; y <= top; y++)
            {
                bool shell = x == -1 || x == right || y == top || (y % FloorHeight == 0 && y > 0 && y < top);
                if (shell)
                    Solid(x, y, TileID.WoodBlock);
                else
                    Wall(x, y, WallID.Wood);
            }
        }
        int roofSteps = storeys == 2 ? 5 : 3;
        for (int step = 0; step < roofSteps; step++)
        {
            for (int x = -2 + step * 2; x <= right + 1 - step * 2; x++)
                Solid(x, top + 1 + step, TileID.WoodBlock);
        }
        for (int floor = 1; floor < storeys; floor++)
        {
            int baseRow = (floor - 1) * FloorHeight;
            bool odd = floor % 2 == 1;
            // The hole in each floor sits over its top stair.
            for (int x = odd ? 8 : 1; x <= (odd ? 11 : 4); x++)
                Wipe(baseX + x, groundY - floor * FloorHeight);
            // Stair platforms, each two tiles above the last.
            for (int x = odd ? 3 : 5; x <= (odd ? 5 : 7); x++)
                Solid(x, baseRow + 2, TileID.Platforms);
            for (int x = odd ? 8 : 1; x <= (odd ? 11 : 4); x++)
                Solid(x, baseRow + 4, TileID.Platforms);
        }
        // Windows let light in.
        for (int floor = 0; floor < storeys; floor++)
        {
            for (int y = floor * FloorHeight + 3; y <= floor * FloorHeight + 4; y++)
            {
                if (floor > 0)
                    Solid(-1, y, TileID.Glass);
                Solid(right, y, TileID.Glass);
            }
        }
        WorldGen.RangeFrame(baseX - 4, groundY - 36, baseX + right + 4, groundY + 2);
        for (int y = 1; y <= 3; y++)
            Wipe(baseX - 1, groundY - y);
        // At night a closed door stands in the doorway: zombies break doors down during a Blood Moon.
        bool door = night && WorldGen.PlaceDoor(baseX - 1, groundY - 2, TileID.ClosedDoor);
        if (door)
            WorldGen.OpenDoor(baseX - 1, groundY - 2, 1);
        // Furniture and light.
        bool table = WorldGen.PlaceObject(baseX + 13, groundY - 1, TileID.Tables, true, 0);
        bool chair = WorldGen.PlaceObject(baseX + 11, groundY - 1, TileID.Chairs, true, 0, 0, -1, 1);
        bool bed = WorldGen.PlaceObject(baseX + 2, groundY - FloorHeight - 1, TileID.Beds, true, 0, 0, -1, 1);
        bool bookcase = WorldGen.PlaceObject(baseX + (storeys == 2 ? 6 : 13), groundY - FloorHeight - 1, TileID.Bookcases, true, 0);
        if (storeys == 3)
            WorldGen.PlaceObject(baseX + 9, groundY - FloorHeight * 2 - 1, TileID.Beds, true, 0, 0, -1, 1);
        if (night)
        {
            // The rooms of the wide house: a workbench and bookcase on the ground floor, tables and chairs above.
            WorldGen.PlaceObject(baseX + 19, groundY - 1, TileID.WorkBenches, true, 0);
            WorldGen.PlaceObject(baseX + 25, groundY - 1, TileID.Bookcases, true, 0);
            for (int floor = 1; floor < storeys; floor++)
            {
                int row = groundY - floor * FloorHeight - 1;
                WorldGen.PlaceObject(baseX + 20, row, TileID.Tables, true, 0);
                WorldGen.PlaceObject(baseX + 18, row, TileID.Chairs, true, 0, 0, -1, 1);
                WorldGen.PlaceObject(baseX + 26, row, TileID.Bookcases, true, 0);
            }
        }
        for (int floor = 0; floor < storeys; floor++)
        {
            // A few wall torches where a player would hang them; the day house keeps its even row.
            int[] torchXs = night ? new[] { 6, 16, 23 } : new[] { 1, 12, 15 };
            foreach (int x in torchXs)
                WorldGen.PlaceTile(baseX + x, groundY - floor * FloorHeight - 4, TileID.Torches, true);
        }
        WorldGen.RangeFrame(baseX - 4, groundY - 36, baseX + right + 4, groundY + 2);
        Mod.Logger.Info($"{Prefix} house door={door} table={table} chair={chair} bed={bed} bookcase={bookcase}");
    }

    int ItemOf(string item) => pathMod.Find<ModItem>(item).Type;

    static void Stock(Player player, int slot, int type, int stack)
    {
        player.inventory[slot].SetDefaults(type);
        player.inventory[slot].stack = stack;
    }

    /// <summary>A stone-brick pit with spikes at both edges and a Lure Totem standing in the middle of its floor.</summary>
    void BuildPit()
    {
        // Open the grass over the pit.
        for (int x = PitLeft; x <= PitRight; x++)
            Wipe(baseX + x, groundY);
        for (int x = PitLeft - 1; x <= PitRight + 1; x++)
        {
            for (int y = 1; y <= PitDepth + 1; y++)
            {
                bool shell = x == PitLeft - 1 || x == PitRight + 1 || y == PitDepth + 1;
                if (shell)
                {
                    Solid(x, -y, TileID.GrayBrick);
                }
                else
                {
                    Wipe(baseX + x, groundY + y);
                    Wall(x, -y, WallID.GrayBrick);
                }
            }
        }
        foreach (int x in new[] { PitLeft, PitLeft + 1, PitRight - 1, PitRight })
            WorldGen.PlaceTile(baseX + x, groundY + PitDepth, TileID.Spikes, true);
        foreach (int x in new[] { PitLeft + 1, PitRight - 1 })
            WorldGen.PlaceTile(baseX + x, groundY + 4, TileID.Torches, true);
        ushort totem = (ushort)pathMod.Find<ModTile>("LureTotemTile").Type;
        for (int cell = 0; cell < 2; cell++)
        {
            Put(baseX + PitTotemX, groundY + PitDepth - 1 + cell, totem);
            Main.tile[baseX + PitTotemX, groundY + PitDepth - 1 + cell].TileFrameY = (short)(cell * 18);
        }
        // A few torches along the rim, where a player would light the approach.
        foreach (int x in new[] { 2, 24, 30 })
            WorldGen.PlaceTile(baseX + x, groundY - 1, TileID.Torches, true);
        WorldGen.RangeFrame(baseX - 4, groundY - 10, baseX + 40, groundY + PitDepth + 3);
    }

    /// <summary>A workbench and an anvil on the grass, close enough for the player to craft at both.</summary>
    void BuildWorkshop()
    {
        bool bench = WorldGen.PlaceObject(baseX + 8, groundY - 1, TileID.WorkBenches, true, 0);
        bool anvil = WorldGen.PlaceObject(baseX + 13, groundY - 1, TileID.Anvils, true, 0);
        ushort totem = (ushort)pathMod.Find<ModTile>("LureTotemTile").Type;
        for (int cell = 0; cell < 2; cell++)
        {
            Put(baseX + 12, groundY - 2 + cell, totem);
            Main.tile[baseX + 12, groundY - 2 + cell].TileFrameY = (short)(cell * 18);
        }
        Mod.Logger.Info($"{Prefix} workshop bench={bench} anvil={anvil}");
    }

    /// <summary>The pit moment: the totem holds a zombie standing on the pit floor on each side of it, and neither hides it.</summary>
    bool PitReady()
    {
        bool left = false;
        bool right = false;
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            if (!npc.active || HeldTicks(npc) <= 0 || npc.velocity.Y != 0f || npc.Bottom.Y <= (groundY + PitDepth - 1) * 16f)
                continue;
            float fromTotem = npc.Center.X / 16f - (baseX + PitTotemX + 0.5f);
            left |= fromTotem < -1.2f;
            right |= fromTotem > 1.2f;
        }
        return left && right;
    }

    int HeldTicks(NPC npc)
    {
        object slot = slotField.GetValue(npc.GetGlobalNPC(pathGlobal));
        object lure = slot.GetType().GetField("Lure").GetValue(slot);
        return (int)lure.GetType().GetProperty("HeldTicks").GetValue(lure);
    }

    void SpawnHostile(int tileX, int type)
    {
        float x = (baseX + tileX) * 16f + 8f;
        float y = groundY * 16f;
        int index = NPC.NewNPC(new EntitySource_Misc("capture"), (int)x, (int)y, type);
        if (index < 0 || index >= Main.maxNPCs)
        {
            Fail($"enemy {type} did not spawn");
            return;
        }
        NPC npc = Main.npc[index];
        npc.position.Y = y - npc.height;
        npc.velocity = Vector2.Zero;
        npc.direction = npc.spriteDirection = 1;
        npc.lifeMax = npc.life = 5000;
        npc.TargetClosest();
        hostiles.Add(index);
    }

    static void Wear(Player player, int helmet, int body, int legs)
    {
        player.armor[0].SetDefaults(helmet);
        player.armor[1].SetDefaults(body);
        player.armor[2].SetDefaults(legs);
        player.armor[3].SetDefaults(ItemID.Aglet);
        player.armor[4].SetDefaults(ItemID.Shackle);
    }

    static void ClearEntities()
    {
        foreach (NPC npc in Main.npc) npc.active = false;
        foreach (Item item in Main.item) item.active = false;
        foreach (Projectile projectile in Main.projectile) projectile.active = false;
        foreach (Gore gore in Main.gore) gore.active = false;
        foreach (Dust dust in Main.dust) dust.active = false;
    }

    /// <summary>Picks the flattest stretch of natural, wooded grassland near spawn.</summary>
    void FindForestSite()
    {
        const int reach = 26;
        const int core = 14;
        int left = Math.Max(200, Main.spawnTileX - 800);
        int right = Math.Min(Main.maxTilesX - 200, Main.spawnTileX + 800);
        var surface = new int[right - left + 1];
        for (int x = left; x <= right; x++)
            surface[x - left] = GrassSurface(x);
        int best = int.MinValue;
        for (int x = left + reach; x <= right - reach; x++)
        {
            int trees = 0;
            int coreLow = int.MaxValue, coreHigh = 0, low = int.MaxValue, high = 0;
            bool grass = true;
            for (int dx = -reach; dx <= reach && grass; dx++)
            {
                int y = surface[x + dx - left];
                grass = y > 0;
                low = Math.Min(low, y);
                high = Math.Max(high, y);
                if (Math.Abs(dx) <= core)
                {
                    coreLow = Math.Min(coreLow, y);
                    coreHigh = Math.Max(coreHigh, y);
                }
                if (grass && Main.tile[x + dx, y - 1].HasTile && Main.tile[x + dx, y - 1].TileType == TileID.Trees)
                    trees++;
            }
            int score = trees * 2 - (coreHigh - coreLow) * 6 - (high - low);
            if (!grass || score <= best)
                continue;
            best = score;
            baseX = x - 10;
            groundY = surface[x - left];
        }
        if (best == int.MinValue)
            Fail("no wooded grassland near spawn");
    }

    /// <summary>The y of open-air grass in a column, or 0 when the surface there is anything else.</summary>
    static int GrassSurface(int x)
    {
        for (int y = Main.spawnTileY - 60; y < Main.spawnTileY + 60; y++)
        {
            Tile tile = Main.tile[x, y];
            if (tile.LiquidAmount > 0 || tile.WallType != WallID.None)
                return 0;
            if (tile.HasTile && Main.tileSolid[tile.TileType])
                return tile.TileType == TileID.Grass ? y : 0;
        }
        return 0;
    }

    void OnPostDraw(GameTime gameTime)
    {
        if (!waitingForSave || done)
            return;
        // The settings menu pauses world updates. Let it render before reading the backbuffer.
        if (shotIndex == ConfigShot && ++configFrames < 45)
            return;
        string name = ShotFiles[shotIndex];
        try
        {
            SaveScreenshot(Path.Combine(captureDir, name));
        }
        catch (Exception exception)
        {
            Fail($"could not save {name}: {exception}");
            return;
        }
        Mod.Logger.Info($"{Prefix} SAVED {name}");
        waitingForSave = false;
        shotIndex = -1;
        if (++savedCount < ShotFiles.Length)
            return;
        done = true;
        Mod.Logger.Info($"{Prefix} DONE");
        Main.instance.Exit();
    }

    void SaveScreenshot(string path)
    {
        GraphicsDevice graphics = Main.instance.GraphicsDevice;
        int width = graphics.PresentationParameters.BackBufferWidth;
        int height = graphics.PresentationParameters.BackBufferHeight;
        var data = new Color[width * height];
        graphics.GetBackBufferData(data);
        using var texture = new Texture2D(graphics, width, height);
        texture.SetData(data);
        using FileStream stream = File.Create(path);
        texture.SaveAsPng(stream, width, height);
    }

    void Fail(string message)
    {
        Mod.Logger.Error($"{Prefix} FAIL {message}");
        done = true;
        Main.instance.Exit();
    }
}
