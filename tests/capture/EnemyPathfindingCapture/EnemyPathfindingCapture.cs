using System;
using System.Collections.Generic;
using System.IO;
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
/// Test-only client screenshot helper for scripts/capture.sh. It builds a stepped cliff and a
/// furnished two-storey house on a wooded stretch of a fresh generated world, sends real enemies
/// after an armoured player and saves the game backbuffer while the mod's own routes run.
/// Never packaged with the mod.
/// </summary>
public class EnemyPathfindingCaptureSystem : ModSystem
{
    const string Prefix = "ENEMY_PATHFINDING_CAPTURE";
    const string CapturePlayerName = "Capture";

    static readonly string[] ShotFiles =
    {
        "house-route.png",
        "house-stuck.png",
    };

    // Share of the frame height above the ground line, which leaves only a few daylit tiles below it.
    const float GroundLine = 0.86f;
    const int ShotTimeout = 3600;
    // After this many ticks a shot with a route in frame is saved even if the best moment never came.
    const int WeakTick = 2400;

    // House interior spans x 0..HouseWidth-1; floors are FloorHeight tiles tall.
    const int HouseWidth = 16;
    const int FloorHeight = 6;

    bool active;
    bool done;
    string captureDir = "";
    int shotIndex = -1;
    int savedCount;
    int timer;
    bool waitingForSave;
    readonly List<string> unclear = new();
    int baseX;
    int groundY;
    Vector2 cameraFocus;
    float zoom = 2.2f;
    readonly List<int> hostiles = new();
    GlobalNPC pathGlobal;
    FieldInfo slotField;
    FieldInfo stateField;
    PropertyInfo activeProperty;
    object clientConfig;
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
        Assembly assembly = mod.GetType().Assembly;
        pathGlobal = mod.Find<GlobalNPC>("EnemyPathfindingGlobalNPC");
        Type slotType = assembly.GetType("EnemyPathfinding.Common.NavigatorSlot");
        slotField = pathGlobal.GetType().GetField("Slot", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        stateField = slotType.GetField("State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        activeProperty = assembly.GetType("EnemyPathfinding.Common.NavigatorState").GetProperty("Active");
        clientConfig = ConfigInstance(assembly, "EnemyPathfinding.Common.EnemyPathfindingClientConfig");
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
            0 => timer > 20 && HouseReady(false),
            _ => timer > 300 && StuckReady(),
        };
        bool weak = timer > WeakTick && shotIndex switch
        {
            0 => HouseReady(true),
            _ => StuckReady(),
        };
        if (ready || weak)
        {
            if (!ready)
                Mod.Logger.Warn($"{Prefix} WEAK {ShotFiles[shotIndex]} saved without the best moment");
            waitingForSave = true;
        }
        else if (timer > ShotTimeout)
        {
            {
                // Save the frame anyway so every image can be judged; the run fails at the end.
                unclear.Add(ShotFiles[shotIndex]);
                Mod.Logger.Warn($"{Prefix} UNCLEAR {ShotFiles[shotIndex]} never reached a clean composition");
                waitingForSave = true;
            }
        }
    }

    void StartShot(int index)
    {
        shotIndex = index;
        timer = 0;
        hostiles.Clear();
        Main.hideUI = true;
        Main.playerInventory = false;
        Main.chatMonitor.Clear();
        InGameNotificationsTracker.Clear();
        ClearEntities();
        Player player = Main.LocalPlayer;
        for (int i = 0; i < player.inventory.Length; i++) player.inventory[i].SetDefaults(ItemID.None);
        for (int i = 0; i < player.armor.Length; i++) player.armor[i].SetDefaults(ItemID.None);
        player.selectedItem = 0;
        player.inventory[0].SetDefaults(ItemID.SilverBroadsword);
        player.direction = -1;
        // The route runs in the first shot; the second shows the same house with the mod off.
        SetFlag(serverConfig, "Enabled", index == 0);
        SetFlag(clientConfig, "ShowPathDebug", index == 0);
        ResetSite();
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        BuildHouse();
        Frame(player, 2.6f, 8, 13, FloorHeight);
        SpawnHostile(-8, 0, NPCID.GoblinPeon);
        SpawnHostile(-5, 0, NPCID.GoblinPeon);
        WorldGen.RangeFrame(baseX - 12, groundY - 40, baseX + 40, groundY + 14);
        Mod.Logger.Info($"{Prefix} STAGED {ShotFiles[index]}");
    }

    /// <summary>Stands the player on a tile of the site and centres the frame so the ground sits low in the picture.</summary>
    void Frame(Player player, float shotZoom, int focusTileX, int playerTileX, int standRise)
    {
        zoom = shotZoom;
        player.position = new Vector2((baseX + playerTileX) * 16f + 8f - player.width / 2f, (groundY - standRise) * 16f - player.height);
        player.velocity = Vector2.Zero;
        player.fallStart = player.fallStart2 = (int)(player.position.Y / 16f);
        cameraFocus = new Vector2((baseX + focusTileX) * 16f + 8f, groundY * 16f - (GroundLine - 0.5f) * Main.screenHeight / zoom);
    }

    void Ambient(Player player)
    {
        Main.dayTime = true;
        Main.dayRate = 0.0;
        Main.time = 16200.0;
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.pumpkinMoon = false;
        Main.snowMoon = false;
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

    // Readiness: each shot waits for the moment that shows its point, with a looser fallback.

    /// <summary>A routed enemy has come through the door and is on the stairs or the upper floor.</summary>
    bool HouseReady(bool loose)
    {
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            if (!npc.active || !InFrame(npc.Center, 16f) || !Routed(npc))
                continue;
            float tileX = npc.Center.X / 16f - baseX;
            if (loose || (tileX > 1f && tileX < HouseWidth && npc.Bottom.Y < (groundY - 2) * 16f))
                return true;
        }
        return false;
    }

    /// <summary>With the mod off, a peon has come in and stands under the hole in the upper floor, blocked.</summary>
    bool StuckReady()
    {
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            if (!npc.active || !InFrame(npc.Center, 16f))
                continue;
            float tileX = npc.Center.X / 16f - baseX;
            if (npc.velocity.Y == 0f && tileX > 9f && tileX < HouseWidth)
                return true;
        }
        return false;
    }

    void LogHostiles()
    {
        foreach (int index in hostiles)
        {
            NPC npc = Main.npc[index];
            bool routed = false;
            try { routed = Routed(npc); } catch (Exception e) { Mod.Logger.Warn($"{Prefix} routed probe failed: {e.Message}"); }
            Mod.Logger.Info($"{Prefix} t={timer} npc={npc.type} active={npc.active} tile=({npc.Center.X / 16f - baseX:0.0},{groundY - npc.Bottom.Y / 16f:0.0}) vel=({npc.velocity.X:0.0},{npc.velocity.Y:0.0}) routed={routed}");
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

    // Terrain: the site is levelled flat, then a cliff or house is built on it.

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
        for (int x = -6; x <= 36; x++)
        {
            for (int y = groundY - 36; y < groundY; y++)
                Wipe(baseX + x, y);
            Put(baseX + x, groundY, TileID.Grass);
            for (int y = groundY + 1; y <= groundY + 9; y++)
                Put(baseX + x, y, TileID.Dirt);
        }
    }

    /// <summary>A furnished two-storey wooden house: door and window on the left, stairs of platforms, a bedroom above.</summary>
    void BuildHouse()
    {
        int top = FloorHeight * 2 + 1;
        int right = HouseWidth;
        // Walls, floors and roof.
        for (int x = -1; x <= right; x++)
        {
            for (int y = 0; y <= top; y++)
            {
                bool shell = x == -1 || x == right || y == top || y == FloorHeight;
                if (shell)
                    Solid(x, y, TileID.WoodBlock);
                else
                    Wall(x, y, WallID.Wood);
            }
        }
        for (int step = 0; step < 5; step++)
        {
            for (int x = -2 + step * 2; x <= right + 1 - step * 2; x++)
                Solid(x, top + 1 + step, TileID.WoodBlock);
        }
        // The hole in the upper floor sits over the top stair.
        for (int x = 8; x <= 11; x++)
            Wipe(baseX + x, groundY - FloorHeight);
        // Windows let daylight in.
        for (int y = 3; y <= 4; y++)
            Solid(right, y, TileID.Glass);
        for (int y = FloorHeight + 3; y <= FloorHeight + 4; y++)
        {
            Solid(-1, y, TileID.Glass);
            Solid(right, y, TileID.Glass);
        }
        // Stair platforms, each two tiles above the last.
        for (int x = 3; x <= 5; x++)
            Solid(x, 2, TileID.Platforms);
        for (int x = 8; x <= 10; x++)
            Solid(x, 4, TileID.Platforms);
        WorldGen.RangeFrame(baseX - 4, groundY - 36, baseX + right + 4, groundY + 2);
        // The door goes in after framing so it finds its solid neighbours.
        Wipe(baseX - 1, groundY - 1);
        Wipe(baseX - 1, groundY - 2);
        Wipe(baseX - 1, groundY - 3);
        bool door = WorldGen.PlaceDoor(baseX - 1, groundY - 2, TileID.ClosedDoor);
        // Furniture and light.
        bool table = WorldGen.PlaceObject(baseX + 13, groundY - 1, TileID.Tables, true, 0);
        bool chair = WorldGen.PlaceObject(baseX + 11, groundY - 1, TileID.Chairs, true, 0, 0, -1, 1);
        bool bed = WorldGen.PlaceObject(baseX + 2, groundY - FloorHeight - 1, TileID.Beds, true, 0, 0, -1, 1);
        bool bookcase = WorldGen.PlaceObject(baseX + 6, groundY - FloorHeight - 1, TileID.Bookcases, true, 0);
        foreach (int x in new[] { 1, 7, 14 })
        {
            WorldGen.PlaceTile(baseX + x, groundY - 4, TileID.Torches, true);
            WorldGen.PlaceTile(baseX + x, groundY - FloorHeight - 4, TileID.Torches, true);
        }
        WorldGen.RangeFrame(baseX - 4, groundY - 36, baseX + right + 4, groundY + 2);
        Mod.Logger.Info($"{Prefix} house door={door} table={table} chair={chair} bed={bed} bookcase={bookcase}");
    }

    int SpawnHostile(int tileX, int rise, int type)
    {
        float x = (baseX + tileX) * 16f + 8f;
        float y = (groundY - rise) * 16f;
        int index = NPC.NewNPC(new EntitySource_Misc("capture"), (int)x, (int)y, type);
        if (index < 0 || index >= Main.maxNPCs)
        {
            Fail($"enemy {type} did not spawn");
            return 0;
        }
        NPC npc = Main.npc[index];
        npc.position.Y = y - npc.height;
        npc.velocity = Vector2.Zero;
        npc.direction = npc.spriteDirection = 1;
        npc.lifeMax = npc.life = 5000;
        npc.TargetClosest();
        hostiles.Add(index);
        return index;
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
        if (unclear.Count > 0)
        {
            Fail("unclear compositions: " + string.Join(", ", unclear));
            return;
        }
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
