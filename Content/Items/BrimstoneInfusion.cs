using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    public class BrimstoneInfusion : ModItem
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(7, 6));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 28;
            Item.maxStack = 30;
            Item.useStyle = ItemUseStyleID.DrinkLiquid;
            Item.useAnimation = 17;
            Item.useTime = 17;
            Item.useTurn = true;
            Item.UseSound = SoundID.Item3;
            Item.consumable = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.buyPrice(silver: 75);
            Item.buffType = BuffID.Wrath;
            Item.buffTime = 60 * 120;
            Item.healLife = 100;
            Item.potion = true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<BrimstoneChunk>(4)
                .AddIngredient(ItemID.BottledWater)
                .Register();
        }
    }
}
