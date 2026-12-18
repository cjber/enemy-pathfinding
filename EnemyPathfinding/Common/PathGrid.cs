using System;
using System.Collections.Generic;

namespace EnemyPathfinding.Common;

public readonly record struct TilePoint(int X, int Y);

public enum TileKind : byte
{
    Empty = 0,
    Solid = 1,
    Platform = 2,
    Door = 3,
}

/// <summary>
/// World-tile-aligned snapshot of the tiles around an enemy. Solid tiles block bodies and floors,
/// platforms are passable for bodies but can be stood on, closed doors an enemy can open are passable
/// for bodies but never a floor, and hazard cells (liquids) are avoided like solids. Out-of-bounds tiles act as solid so paths never leave the sampled area.
/// </summary>
public sealed class PathGrid
{
    private readonly TileKind[] cells;
    private readonly bool[] hazards;
    private readonly Func<int, int, (TileKind Kind, bool Hazard)> lookup;
    private readonly Dictionary<long, (TileKind Kind, bool Hazard)> cache;

    /// <summary>A grid filled with Set and SetHazard.</summary>
    public PathGrid(int originX, int originY, int width, int height)
        : this(originX, originY, width, height, null)
    {
    }

    /// <summary>
    /// A grid that reads each tile through lookup the first time a search touches it, so the cost
    /// follows the cells the search visits rather than the area it may cover.
    /// </summary>
    public PathGrid(int originX, int originY, int width, int height, Func<int, int, (TileKind Kind, bool Hazard)> lookup)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        OriginX = originX;
        OriginY = originY;
        Width = width;
        Height = height;
        this.lookup = lookup;
        if (lookup is null)
        {
            cells = new TileKind[width * height];
            hazards = new bool[width * height];
        }
        else
        {
            cache = new Dictionary<long, (TileKind Kind, bool Hazard)>();
        }
    }

    public int OriginX { get; }

    public int OriginY { get; }

    public int Width { get; }

    public int Height { get; }

    public TileKind Get(int x, int y)
    {
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return TileKind.Solid;
        return cells is null ? Read(x, y).Kind : cells[localY * Width + localX];
    }

    private (TileKind Kind, bool Hazard) Read(int x, int y)
    {
        long key = ((long)y << 32) | (uint)x;
        if (!cache.TryGetValue(key, out (TileKind Kind, bool Hazard) cell))
        {
            cell = lookup(x, y);
            cache[key] = cell;
        }
        return cell;
    }

    public void Set(int x, int y, TileKind kind)
    {
        if (cells is null)
            throw new InvalidOperationException("A lazily read grid cannot be written.");
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return;
        cells[localY * Width + localX] = kind;
    }

    public void SetHazard(int x, int y, bool hazard)
    {
        if (hazards is null)
            throw new InvalidOperationException("A lazily read grid cannot be written.");
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return;
        hazards[localY * Width + localX] = hazard;
    }

    public bool IsHazard(int x, int y)
    {
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return false;
        return hazards is null ? Read(x, y).Hazard : hazards[localY * Width + localX];
    }

    public bool BlocksBody(int x, int y) => Get(x, y) == TileKind.Solid || IsHazard(x, y);

    public bool IsFloor(int x, int y)
    {
        TileKind kind = Get(x, y);
        return kind == TileKind.Solid || kind == TileKind.Platform;
    }

    /// <summary>
    /// True when the body column is free of solid tiles. A stand cell is the tile holding the feet,
    /// so the body occupies that tile and the bodyHeight - 1 tiles above it.
    /// </summary>
    public bool HasBodyRoom(int tileX, int feetTileY, int bodyHeight)
    {
        if (bodyHeight <= 0)
            return false;
        for (int i = 0; i < bodyHeight; i++)
        {
            if (BlocksBody(tileX, feetTileY - i))
                return false;
        }
        return true;
    }

    /// <summary>A stand cell needs body room and a solid or platform floor directly below the feet.</summary>
    public bool IsStand(int tileX, int feetTileY, int bodyHeight)
    {
        return HasBodyRoom(tileX, feetTileY, bodyHeight) && IsFloor(tileX, feetTileY + 1);
    }
}
