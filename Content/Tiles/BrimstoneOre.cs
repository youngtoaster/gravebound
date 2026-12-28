using Gravebound.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Gravebound.Content.Tiles
{
    /// <summary>
    /// Mineable prison ore inside The Ashen Gaol. Drops Brimstone Chunks and Hell-Scrip currency.
    /// </summary>
    public class BrimstoneOre : ModTile
    {
        public override void SetStaticDefaults()
        {
            TileID.Sets.Ore[Type] = true;
            Main.tileSolid[Type] = true;
            Main.tileMergeDirt[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileLighted[Type] = true;
            Main.tileSpelunker[Type] = true;
            Main.tileOreFinderPriority[Type] = 310;

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(214, 78, 28), name);

            DustType = DustID.Torch;
            HitSound = SoundID.Tink;
            MineResist = 1.1f;
            MinPick = 35; // Copper Pickaxe works so prisoners are never soft-locked!
            RegisterItemDrop(ModContent.ItemType<BrimstoneChunk>());
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.45f;
            g = 0.16f;
            b = 0.04f;
        }

        public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
        {
            if (fail || effectOnly || noItem) return;

            // Award Hell-Scrip directly on breaking Brimstone Ore so prisoners always earn sentence currency
            var prison = Common.Systems.GraveboundSystem.Instance;
            if (Main.netMode != NetmodeID.MultiplayerClient && prison?.PrisonGenerated == true &&
                prison.PrisonTileBounds.Contains(i, j))
            {
                int scripAmount = Main.rand.NextBool(3) ? 2 : 1;
                Item.NewItem(WorldGen.GetItemSource_FromTileBreak(i, j), i * 16, j * 16, 16, 16, ModContent.ItemType<HellScrip>(), scripAmount);
            }
        }
    }
}
