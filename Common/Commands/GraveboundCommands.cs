using System;
using Gravebound.Common.Players;
using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Common.Commands
{
    public class GbStatusCommand : ModCommand
    {
        public override CommandType Type => CommandType.World | CommandType.Chat;
        public override string Command => "gb_status";
        public override string Description => "Display active, living, ghost, prison, and vault counts.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int active = GraveboundSystem.GetActiveConnectedPlayerCount();
            int living = GraveboundSystem.GetLivingPlayerCount();
            int ghosts = GraveboundSystem.GetGhostPlayers().Count;
            var sys = GraveboundSystem.Instance;
            caller.Reply(
                $"[Gravebound] Active={active} | Living={living} | Ghosts={ghosts} | WipeActive={sys?.ServerWipeActive} | Vaults={sys?.ConfiscationVault.Count} | WardenDefeated={sys?.WardenDefeated}",
                new Color(140, 210, 245));
        }
    }

    public class GbReviveAllCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_reviveall";
        public override string Description => "Revive all currently haunting ghosts across the server.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            GraveboundSystem.Instance?.ServerReviveAllAdmin();
        }
    }

    public class GbSendPrisonCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_sendprison";
        public override string Description => "Turns online player(s) into ghosts, plays the demon-portal drag cutscene, and sends them to The Ashen Gaol.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            GraveboundSystem.Instance?.ServerTriggerTotalWipe();
        }
    }

    public class GbClearPrisonCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_clearprison";
        public override string Description => "Free all players from The Ashen Gaol, restore vaults, and return to spawn.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            GraveboundSystem.Instance?.ServerClearPrisonAdmin();
        }
    }

    public class GbSpawnWardenCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_spawnwarden";
        public override string Description => "Spawn the Warden of the Pit mini-boss near the caller.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            Vector2 pos = caller.Player != null
                ? caller.Player.Center
                : (GraveboundSystem.Instance?.GetPrisonSpawnWorldPos() ?? new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f));
            GraveboundSystem.Instance?.ServerSpawnWardenAdmin(pos);
        }
    }

    public class GbGhostToggleCommand : ModCommand
    {
        public override CommandType Type => CommandType.World | CommandType.Chat;
        public override string Command => "gb_ghost";
        public override string Description => "Toggle Wandering Spirit ghost state for quick testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            Player p = caller.Player;
            if (p == null)
            {
                caller.Reply("Run /gb_ghost from a player client.", Color.OrangeRed);
                return;
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                var mp = p.GetModPlayer<GraveboundPlayer>();
                if (!mp.isGhost)
                {
                    ModPacket pkt = Mod.GetPacket();
                    pkt.Write((byte)PacketType.RequestEnterGhost);
                    pkt.WriteVector2(p.Center);
                    pkt.Send();
                }
                else
                {
                    ModPacket pkt = Mod.GetPacket();
                    pkt.Write((byte)PacketType.RequestUseReviveItem);
                    pkt.Write((byte)1);
                    pkt.Write(1.0f);
                    pkt.Write(false);
                    pkt.WriteVector2(p.Center);
                    pkt.Send();
                }
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                var mp = p.GetModPlayer<GraveboundPlayer>();
                mp.ApplySyncedState(!mp.isGhost, -1, mp.inHellPrison);
                caller.Reply($"[Gravebound] Ghost mode = {mp.isGhost}", new Color(130, 210, 245));
            }
        }
    }

    public class GbJoinPrisonCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_joinprison";
        public override string Description => "Descend voluntarily into The Ashen Gaol to aid imprisoned allies.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket pkt = Mod.GetPacket();
                pkt.Write((byte)PacketType.RequestJoinPrison);
                pkt.Send();
            }
            else
            {
                GraveboundSystem.Instance?.ServerSendSinglePlayerToPrison(caller.Player.whoAmI, notify: true);
            }
        }
    }

    public class GbRebuildPrisonCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_rebuildprison";
        public override string Description => "Rebuild The Ashen Gaol as the huge 220x72 v3 Hell City Prison.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            GraveboundSystem.Instance?.RebuildAshenGaolAdmin();
        }
    }

    public class GbGiveMatsCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_givemats";
        public override string Description => "Gives 3 Iron Bars and 1 Fallen Star to craft the Altar Temple Compass.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (caller.Player == null) return;
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.IronBar, 3);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.FallenStar, 1);
            caller.Reply("[Gravebound] Granted 3 Iron Bars + 1 Fallen Star.", new Color(110, 238, 158));
        }
    }

    public class GbGiveCompassCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_givecompass";
        public override string Description => "Gives the Altar Temple Compass directly for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (caller.Player == null) return;
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ModContent.ItemType<Content.Items.AltarTempleCompass>(), 1);
            caller.Reply("[Gravebound] Granted Altar Temple Compass.", new Color(145, 225, 255));
        }
    }

    public class GbGiveBookMatsCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_givebookmats";
        public override string Description => "Gives materials to craft either banishment spellbook (6 Stone, 4 Torches, 4 Ash, 2 Fallen Stars).";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (caller.Player == null) return;
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.StoneBlock, 6);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.Torch, 4);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.AshBlock, 4);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ItemID.FallenStar, 2);
            caller.Reply("[Gravebound] Granted banishment spellbook crafting materials.", new Color(255, 198, 120));
        }
    }

    public class GbGiveBooksCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_givebooks";
        public override string Description => "Gives both Pentagram Seal and Portal of Damnation spellbooks directly.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (caller.Player == null) return;
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ModContent.ItemType<Content.Items.HellfirePentagramTome>(), 1);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_Misc("GraveboundAdmin"), ModContent.ItemType<Content.Items.AbyssalPortalTome>(), 1);
            caller.Reply("[Gravebound] Granted Pentagram Seal & Portal of Damnation.", new Color(255, 130, 75));
        }
    }

    public class GbRebuildTempleCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_rebuildtemple";
        public override string Description => "Generates a fresh random distant Revival Temple on the surface.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            GraveboundSystem.Instance?.EnsureRevivalTempleBuilt(forceRebuild: true);
        }
    }

    public class GbTempleInfoCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat | CommandType.World;
        public override string Command => "gb_templeinfo";
        public override string Description => "Shows the direction and distance to the world's generated Revival Temple.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var sys = GraveboundSystem.Instance;
            if (sys == null || !sys.RevivalTempleGenerated)
            {
                caller.Reply("[Gravebound] No Revival Temple generated yet — run /gb_rebuildtemple.", Color.Orange);
                return;
            }
            int dx = sys.RevivalTempleAltarPos.X - Main.spawnTileX;
            string dir = dx >= 0 ? "EAST" : "WEST";
            caller.Reply($"[Gravebound] Revival Temple is {Math.Abs(dx)} blocks {dir} of spawn (tile {sys.RevivalTempleAltarPos.X}, {sys.RevivalTempleAltarPos.Y}).",
                new Color(145, 225, 255));
        }
    }
}
