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
        public override CommandType Type => CommandType.World;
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

    public class GbTempleInfoCommand : ModCommand
    {
        public override CommandType Type => CommandType.World;
        public override string Command => "gb_templeinfo";
        public override string Description => "Shows the direction and distance to the world's generated Revival Temple.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var sys = GraveboundSystem.Instance;
            if (sys == null || !sys.RevivalTempleGenerated)
            {
                caller.Reply("[Gravebound] No Revival Temple generated yet — ask an admin to rebuild it.", Color.Orange);
                return;
            }
            int dx = sys.RevivalTempleAltarPos.X - Main.spawnTileX;
            string dir = dx >= 0 ? "EAST" : "WEST";
            caller.Reply($"[Gravebound] Revival Temple is {Math.Abs(dx)} blocks {dir} of spawn (tile {sys.RevivalTempleAltarPos.X}, {sys.RevivalTempleAltarPos.Y}).",
                new Color(145, 225, 255));
        }
    }

    public sealed class RecipeCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_recipes";
        public override string Description => "Browse every Gravebound recipe and pin an ingredient checklist.";
        public override void Action(CommandCaller caller, string input, string[] args) => FieldGuide.Open(false);
    }

    public sealed class GaolMapCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_map";
        public override string Description => "View the Gaol floor plan and your position.";
        public override void Action(CommandCaller caller, string input, string[] args) => FieldGuide.OpenMap();
    }

    public sealed class GrantTestAccessCommand : ModCommand
    {
        public override CommandType Type => CommandType.Console;
        public override string Command => "gb_access";
        public override string Usage => "gb_access list | grant <slot> | revoke <slot>";
        public override string Description => "Manage Gravebound testing access for this connection.";
        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (caller.CommandType != CommandType.Console || Main.netMode != NetmodeID.Server) return;
            if (args.Length == 1 && args[0] == "list")
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                    if (Main.player[i].active) caller.Reply($"{i}  {Main.player[i].name}   testing={AdminTools.Allowed(i)}");
                return;
            }
            if (args.Length != 2 || (args[0] != "grant" && args[0] != "revoke") ||
                !int.TryParse(args[1], out int slot) || (uint)slot >= Main.maxPlayers || !Main.player[slot].active)
            { caller.Reply(Usage); return; }
            var p = Main.player[slot];
            p.GetModPlayer<GraveboundPlayer>().AdminSession = args[0] == "grant";
            caller.Reply($"{p.name}   testing={AdminTools.Allowed(slot)}");
            Gravebound.SendChatToPlayer(slot, AdminTools.Allowed(slot) ? "Testing enabled. Use /gb_admin." : "Testing access removed.", Color.Gold);
        }
    }

    // Keep existing shortcuts, but send every privileged operation through server authorization.
    public abstract class TestingShortcut : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        internal abstract TestAction Operation { get; }
        public override string Description => "Gravebound testing • " + Operation;
        public override void Action(CommandCaller caller, string input, string[] args) => AdminTools.Request(Operation);
    }

    public sealed class GbOpenCommand : TestingShortcut
    {
        public override string Command => "gb_admin";
        internal override TestAction Operation => TestAction.Open;
    }

    public sealed class GbReviveCommand : TestingShortcut
    {
        public override string Command => "gb_reviveall";
        internal override TestAction Operation => TestAction.Revive;
    }

    public sealed class GbWipeCommand : TestingShortcut
    {
        public override string Command => "gb_sendprison";
        internal override TestAction Operation => TestAction.Wipe;
    }

    public sealed class GbFreeCommand : TestingShortcut
    {
        public override string Command => "gb_clearprison";
        internal override TestAction Operation => TestAction.Free;
    }

    public sealed class GbWardenCommand : TestingShortcut
    {
        public override string Command => "gb_spawnwarden";
        internal override TestAction Operation => TestAction.Warden;
    }

    public sealed class GbGhostCommand : TestingShortcut
    {
        public override string Command => "gb_ghost";
        internal override TestAction Operation => TestAction.Ghost;
    }

    public sealed class GbBuildPrisonCommand : TestingShortcut
    {
        public override string Command => "gb_rebuildprison";
        internal override TestAction Operation => TestAction.BuildPrison;
    }

    public sealed class GbCompassKitCommand : TestingShortcut
    {
        public override string Command => "gb_givemats";
        internal override TestAction Operation => TestAction.CompassKit;
    }

    public sealed class GbCompassCommand : TestingShortcut
    {
        public override string Command => "gb_givecompass";
        internal override TestAction Operation => TestAction.Compass;
    }

    public sealed class GbBookKitCommand : TestingShortcut
    {
        public override string Command => "gb_givebookmats";
        internal override TestAction Operation => TestAction.BookKit;
    }

    public sealed class GbBooksCommand : TestingShortcut
    {
        public override string Command => "gb_givebooks";
        internal override TestAction Operation => TestAction.Books;
    }

    public sealed class GbBuildTempleCommand : TestingShortcut
    {
        public override string Command => "gb_rebuildtemple";
        internal override TestAction Operation => TestAction.BuildTemple;
    }
}
