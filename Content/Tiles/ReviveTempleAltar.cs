using Gravebound.Common.Players;
using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Gravebound.Content.Tiles
{
    public class ReviveTempleAltar : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileLighted[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
            TileObjectData.newTile.CoordinateHeights = [16, 16, 16];
            TileObjectData.newTile.Origin = new Point16(1, 2);
            TileObjectData.addTile(Type);

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(102, 185, 224), name);
            DustType = DustID.Stone;
            HitSound = SoundID.Tink;
            AnimationFrameHeight = 54;
        }

        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            frameCounter++;
            if (frameCounter >= 12)
            {
                frameCounter = 0;
                frame = (frame + 1) % 4;
            }
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.25f;
            g = 0.55f;
            b = 0.78f;
        }

        public override bool RightClick(int i, int j)
        {
            Player player = Main.LocalPlayer;
            if (player.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;

            Tile tile = Framing.GetTileSafely(i, j);
            int left = i - tile.TileFrameX / 18;
            int top = j - tile.TileFrameY / 18;

            SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.65f, Pitch = -0.25f }, new Vector2((left + 1.5f) * 16f, (top + 1.5f) * 16f));

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RequestStartRitual);
                packet.Write((short)left);
                packet.Write((short)top);
                packet.Write(false); // Overworld Revive Temple Altar
                packet.Send();
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                Main.NewText("The Revive Temple Altar hums quietly — gather allies in multiplayer to summon spirits.", new Color(170, 210, 235));
            }
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ModContent.ItemType<Items.ReviveTempleAltarItem>();
        }
    }
}
