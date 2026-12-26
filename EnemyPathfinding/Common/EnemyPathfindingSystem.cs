using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using EnemyPathfinding.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace EnemyPathfinding.Common;

public sealed class EnemyPathfindingGlobalNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;

    // Route state belongs to the enemy instance, so a slot reused by a new spawn never inherits it.
    internal readonly NavigatorSlot Slot = new();

    public override void PostAI(NPC npc)
    {
        ModContent.GetInstance<EnemyPathfindingSystem>().Steer(npc, Slot);
    }
}

internal sealed class NavigatorSlot
{
    public readonly NavigatorState State = new();
    public readonly StuckTracker Tracker = new();
    public int LastNpcType = -1;
    public int LastTarget = -1;
    public readonly LureHold Lure = new();
    public bool ToTotem;
    public float ObservedSpeed;
    public int ActiveStuckTicks;
    public int ActiveTicks;

    public void Reset()
    {
        State.Reset();
        Tracker.Reset();
        LastNpcType = -1;
        LastTarget = -1;
        Lure.Reset();
        ToTotem = false;
        ObservedSpeed = 0f;
        ActiveStuckTicks = 0;
        ActiveTicks = 0;
    }
}

/// <summary>
/// Watches hostile fighter-AI ground enemies, detects when they are stuck against terrain and
/// temporarily steers them along an A* path around the obstacle.
/// </summary>
public sealed class EnemyPathfindingSystem : ModSystem
{
    private const byte LiquidHazardAmount = 64;

    private readonly PlanBudget planBudget = new();

    public int ActiveRouteCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].GetGlobalNPC<EnemyPathfindingGlobalNPC>().Slot.State.Active)
                    count++;
            }
            return count;
        }
    }

    /// <summary>Called from GlobalNPC.PostAI after vanilla AI has set the enemy's velocity for this tick.</summary>
    internal void Steer(NPC npc, NavigatorSlot slot)
    {
        slot.State.Tick();

        EnemyPathfindingConfig config = ModContent.GetInstance<EnemyPathfindingConfig>();
        if (!config.Enabled || !IsEligible(npc, IsExcluded(config, npc.type)))
        {
            slot.Reset();
            return;
        }

        int target = npc.target;
        if (target < 0 || target >= Main.maxPlayers)
        {
            slot.Reset();
            return;
        }

        Player player = Main.player[target];
        if (!player.active || player.dead || player.ghost)
        {
            slot.Reset();
            return;
        }

        if (slot.LastTarget != target)
        {
            slot.LastTarget = target;
            slot.State.ClearPath(0);
            slot.Tracker.ResetProgress();
            slot.ActiveStuckTicks = 0;
            slot.ActiveTicks = 0;
        }

        slot.Lure.Tick();
        int rangeTiles = config.SearchRangeTiles;
        float rangePixels = rangeTiles * PathSteering.TileSize;
        float dx = player.Center.X - npc.Center.X;
        float dy = player.Center.Y - npc.Center.Y;
        float playerDistance = MathF.Sqrt(dx * dx + dy * dy);

        // A Lure Totem the enemy can reach replaces the player as its goal until it loses interest.
        int npcTileX = (int)MathF.Floor(npc.Center.X / PathSteering.TileSize);
        int npcFeetTileY = (int)MathF.Floor((npc.Bottom.Y - 1f) / PathSteering.TileSize);
        LureTotemSystem lures = ModContent.GetInstance<LureTotemSystem>();
        TilePoint? totem = null;
        if (LureRules.PrefersTotem(playerDistance / PathSteering.TileSize, slot.Lure.Ignoring))
        {
            int nearest = LureRules.Nearest(lures.Totems, npcTileX, npcFeetTileY, rangeTiles);
            if (nearest >= 0)
                totem = lures.Totems[nearest];
        }

        bool toTotem = totem.HasValue;
        if (slot.ToTotem != toTotem)
        {
            slot.ToTotem = toTotem;
            slot.State.ClearPath(0);
            slot.Tracker.ResetProgress();
            slot.Lure.Release();
            // Vanilla fighter AI counted the time stood at the totem in ai[3] as being stuck, and
            // past 60 stops targeting the player, which would walk the enemy away from them.
            if (!toTotem)
                npc.ai[3] = 0f;
            slot.ActiveStuckTicks = 0;
            slot.ActiveTicks = 0;
        }

        int goalTileX;
        int goalFeetTileY;
        int goalBodyHeight;
        float goalDistance;
        if (totem.HasValue)
        {
            goalTileX = totem.Value.X;
            goalFeetTileY = totem.Value.Y;
            goalBodyHeight = 1;
            goalDistance = MathF.Abs((goalTileX + 0.5f) * PathSteering.TileSize - npc.Center.X);
        }
        else
        {
            goalTileX = (int)MathF.Floor(player.Center.X / PathSteering.TileSize);
            goalFeetTileY = (int)MathF.Floor((player.Bottom.Y - 1f) / PathSteering.TileSize);
            goalBodyHeight = Math.Clamp((player.height + 15) / 16, 1, 4);
            goalDistance = playerDistance;
        }

        bool pursuing = totem.HasValue || (playerDistance <= rangePixels && MathF.Abs(dx) <= rangePixels);

        bool grounded = IsGrounded(npc);
        bool doorsPassable = EnemyRules.CanPassClosedDoors(npc.type, Main.bloodMoon, Main.getGoodWorld);
        bool blocked = npc.collideX || (grounded && MathF.Abs(npc.velocity.X) < 0.1f);

        if (slot.LastNpcType != npc.type)
        {
            slot.LastNpcType = npc.type;
            slot.ObservedSpeed = 0f;
            slot.Tracker.Reset();
            slot.State.Reset();
            slot.Lure.Reset();
            slot.ActiveStuckTicks = 0;
            slot.ActiveTicks = 0;
        }

        if (grounded && !slot.State.Active && MathF.Abs(npc.velocity.X) > slot.ObservedSpeed)
            slot.ObservedSpeed = MathF.Min(MathF.Abs(npc.velocity.X), 4.0f);

        float speed = Math.Clamp(slot.ObservedSpeed, 1.2f, 4.0f);

        if (!slot.State.Active)
        {
            if (totem.HasValue && grounded && LureRules.HasArrived(npcTileX, npcFeetTileY, totem.Value))
            {
                if (slot.Lure.Hold())
                {
                    // Stand at the totem and face it; vanilla AI set a walk speed earlier this tick.
                    npc.velocity.X = 0f;
                    int facing = PathSteering.DirectionTo(npc.Center.X, (totem.Value.X + 0.5f) * PathSteering.TileSize);
                    if (facing != 0)
                        npc.direction = npc.spriteDirection = facing;
                }
                return;
            }

            // Heading for a totem needs no stall first: the enemy plans as soon as it knows the way.
            bool stuck = totem.HasValue || slot.Tracker.Observe(pursuing, grounded, blocked, goalDistance, Math.Clamp(config.StuckTicks, 1, 600));
            if (!stuck || slot.State.CooldownTicks > 0)
                return;

            if (!planBudget.TryTake(Main.GameUpdateCount, config.MaxPlansPerTick))
                return;

            if (TryPlanRoute(npcTileX, npcFeetTileY, goalTileX, goalFeetTileY, Math.Max(1, (npc.height + 15) / 16), goalBodyHeight, rangeTiles, config.MaxJumpTiles, config.MaxFallTiles, config.AvoidLiquids, doorsPassable, out List<TilePoint> path, out TilePoint goal))
            {
                if (path.Count >= 2)
                {
                    slot.State.SetPath(path, goal);
                    slot.ActiveStuckTicks = 0;
                    slot.ActiveTicks = 0;
                    slot.Tracker.ResetProgress();
                    RequestNetworkSync(npc);
                    LogRoute(npc, path, totem.HasValue ? "totem" : "start");
                }
                else
                {
                    slot.State.ClearPath(45);
                }
            }
            else if (totem.HasValue)
            {
                slot.Lure.GiveUp();
            }
            else
            {
                slot.State.RecordPlanFailure(60, 300);
            }

            if (!slot.State.Active)
                return;
        }

        bool goalGone = totem.HasValue ? !lures.IsTotem(totem.Value) : PlayerMovedOffGoal(slot.State.Goal, player);
        FollowPath(npc, slot, pursuing, goalGone, grounded, doorsPassable, speed);
    }

    private void FollowPath(NPC npc, NavigatorSlot slot, bool pursuing, bool goalGone, bool grounded, bool doorsPassable, float speed)
    {
        slot.ActiveTicks++;

        if (!pursuing || slot.ActiveTicks > 900 || slot.State.PathAgeTicks > 420 || goalGone)
        {
            slot.State.ClearPath(30);
            slot.Tracker.ResetProgress();
            slot.ActiveStuckTicks = 0;
            RequestNetworkSync(npc);
            return;
        }

        if (!slot.State.Active)
        {
            slot.Tracker.ResetProgress();
            return;
        }

        TilePoint waypoint = slot.State.CurrentWaypoint;
        // Not gated on velocity: vanilla can start a hop on the very tick the enemy lands.
        bool landed = PathSteering.LandedLedgeDrop(slot.State.PreviousWaypoint, waypoint, npc.Center.X, npc.Bottom.Y, npc.width);
        if (landed || (grounded && PathSteering.ReachedWaypoint(npc.Center.X, npc.Bottom.Y, waypoint)))
        {
            bool stillActive = slot.State.Advance();
            slot.ActiveStuckTicks = 0;
            if (!stillActive)
            {
                slot.Tracker.ResetProgress();
                RequestNetworkSync(npc);
                return;
            }
            waypoint = slot.State.CurrentWaypoint;
            RequestNetworkSync(npc);
        }

        float waypointX = PathSteering.WaypointCenterX(waypoint);
        bool offLedge = PathSteering.TryLedgeDropX(slot.State.PreviousWaypoint, waypoint, npc.Bottom.Y, npc.width, grounded, out float ledgeX);
        if (offLedge)
            waypointX = ledgeX;
        int direction = PathSteering.DirectionTo(npc.Center.X, waypointX);
        int rise = PathSteering.RiseTiles(npc.Bottom.Y, waypoint);

        // Vanilla opens a door only after it has pushed on it for a couple of seconds, so pressing
        // against a door the route leads through is progress, not a stall, and jumping would not help.
        bool atDoor = doorsPassable && direction != 0 && ClosedDoorAhead(npc, direction);

        if (grounded && npc.collideX && !atDoor && !PathSteering.ReachedWaypoint(npc.Center.X, npc.Bottom.Y, waypoint))
        {
            slot.ActiveStuckTicks++;
            if (slot.ActiveStuckTicks >= 40)
            {
                // Let vanilla AI act again for a while before retrying the route.
                slot.State.ClearPath(45);
                slot.Tracker.ResetProgress();
                slot.ActiveStuckTicks = 0;
                RequestNetworkSync(npc);
                return;
            }
        }
        else if (slot.ActiveStuckTicks > 0)
        {
            slot.ActiveStuckTicks--;
        }

        bool jumpNow = grounded && !atDoor && PathSteering.ShouldJump(grounded, npc.collideX, npc.Center.X, npc.Bottom.Y, waypoint, npc.gravity);
        float moveSpeed = grounded && !jumpNow ? speed : MathF.Max(speed * 1.5f, 2.0f);

        if (direction != 0)
        {
            npc.direction = direction;
            npc.spriteDirection = direction;
            npc.velocity.X = direction * moveSpeed;
        }
        else if (offLedge && !grounded)
        {
            npc.velocity.X = 0f;
        }
        else if (grounded && !jumpNow)
        {
            npc.velocity.X *= 0.6f;
        }

        if (jumpNow)
        {
            int jumpRise = Math.Max(1, rise);
            npc.velocity.Y = -PathSteering.JumpVelocity(jumpRise, npc.gravity);
            RequestNetworkSync(npc);
        }
    }

    private static void RequestNetworkSync(NPC npc)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            npc.netUpdate = true;
    }

    /// <summary>
    /// Standing check based on the tile under the feet rather than velocity alone, so a mid-air
    /// jump apex is never treated as grounded and platforms count as ground.
    /// </summary>
    private static bool IsGrounded(NPC npc)
    {
        if (npc.velocity.Y < -0.1f)
            return false;
        int tileX = (int)MathF.Floor(npc.Center.X / PathSteering.TileSize);
        int tileY = (int)MathF.Floor((npc.Bottom.Y + 2f) / PathSteering.TileSize);
        if (tileX < 0 || tileX >= Main.maxTilesX || tileY < 0 || tileY >= Main.maxTilesY)
            return false;
        Tile tile = Main.tile[tileX, tileY];
        return tile.HasTile && !tile.IsActuated && IsFloorTile(tile.TileType);
    }

    private static bool IsDoorTile(ushort tileType)
    {
        return tileType == TileID.TallGateClosed || TileLoader.IsClosedDoor(tileType);
    }

    /// <summary>
    /// The tile vanilla fighter AI checks for a door: 15 pixels past the centre in the walking
    /// direction, one tile above the feet row (NPC.AI_003_Fighters).
    /// </summary>
    private static bool ClosedDoorAhead(NPC npc, int direction)
    {
        int tileX = (int)((npc.Center.X + 15f * direction) / PathSteering.TileSize);
        int tileY = (int)((npc.Bottom.Y - 15f) / PathSteering.TileSize) - 1;
        if (tileX < 0 || tileX >= Main.maxTilesX || tileY < 0 || tileY >= Main.maxTilesY)
            return false;
        Tile tile = Main.tile[tileX, tileY];
        return tile.HasTile && !tile.IsActuated && IsDoorTile(tile.TileType);
    }

    private static bool IsFloorTile(ushort tileType)
    {
        if (tileType < TileID.Sets.Platforms.Length && TileID.Sets.Platforms[tileType])
            return true;
        return tileType < Main.tileSolid.Length && Main.tileSolid[tileType];
    }

    private static TileKind ClassifyTile(ushort tileType, bool doorsPassable)
    {
        if (doorsPassable && IsDoorTile(tileType))
            return TileKind.Door;
        bool isPlatform = tileType < TileID.Sets.Platforms.Length && TileID.Sets.Platforms[tileType];
        bool isSolid = tileType < Main.tileSolid.Length && Main.tileSolid[tileType];
        bool solidTop = tileType < Main.tileSolidTop.Length && Main.tileSolidTop[tileType];
        if (isPlatform || (isSolid && solidTop))
            return TileKind.Platform;
        if (isSolid)
            return TileKind.Solid;
        return TileKind.Empty;
    }

    private static bool IsEligible(NPC npc, bool excluded)
    {
        return EnemyRules.IsEligible(
            npc.active,
            npc.life,
            npc.friendly,
            npc.townNPC,
            npc.boss,
            npc.CountsAsACritter,
            npc.noGravity,
            npc.noTileCollide,
            npc.aiStyle,
            npc.confused,
            npc.wet || npc.lavaWet || npc.honeyWet || npc.shimmerWet,
            excluded,
            npc.immortal,
            npc.dontTakeDamage);
    }

    private static bool IsExcluded(EnemyPathfindingConfig config, int npcType)
    {
        if (config.ExcludedNpcs == null)
            return false;
        foreach (NPCDefinition definition in config.ExcludedNpcs)
        {
            if (definition.Type == npcType)
                return true;
        }
        return false;
    }

    private static bool PlayerMovedOffGoal(TilePoint goal, Player player)
    {
        int playerTileX = (int)MathF.Floor(player.Center.X / PathSteering.TileSize);
        int playerFeetTileY = (int)MathF.Floor((player.Bottom.Y - 1f) / PathSteering.TileSize);
        return Math.Abs(playerTileX - goal.X) > 6 || Math.Abs(playerFeetTileY - goal.Y) > 6;
    }

    /// <summary>
    /// Samples the world tiles around the two cells and returns an A* route, or false when no
    /// route fits the limits. Used by steering and by the headless smoke checks.
    /// </summary>
    public bool TryPlanRoute(
        int startTileX,
        int startFeetTileY,
        int goalTileX,
        int goalFeetTileY,
        int bodyHeight,
        int goalBodyHeight,
        int rangeTiles,
        int maxJumpTiles,
        int maxFallTiles,
        bool avoidLiquids,
        bool doorsPassable,
        out List<TilePoint> path,
        out TilePoint goalStand)
    {
        path = new List<TilePoint>();
        goalStand = default;

        if (Math.Abs(goalTileX - startTileX) > rangeTiles || Math.Abs(goalFeetTileY - startFeetTileY) > rangeTiles)
            return false;

        (int boundsLeft, int boundsRight, int boundsTop, int boundsBottom) = GridPathfinder.SampleBounds(startTileX, startFeetTileY, goalTileX, goalFeetTileY, rangeTiles);
        int left = Math.Max(0, boundsLeft);
        int right = Math.Min(Main.maxTilesX - 1, boundsRight);
        int top = Math.Max(0, boundsTop);
        int bottom = Math.Min(Main.maxTilesY - 1, boundsBottom);
        if (right <= left || bottom <= top)
            return false;

        var grid = new PathGrid(left, top, right - left + 1, bottom - top + 1, (x, y) =>
        {
            Tile tile = Main.tile[x, y];
            TileKind kind = tile.HasTile && !tile.IsActuated ? ClassifyTile(tile.TileType, doorsPassable) : TileKind.Empty;
            return (kind, avoidLiquids && tile.LiquidAmount >= LiquidHazardAmount);
        });

        bodyHeight = Math.Max(1, bodyHeight);
        if (!GridPathfinder.TryFindStand(grid, startTileX, startFeetTileY, bodyHeight, 4, out TilePoint startStand))
            return false;

        goalBodyHeight = Math.Clamp(goalBodyHeight, 1, 4);
        if (!GridPathfinder.TryFindStand(grid, goalTileX, goalFeetTileY, goalBodyHeight, 8, out TilePoint goal))
            return false;

        int maxJump = Math.Clamp(maxJumpTiles, 1, 4);
        int maxFall = Math.Clamp(maxFallTiles, 1, 60);
        var settings = new PathSettings(bodyHeight, maxJump, maxFall, 1, 1, 3500);
        List<TilePoint> found = GridPathfinder.FindPath(grid, startStand, goal, settings);
        if (found.Count == 0)
            return false;

        path = found;
        goalStand = goal;
        return true;
    }

    private void LogRoute(NPC npc, List<TilePoint> path, string reason)
    {
        int shown = Math.Min(path.Count, 14);
        string preview = string.Join(
            " ",
            path.GetRange(0, shown).ConvertAll(point => $"{point.X},{point.Y}"));
        string more = path.Count > shown ? $" ... (+{path.Count - shown})" : string.Empty;
        Mod.Logger.Info(
            $"EnemyPathfinding: {reason} route for {npc.TypeName} from tile {path[0].X},{path[0].Y} "
            + $"to {path[path.Count - 1].X},{path[path.Count - 1].Y} in {path.Count} waypoints: {preview}{more}");
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu)
            return;

        if (!Main.LocalPlayer.GetModPlayer<SurveyorsLensPlayer>().Surveying)
            return;

        Texture2D pixel = TextureAssets.MagicPixel.Value;
        float pixelWidth = pixel.Width;
        float pixelHeight = pixel.Height;
        SpriteBatch spriteBatch = Main.spriteBatch;
        Vector2 screenOffset = Main.screenPosition;
        // The game view matrix carries the zoom, so the route stays on the tiles at any zoom level.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (!Main.npc[i].active)
                    continue;
                NavigatorSlot slot = Main.npc[i].GetGlobalNPC<EnemyPathfindingGlobalNPC>().Slot;
                if (!slot.State.Active)
                    continue;

                IReadOnlyList<TilePoint> path = slot.State.Path;
                int start = slot.State.WaypointIndex;
                for (int p = start; p + 1 < path.Count; p++)
                {
                    Vector2 from = WaypointCenter(path[p]) - screenOffset;
                    Vector2 to = WaypointCenter(path[p + 1]) - screenOffset;
                    Vector2 delta = to - from;
                    float length = delta.Length();
                    if (length <= 0.1f)
                        continue;
                    float angle = MathF.Atan2(delta.Y, delta.X);
                    spriteBatch.Draw(
                        pixel,
                        from,
                        null,
                        new Color(70, 230, 110) * 0.8f,
                        angle,
                        new Vector2(0f, pixelHeight * 0.5f),
                        new Vector2(length / pixelWidth, 3f / pixelHeight),
                        SpriteEffects.None,
                        0f);
                }

                for (int p = start; p < path.Count; p++)
                {
                    Vector2 center = WaypointCenter(path[p]) - screenOffset;
                    bool current = p == start;
                    Color color = current ? new Color(255, 230, 70) : new Color(80, 255, 120);
                    float size = current ? 10f : 6f;
                    spriteBatch.Draw(
                        pixel,
                        center,
                        null,
                        color * 0.9f,
                        0f,
                        new Vector2(pixelWidth * 0.5f, pixelHeight * 0.5f),
                        new Vector2(size / pixelWidth, size / pixelHeight),
                        SpriteEffects.None,
                        0f);
                }
            }
        }
        finally
        {
            spriteBatch.End();
        }
    }

    private static Vector2 WaypointCenter(TilePoint waypoint)
    {
        return new Vector2(waypoint.X * PathSteering.TileSize + PathSteering.TileSize * 0.5f, waypoint.Y * PathSteering.TileSize + PathSteering.TileSize * 0.5f);
    }
}
