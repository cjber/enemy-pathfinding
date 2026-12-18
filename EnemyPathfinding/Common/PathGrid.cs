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
/// World-tile-aligned view of the tiles around an enemy, read through a lookup the first time a
/// search touches each tile, so the cost follows the cells the search visits. Solid tiles block
/// bodies and floors, platforms are passable for bodies but can be stood on, closed doors an enemy
/// can open are passable for bodies but never a floor, and hazard cells (liquids) are avoided like
/// solids. Out-of-bounds tiles act as solid so paths never leave the area.
/// </summary>
public sealed class PathGrid
{
    private const byte Read = 0x10;
    private const byte HazardBit = 0x20;
    private const byte KindMask = 0x0F;

    private readonly byte[] cache;
    private readonly Func<int, int, (TileKind Kind, bool Hazard)> lookup;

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
        cache = new byte[width * height];
    }

    public int OriginX { get; }

    public int OriginY { get; }

    public int Width { get; }

    public int Height { get; }

    public TileKind Get(int x, int y) => (TileKind)(Cell(x, y) & KindMask);

    public bool IsHazard(int x, int y)
    {
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return false;
        return (Cell(x, y) & HazardBit) != 0;
    }

    public bool BlocksBody(int x, int y)
    {
        byte cell = Cell(x, y);
        return (cell & KindMask) == (byte)TileKind.Solid || (cell & HazardBit) != 0;
    }

    public bool IsFloor(int x, int y)
    {
        TileKind kind = (TileKind)(Cell(x, y) & KindMask);
        return kind == TileKind.Solid || kind == TileKind.Platform;
    }

    private byte Cell(int x, int y)
    {
        int localX = x - OriginX;
        int localY = y - OriginY;
        if ((uint)localX >= (uint)Width || (uint)localY >= (uint)Height)
            return Read | (byte)TileKind.Solid;

        int index = localY * Width + localX;
        byte cell = cache[index];
        if (cell == 0)
        {
            (TileKind kind, bool hazard) = lookup(x, y);
            cell = (byte)(Read | (byte)kind | (hazard ? HazardBit : 0));
            cache[index] = cell;
        }
        return cell;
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
