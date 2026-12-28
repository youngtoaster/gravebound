using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items.Armor
{
    [AutoloadEquip(EquipType.Head)]
    public class PrisonRagsHood : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 22;
            Item.rare = ItemRarityID.Gray;
            Item.value = 0;
            Item.defense = 1;
            Item.vanity = false;
        }
    }
}
