using Gravebound.Common.Players;
using Terraria;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    /// <summary>
    /// Ensures Wandering Spirits cannot pick up items, coins, hearts, or stars,
    /// nor use any item or open any item-based container.
    /// </summary>
    public class GhostItemRestrictions : GlobalItem
    {
        public override bool CanPickup(Item item, Player player)
        {
            if (player.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;
            return base.CanPickup(item, player);
        }

        public override bool CanUseItem(Item item, Player player)
        {
            if (player.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;
            return base.CanUseItem(item, player);
        }

        public override bool CanRightClick(Item item)
        {
            if (Main.LocalPlayer != null && Main.LocalPlayer.active &&
                Main.LocalPlayer.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;
            return base.CanRightClick(item);
        }
    }
}
