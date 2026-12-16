using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace EnemyPathfinding.Common;

public sealed class EnemyPathfindingGlobalNPC : GlobalNPC
{
    public override void PostAI(NPC npc)
    {
        ModContent.GetInstance<EnemyPathfindingSystem>().Steer(npc);
    }
}

/// <summary>
/// Watches hostile fighter-AI ground enemies, detects when they are stuck against terrain and
/// temporarily steers them along an A* path around the obstacle.
/// </summary>
public sealed class EnemyPathfindingSystem : ModSystem
{
    private sealed class Slot
    {
        public readonly NavigatorState State = new();
        public readonly StuckTracker Tracker = new();
        public int LastNpcType = -1;
        public float ObservedSpeed;
        public int ActiveStuckTicks;
        public int ActiveTicks;

        public void Reset()
        {
            State.Reset();
            Tracker.Reset();
            LastNpcType = -1;
            ObservedSpeed = 0f;
            ActiveStuckTicks = 0;
            ActiveTicks = 0;
        }
    }

    private Slot[] slots = Array.Empty<Slot>();

    public override void OnWorldUnload()
    {
        for (int i = 0; i < slots.Length; i++)
            slots[i]?.Reset();
    }

    /// <summary>Called from GlobalNPC.PostAI after vanilla AI has set the enemy's velocity for this tick.</summary>
    public void Steer(NPC npc)
    {
        EnsureSlots();
        int slotIndex = npc.whoAmI;
        if (slotIndex < 0 || slotIndex >= slots.Length)
            return;

        Slot slot = slots[slotIndex];
        slot.State.Tick();

        EnemyPathfindingConfig config = EnemyPathfindingConfig.Instance;
        bool enabled = config?.Enabled ?? true;
        if (!enabled || !IsEligible(npc))
        {
            ResetSlot(slot);
            return;
        }

        int target = npc.target;
        if (target < 0 || target >= Main.maxPlayers)
        {
            ResetSlot(slot);
            return;
        }

        Player player = Main.player[target];
        if (!player.active || player.dead || player.ghost)
        {
            ResetSlot(slot);
            return;
        }

        float dx = player.Center.X - npc.Center.X;
        float dy = player.Center.Y - npc.Center.Y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        int rangeTiles = config?.SearchRangeTiles ?? 60;
        float rangePixels = rangeTiles * PathSteering.TileSize;
        bool pursuing = distance <= rangePixels && MathF.Abs(dx) <= rangePixels;

        bool grounded = IsGrounded(npc);
        bool blocked = npc.collideX || (grounded && MathF.Abs(npc.velocity.X) < 0.1f);

        if (slot.LastNpcType != npc.type)
        {
            slot.LastNpcType = npc.type;
            slot.ObservedSpeed = 0f;
            slot.Tracker.Reset();
            slot.State.Reset();
            slot.ActiveStuckTicks = 0;
            slot.ActiveTicks = 0;
        }

        if (grounded && !slot.State.Active && MathF.Abs(npc.velocity.X) > slot.ObservedSpeed)
            slot.ObservedSpeed = MathF.Min(MathF.Abs(npc.velocity.X), 4.0f);

        float speed = Math.Clamp(slot.ObservedSpeed, 1.2f, 4.0f);

        if (!slot.State.Active)
        {
            bool stuck = slot.Tracker.Observe(pursuing, grounded, blocked, distance);
            if (!stuck || slot.State.CooldownTicks > 0)
                return;

            if (TryBuildPath(npc, player, rangeTiles, out List<TilePoint> path, out TilePoint goal))
            {
                if (path.Count >= 2)
                {
                    slot.State.SetPath(path, goal);
                    slot.ActiveStuckTicks = 0;
                    slot.ActiveTicks = 0;
                    slot.Tracker.ResetProgress();
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        npc.netUpdate = true;
                    LogRoute(npc, path, "start");
                }
                else
                {
                    slot.State.ClearPath(45);
                }
            }
            else
            {
                slot.State.ClearPath(60);
            }

            if (!slot.State.Active)
                return;
        }

        FollowPath(npc, player, slot, pursuing, grounded, speed);
    }

    private void FollowPath(NPC npc, Player player, Slot slot, bool pursuing, bool grounded, float speed)
    {
        slot.ActiveTicks++;

        if (!pursuing || slot.ActiveTicks > 900 || slot.State.PathAgeTicks > 420 || PlayerMovedOffGoal(slot.State.Goal, player))
        {
            slot.State.ClearPath(30);
            slot.Tracker.ResetProgress();
            slot.ActiveStuckTicks = 0;
            return;
        }

        if (!slot.State.Active)
        {
            slot.Tracker.ResetProgress();
            return;
        }

        TilePoint waypoint = slot.State.CurrentWaypoint;
        if (grounded && PathSteering.ReachedWaypoint(npc.Center.X, npc.Bottom.Y, waypoint))
        {
            bool stillActive = slot.State.Advance();
            slot.ActiveStuckTicks = 0;
            if (!stillActive)
            {
                slot.Tracker.ResetProgress();
                return;
            }
            waypoint = slot.State.CurrentWaypoint;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                npc.netUpdate = true;
        }

        float waypointX = PathSteering.WaypointCenterX(waypoint);
        int direction = PathSteering.DirectionTo(npc.Center.X, waypointX);
        int rise = PathSteering.RiseTiles(npc.Bottom.Y, waypoint);

        if (grounded && npc.collideX && !PathSteering.ReachedWaypoint(npc.Center.X, npc.Bottom.Y, waypoint))
        {
            slot.ActiveStuckTicks++;
            if (slot.ActiveStuckTicks >= 40)
            {
                // Let vanilla AI act again for a while before retrying the route.
                slot.State.ClearPath(45);
                slot.Tracker.ResetProgress();
                slot.ActiveStuckTicks = 0;
                return;
            }
        }
        else if (slot.ActiveStuckTicks > 0)
        {
            slot.ActiveStuckTicks--;
        }

        bool jumpNow = grounded && PathSteering.ShouldJump(grounded, npc.collideX, npc.Center.X, npc.Bottom.Y, waypoint, npc.gravity);
        float moveSpeed = grounded && !jumpNow ? speed : MathF.Max(speed * 1.5f, 2.0f);

        if (direction != 0)
        {
            npc.direction = direction;
            npc.spriteDirection = direction;
            npc.velocity.X = direction * moveSpeed;
        }
        else if (grounded && !jumpNow)
        {
            npc.velocity.X *= 0.6f;
        }

        if (jumpNow)
        {
            int jumpRise = Math.Max(1, rise);
            npc.velocity.Y = -PathSteering.JumpVelocity(jumpRise, npc.gravity);
            if (Main.netMode != NetmodeID.MultiplayerClient)
                npc.netUpdate = true;
        }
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
        return tile.HasTile && !tile.IsActuated && tile.TileType < Main.tileSolid.Length && Main.tileSolid[tile.TileType];
    }

    private static bool IsEligible(NPC npc)
    {
        if (!npc.active || npc.life <= 0)
            return false;
        if (npc.friendly || npc.townNPC || npc.boss || npc.CountsAsACritter)
            return false;
        if (npc.noGravity || npc.noTileCollide)
            return false;
        if (npc.aiStyle != NPCAIStyleID.Fighter)
            return false;
        if (npc.confused || npc.wet || npc.dontTakeDamage)
            return false;
        return true;
    }

    private static bool PlayerMovedOffGoal(TilePoint goal, Player player)
    {
        int playerTileX = (int)MathF.Floor(player.Center.X / PathSteering.TileSize);
        int playerFeetTileY = (int)MathF.Floor((player.Bottom.Y - 1f) / PathSteering.TileSize);
        return Math.Abs(playerTileX - goal.X) > 6 || Math.Abs(playerFeetTileY - goal.Y) > 6;
    }

    private bool TryBuildPath(NPC npc, Player player, int rangeTiles, out List<TilePoint> path, out TilePoint goalStand)
    {
        path = new List<TilePoint>();
        goalStand = default;

        int npcTileX = (int)MathF.Floor(npc.Center.X / PathSteering.TileSize);
        int npcFeetTileY = (int)MathF.Floor((npc.Bottom.Y - 1f) / PathSteering.TileSize);
        int playerTileX = (int)MathF.Floor(player.Center.X / PathSteering.TileSize);
        int playerFeetTileY = (int)MathF.Floor((player.Bottom.Y - 1f) / PathSteering.TileSize);

        if (Math.Abs(playerTileX - npcTileX) > rangeTiles || Math.Abs(playerFeetTileY - npcFeetTileY) > rangeTiles)
            return false;

        int left = Math.Max(0, Math.Min(npcTileX, playerTileX) - 8);
        int right = Math.Min(Main.maxTilesX - 1, Math.Max(npcTileX, playerTileX) + 8);
        int top = Math.Max(0, Math.Min(npcFeetTileY, playerFeetTileY) - 14);
        int bottom = Math.Min(Main.maxTilesY - 1, Math.Max(npcFeetTileY, playerFeetTileY) + 24);
        if (right <= left || bottom <= top)
            return false;

        var grid = new PathGrid(left, top, right - left + 1, bottom - top + 1);
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                TileKind kind = TileKind.Empty;
                if (tile.HasTile && !tile.IsActuated && tile.TileType < Main.tileSolid.Length
                    && Main.tileSolid[tile.TileType])
                {
                    kind = Main.tileSolidTop[tile.TileType] ? TileKind.Platform : TileKind.Solid;
                }
                grid.Set(x, y, kind);
            }
        }

        int bodyHeight = Math.Max(1, (npc.height + 15) / 16);
        if (!GridPathfinder.TryFindStand(grid, npcTileX, npcFeetTileY, bodyHeight, 4, out TilePoint startStand))
            return false;

        int playerBodyHeight = Math.Clamp((player.height + 15) / 16, 1, 4);
        if (!GridPathfinder.TryFindStand(grid, playerTileX, playerFeetTileY, playerBodyHeight, 8, out TilePoint goal))
            return false;

        int maxJump = Math.Clamp(EnemyPathfindingConfig.Instance?.MaxJumpTiles ?? 4, 1, 4);
        var settings = new PathSettings(bodyHeight, maxJump, 18, 1, 1, 3500);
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

        EnemyPathfindingClientConfig config = EnemyPathfindingClientConfig.Instance;
        if (config == null || !config.ShowPathDebug)
            return;

        Texture2D pixel = TextureAssets.MagicPixel.Value;
        float pixelWidth = pixel.Width;
        float pixelHeight = pixel.Height;
        SpriteBatch spriteBatch = Main.spriteBatch;
        Vector2 screenOffset = Main.screenPosition;
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer);
        try
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot == null || !slot.State.Active)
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

    private void EnsureSlots()
    {
        if (slots.Length == Main.maxNPCs)
            return;
        slots = new Slot[Main.maxNPCs];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new Slot();
    }

    private static void ResetSlot(Slot slot)
    {
        slot.State.Reset();
        slot.Tracker.Reset();
        slot.ActiveStuckTicks = 0;
        slot.ActiveTicks = 0;
    }
}
