using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    /// <summary>
    /// Relic compass crafted at a Work Bench during the "BRING THEM BACK!" quest.
    /// Points a glowing waypoint directly toward the closest Revive Temple Altar.
    /// </summary>
    public class AltarTempleCompass : ModItem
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
            Item.maxStack = 1;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = 24;
            Item.useAnimation = 24;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(silver: 50);
            Item.UseSound = SoundID.Item29;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ModPacket pkt = Mod.GetPacket();
                    pkt.Write((byte)PacketType.RequestLocateAltar);
                    pkt.Send();
                }
                else
                {
                    GraveboundSystem.Instance?.ServerSendAltarCompassWaypoint(player.whoAmI);
                }
            }
            return true;
        }

        public override void UpdateInventory(Player player)
        {
            // Holding or crafting the Altar Temple Compass auto-advances the "BRING THEM BACK!" quest to Stage 2!
            if (player.whoAmI == Main.myPlayer)
            {
                GraveboundSystem.Instance?.NotifyLocalCompassOwned();
            }
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddRecipeGroup(RecipeGroupID.IronBar, 3)
                .AddIngredient(ItemID.FallenStar, 1)
                .Register();
        }
    }
}
