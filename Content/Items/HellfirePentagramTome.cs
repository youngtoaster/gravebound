using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    /// <summary>
    /// One-time-use banishment spellbook. Draws a blazing pentagram sigil beneath the nearest/anchored ghost,
    /// fires a massive vertical beam of crimson-gold light, pulls them into Hellfire, and sends them to The Ashen Gaol.
    /// </summary>
    public class HellfirePentagramTome : SpiritRite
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
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.buyPrice(gold: 1);
            Item.UseSound = SoundID.Item119;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.StoneBlock, 6)
                .AddIngredient(ItemID.Torch, 4)
                .AddIngredient(ItemID.FallenStar, 1)
                .Register();
        }
    }
}
