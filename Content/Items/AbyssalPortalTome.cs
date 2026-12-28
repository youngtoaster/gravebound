using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    /// <summary>
    /// One-time-use banishment spellbook. Opens the Hellfire Portal so chained demon hands
    /// drag the nearest/anchored ghost straight into The Ashen Gaol.
    /// </summary>
    public class AbyssalPortalTome : SpiritRite
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(7, 6));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.maxStack = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 35;
            Item.useAnimation = 35;
            Item.consumable = true;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.buyPrice(gold: 2);
            Item.UseSound = SoundID.Item119;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.StoneBlock, 6)
                .AddIngredient(ItemID.AshBlock, 4)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();

            CreateRecipe()
                .AddIngredient(ItemID.Obsidian, 4)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();
        }
    }
}
