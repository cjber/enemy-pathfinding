using EnemyPathfinding.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ObjectData;
using Terraria.ModLoader;

namespace EnemyPathfinding.Content;

/// <summary>A one by two carved post that hostile ground enemies walk to; see <see cref="LureTotemSystem"/>.</summary>
public sealed class LureTotemTile : ModTile
{
    /// <summary>The lower cell's frame row in the tile sheet, which marks where an enemy stands.</summary>
    public const int BottomFrameY = 18;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2);
        TileObjectData.newTile.Origin = new Point16(0, 1);
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table, TileObjectData.newTile.Width, 0);
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(170, 70, 36), CreateMapEntryName());
        DustType = DustID.WoodFurniture;
        HitSound = SoundID.Dig;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.75f;
        g = 0.38f;
        b = 0.1f;
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}
