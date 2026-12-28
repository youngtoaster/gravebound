using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    public class SoulTetherBell : ModItem
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(10, 4));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.maxStack = 20;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.consumable = true;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(gold: 1);
            Item.UseSound = SoundID.Item35;
        }

        public override bool CanUseItem(Player player)
        {
            return GraveboundSystem.GetGhostPlayers().Count > 0;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.2f, Volume = 0.9f }, player.Center);

                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ModPacket packet = Mod.GetPacket();
                    packet.Write((byte)PacketType.RequestUseReviveItem);
                    packet.Write((byte)1);       // Revive 1 nearest ghost
                    packet.Write(0.35f);         // 35% HP
                    packet.Write(true);          // Apply Resurrection Weakness debuff
                    packet.WriteVector2(player.Center);
                    packet.Send();
                }
                else
                {
                    GraveboundSystem.Instance?.ServerHandleReviveConsumable(player.whoAmI, 1, 0.35f, true, player.Center);
                }
            }
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.IronBar, 4)
                .AddIngredient(ItemID.GoldBar, 2)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();

            CreateRecipe()
                .AddIngredient(ItemID.LeadBar, 4)
                .AddIngredient(ItemID.GoldBar, 2)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();

            CreateRecipe()
                .AddIngredient(ItemID.IronBar, 4)
                .AddIngredient(ItemID.PlatinumBar, 2)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();

            CreateRecipe()
                .AddIngredient(ItemID.LeadBar, 4)
                .AddIngredient(ItemID.PlatinumBar, 2)
                .AddIngredient(ItemID.FallenStar, 2)
                .Register();
        }
    }
}
