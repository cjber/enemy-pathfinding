using System;
using System.Collections.Generic;
using EnemyPathfinding.Content;
using Terraria;
using Terraria.ModLoader;

namespace EnemyPathfinding.Common;

/// <summary>
/// Keeps the list of Lure Totems near players, as the tile the totem stands on. Rebuilt once a second
/// from the world tiles, so it holds on the host and on clients and follows placing and breaking.
/// </summary>
public sealed class LureTotemSystem : ModSystem
{
    private const int RefreshTicks = 60;
    private const int Margin = 8;

    private readonly List<TilePoint> totems = new();
    private readonly HashSet<TilePoint> seen = new();

    public IReadOnlyList<TilePoint> Totems => totems;

    public override void PostUpdateEverything()
    {
        if (Main.GameUpdateCount % RefreshTicks == 0)
            Refresh();
    }

    public override void OnWorldUnload()
    {
        totems.Clear();
    }

    /// <summary>Rescans the tiles around every player.</summary>
    public void Refresh()
    {
        var centers = new List<(int X, int Y)>();
        for (int p = 0; p < Main.maxPlayers; p++)
        {
            Player player = Main.player[p];
            if (player.active)
                centers.Add(((int)(player.Center.X / 16f), (int)(player.Center.Y / 16f)));
        }
        Refresh(centers);
    }

    /// <summary>Rescans the tiles around the given tile positions. The harness uses it on a server with no player.</summary>
    public void Refresh(IEnumerable<(int X, int Y)> centers)
    {
        totems.Clear();
        seen.Clear();
        int type = ModContent.TileType<LureTotemTile>();
        int reach = ModContent.GetInstance<EnemyPathfindingConfig>().SearchRangeTiles + Margin;
        foreach ((int centerX, int centerY) in centers)
        {
            int left = Math.Max(0, centerX - reach);
            int right = Math.Min(Main.maxTilesX - 1, centerX + reach);
            int top = Math.Max(0, centerY - reach);
            int bottom = Math.Min(Main.maxTilesY - 1, centerY + reach);
            for (int x = left; x <= right; x++)
            {
                for (int y = top; y <= bottom; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile.HasTile && tile.TileType == type && tile.TileFrameY == LureTotemTile.BottomFrameY && seen.Add(new TilePoint(x, y)))
                        totems.Add(new TilePoint(x, y));
                }
            }
        }
    }

    public bool IsTotem(TilePoint point)
    {
        Tile tile = Main.tile[point.X, point.Y];
        return tile.HasTile && tile.TileType == ModContent.TileType<LureTotemTile>();
    }
}
