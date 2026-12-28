using Gravebound.Common.Players;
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
    public class BlackChapelAltar : ModTile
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
            AddMapEntry(new Color(224, 96, 42), name);
            DustType = DustID.Obsidian;
            HitSound = SoundID.Tink;
            AnimationFrameHeight = 54;
        }

        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            frameCounter++;
            if (frameCounter >= 10)
            {
                frameCounter = 0;
                frame = (frame + 1) % 4;
            }
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.85f;
            g = 0.36f;
            b = 0.14f;
        }

        public override bool RightClick(int i, int j)
        {
            Player player = Main.LocalPlayer;
            if (player.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;

            Tile tile = Framing.GetTileSafely(i, j);
            int left = i - tile.TileFrameX / 18;
            int top = j - tile.TileFrameY / 18;

            SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.7f, Pitch = -0.3f }, new Vector2((left + 1.5f) * 16f, (top + 1.5f) * 16f));

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RequestStartRitual);
                packet.Write((short)left);
                packet.Write((short)top);
                packet.Write(true); // Black Chapel escape ritual
                packet.Send();
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                Common.Systems.GraveboundSystem.Instance?.ServerHandleStartRitual(player.whoAmI, left, top, true);
            }
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ModContent.ItemType<Items.BlackChapelAltarItem>();
        }
    }
}
