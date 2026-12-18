using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EnemyPathfinding.Content;

public sealed class LureTotem : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<LureTotemTile>());
        Item.width = 16;
        Item.height = 32;
        Item.maxStack = Item.CommonMaxStack;
        Item.value = Item.buyPrice(silver: 20);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.Wood, 10)
            .AddIngredient(ItemID.Torch, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
