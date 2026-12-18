using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EnemyPathfinding.Content;

/// <summary>Carried or worn, it draws every enemy's planned route on the world.</summary>
public sealed class SurveyorsLens : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 22;
        Item.accessory = true;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.buyPrice(gold: 1);
    }

    public override void UpdateInventory(Player player)
    {
        player.GetModPlayer<SurveyorsLensPlayer>().Surveying = true;
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<SurveyorsLensPlayer>().Surveying = true;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.Lens, 2)
            .AddRecipeGroup(RecipeGroupID.IronBar, 5)
            .AddTile(TileID.Anvils)
            .Register();
    }
}

public sealed class SurveyorsLensPlayer : ModPlayer
{
    public bool Surveying;

    public override void ResetEffects()
    {
        Surveying = false;
    }
}
