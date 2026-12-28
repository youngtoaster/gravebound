using Gravebound.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items
{
    // The server determines the effect from the held item. A failed cast costs nothing.
    public abstract class SpiritRite : ModItem
    {
        public override bool CanUseItem(Player player) => GraveboundSystem.GetGhostPlayers().Count > 0;
        public override bool ConsumeItem(Player player) => false;

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return true;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RequestSpiritRite);
                packet.Write((byte)player.selectedItem);
                packet.Write(Type);
                packet.Send();
            }
            else
                GraveboundSystem.Instance?.ServerUseRite(player.whoAmI, player.selectedItem, Type);
            return true;
        }

        internal static void Spend(Player player, int slot, int itemType)
        {
            if ((uint)slot >= player.inventory.Length || player.inventory[slot].type != itemType)
                slot = System.Array.FindIndex(player.inventory, item => item.type == itemType && !item.IsAir);
            if (slot < 0) return;
            Item item = player.inventory[slot];
            if (--item.stack <= 0) item.TurnToAir();
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, player.whoAmI, PlayerItemSlotID.Inventory0 + slot, item.prefix);
        }
    }
}
