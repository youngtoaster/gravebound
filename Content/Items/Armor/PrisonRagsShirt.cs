using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Items.Armor
{
    [AutoloadEquip(EquipType.Body)]
    public class PrisonRagsShirt : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 20;
            Item.rare = ItemRarityID.Gray;
            Item.value = 0;
            Item.defense = 1;
            Item.vanity = false;
        }
    }
}
