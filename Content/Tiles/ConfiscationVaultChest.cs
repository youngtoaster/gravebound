using Gravebound.Common.Players;
using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.DataStructures;

namespace Gravebound.Content.Tiles
{
    /// <summary>
    /// Locked iron vault chest inside The Ashen Gaol.
    /// Restores each player's exact stripped inventory from GraveboundSystem.ConfiscationVault.
    /// </summary>
    public class ConfiscationVaultChest : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileLighted[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
            TileObjectData.newTile.CoordinateHeights = [16, 16];
            TileObjectData.newTile.Origin = new Point16(0, 1);
            TileObjectData.addTile(Type);

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(212, 168, 75), name);
            DustType = DustID.Iron;
            HitSound = SoundID.Tink;
            AnimationFrameHeight = 34;
        }

        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            if (++frameCounter < 9) return;
            frameCounter = 0;
            frame = (frame + 1) % 6;
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.55f;
            g = 0.44f;
            b = 0.18f;
        }

        public override bool RightClick(int i, int j)
        {
            Player player = Main.LocalPlayer;
            if (player.GetModPlayer<GraveboundPlayer>().isGhost)
                return false;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RequestOpenVault);
                packet.Send();
            }
            else
            {
                GraveboundSystem.Instance?.ServerHandleOpenVault(player.whoAmI);
            }
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.noThrow = 2;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ModContent.ItemType<Items.VaultLockpick>();
        }
    }
}
