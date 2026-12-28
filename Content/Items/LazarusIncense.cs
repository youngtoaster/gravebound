using Gravebound.Common.Systems;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    public class LazarusIncense : ModItem
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(9, 4));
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

        public override bool CanUseItem(Player player)
        {
            return GraveboundSystem.GetGhostPlayers().Count > 0;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.95f, Pitch = -0.15f }, player.Center);

                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ModPacket packet = Mod.GetPacket();
                    packet.Write((byte)PacketType.RequestUseReviveItem);
                    packet.Write((byte)3);       // Revive up to 3 ghosts simultaneously
                    packet.Write(0.50f);         // 50% HP
                    packet.Write(true);          // Brief Resurrection Weakness debuff
                    packet.WriteVector2(player.Center);
                    packet.Send();
                }
                else
                {
                    GraveboundSystem.Instance?.ServerHandleReviveConsumable(player.whoAmI, 3, 0.50f, true, player.Center);
                }
            }
            return true;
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
