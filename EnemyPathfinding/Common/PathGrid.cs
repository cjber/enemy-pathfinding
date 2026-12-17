using System;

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

    public PathGrid(int originX, int originY, int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        OriginX = originX;
        OriginY = originY;
        Width = width;
        Height = height;
        cells = new TileKind[width * height];
        hazards = new bool[width * height];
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
        return cells[localY * Width + localX];
    }

    public void Set(int x, int y, TileKind kind)
    {
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return;
        cells[localY * Width + localX] = kind;
    }

    public void SetHazard(int x, int y, bool hazard)
    {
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
        return hazards[localY * Width + localX];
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
