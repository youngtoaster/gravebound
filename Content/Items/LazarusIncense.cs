using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    public class LazarusIncense : SpiritRite
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(7, 6));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.maxStack = 10;
            Item.useTime = 45;
            Item.useAnimation = 45;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.consumable = true;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.buyPrice(gold: 8);
            Item.UseSound = SoundID.Item29;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<SoulTetherBell>(2)
                .AddIngredient(ItemID.LifeCrystal, 1)
                .AddIngredient(ItemID.ManaCrystal, 1)
                .AddIngredient(ItemID.HellstoneBar, 5)
                .Register();
        }
    }
}
