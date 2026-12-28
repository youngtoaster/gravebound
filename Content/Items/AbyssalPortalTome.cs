using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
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
    public class AbyssalPortalTome : ModItem
    {
        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(10, 4));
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

        public override bool CanUseItem(Player player)
        {
            return GraveboundSystem.GetGhostPlayers().Count > 0;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ModPacket pkt = Mod.GetPacket();
                    pkt.Write((byte)PacketType.RequestBanishGhost);
                    pkt.Write((byte)CutsceneMode.PortalDrag);
                    pkt.WriteVector2(player.Center);
                    pkt.Send();
                }
                else
                {
                    GraveboundSystem.Instance?.ServerHandleBanishSpell(player.whoAmI, CutsceneMode.PortalDrag, player.Center);
                }
            }
            return true;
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
