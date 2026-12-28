using System;
using System.Linq;
using Gravebound.Common.Players;
using Gravebound.Content.NPCs;
using Gravebound.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static Gravebound.Common.Systems.GaolPlan;

namespace Gravebound.Common.Systems
{
    public partial class GraveboundSystem
    {
        internal bool Crown => PrisonLayoutVersion >= 5;
        internal Vector2 FloorPosition(int x, int floor) =>
            new((PrisonTileBounds.X + x) * 16 - 10, (PrisonTileBounds.Y + floor) * 16 - 42);

        public Vector2 GetPrisonSpawnWorldPos() =>
            PrisonTileBounds == Rectangle.Empty ? new Vector2(Main.spawnTileX * 16, (Main.spawnTileY - 3) * 16)
                : Crown ? FloorPosition(Spawn, Intake) : FloorPosition(12, 23);

        private static bool OccupiedSite(Rectangle area)
        {
            area.Inflate(2, 2);
            if (!WorldGen.InWorld(area.Left, area.Top, 12) || !WorldGen.InWorld(area.Right, area.Bottom, 12)) return true;
            foreach (var chest in Main.chest)
                if (chest != null && area.Contains(chest.x, chest.y)) return true;
            foreach (var sign in Main.sign)
                if (sign != null && area.Contains(sign.x, sign.y)) return true;
            return TileEntity.ByPosition.Keys.Any(p => area.Contains(p.X, p.Y));
        }

        public bool EnsureAshenGaolBuilt(bool rebuild = false)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return false;
            if (!rebuild && PrisonGenerated && PrisonTileBounds != Rectangle.Empty)
            {
                EnsurePrisonResidents();
                return true; // An existing world is upgraded only by a confirmed rebuild.
            }

            Rectangle site = PrisonTileBounds;
            if (site == Rectangle.Empty)
            {
                // Try both directions before writing a single tile. Leave structures with
                // storage, signs and tile entities alone, including the two-tile margin.
                foreach (int dy in new[] { 190, 151, 117 })
                {
                    int mid = (Main.maxTilesX - Width) / 2;
                    for (int i = 0; i < Main.maxTilesX / 32; i++)
                    {
                        int x = mid + (i % 2 == 1 ? -1 : 1) * ((i + 1) / 2) * 32;
                        if (x < 100 || x + Width > Main.maxTilesX - 100) continue;
                        var candidate = new Rectangle(x, Main.maxTilesY - dy, Width, Height);
                        if (OccupiedSite(candidate)) continue;
                        site = candidate;
                        break;
                    }
                    if (site != Rectangle.Empty) break;
                }
            }
            if (site.Width != Width || site.Height != Height || OccupiedSite(site))
            {
                Gravebound.BroadcastChat("[Gravebound] No clear Gaol site. Check the footprint for chests, signs or tile entities.", Color.Orange);
                return false;
            }

            int ox = site.X, oy = site.Y;
            var plan = Build();
            PrisonGenerated = false;
            PrisonTileBounds = site;
            foreach (NPC npc in Main.npc)
            {
                if (!npc.active || !site.Contains((int)npc.Center.X / 16, (int)npc.Center.Y / 16)) continue;
                if (npc.ModNPC is IronImpGuard or WardenOfThePit or DemonWardenNPC)
                {
                    npc.active = false;
                    if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
                }
            }

            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                Tile t = Main.tile[ox + x, oy + y];
                t.ClearEverything();
                t.WallType = (ushort)(plan.Walls[x,y] switch {
                    Back.Stone => WallID.GrayBrick, Back.Cage => WallID.IronFence,
                    Back.Ember => WallID.HellstoneBrickUnsafe, Back.Red => WallID.RedBrick,
                    Back.Steel => WallID.IronBrick, _ => WallID.ObsidianBrickUnsafe
                });
                Block kind = plan.Tiles[x, y];
                if (kind == Block.Air) continue;
                t.HasTile = true;
                t.TileType = (ushort)(kind switch {
                    Block.Iron => TileID.IronBrick, Block.Brass => TileID.GoldBrick,
                    Block.Chain => TileID.Chain, Block.Platform => TileID.Platforms,
                    Block.Ore => ModContent.TileType<BrimstoneOre>(), _ => TileID.ObsidianBrick
                });
                if (kind == Block.Platform) t.TileFrameY = 13 * 18;
            }
            // Write deterministic multi-tile frames on flat floors. Placement hooks on
            // protected worlds must never leave an empty vault or a missing exit.
            void Fixture(int left, int floor, int size, int type)
            {
                for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    Tile tile = Main.tile[ox + left + x, oy + floor - size + y];
                    tile.HasTile = true;
                    tile.TileType = (ushort)type;
                    tile.TileFrameX = (short)(x * 18);
                    tile.TileFrameY = (short)(y * 18);
                }
            }
            VaultChestTilePos = new Point(ox + Vault, oy + Intake - 2);
            BlackChapelTilePos = new Point(ox + Chapel, oy + Depths - 3);
            Fixture(Vault, Intake, 2, ModContent.TileType<ConfiscationVaultChest>());
            Fixture(Chapel, Depths, 3, ModContent.TileType<BlackChapelAltar>());

            void Furnish(int x, int floor, int type) => WorldGen.PlaceObject(ox + x, oy + floor - 1, type, mute: true);
            Furnish(25, Intake, TileID.WorkBenches);
            Furnish(34, Intake, TileID.Tables);
            Furnish(63, Intake, TileID.Bookcases);
            Furnish(132, Intake, TileID.Tables);
            Furnish(144, Intake, TileID.Bookcases);
            Furnish(18, Exchange, TileID.Hellforge);
            Furnish(27, Exchange, TileID.Anvils);
            Furnish(66, Exchange, TileID.WorkBenches);
            Furnish(74, Exchange, TileID.Campfire);
            Furnish(92, Exchange, TileID.Tables);
            Furnish(183, Exchange, TileID.Bookcases);
            Furnish(71, Depths, TileID.Campfire);

            foreach (int floor in new[] { Intake, Exchange, Depths })
            {
                for (int x = 8; x < Width - 5; x += 13)
                {
                    if (plan.Tiles[x, floor - 5] != Block.Air) continue;
                    int style = x >= 166 ? 5 : floor == Exchange ? 3 : 6;
                    WorldGen.PlaceTile(ox + x, oy + floor - 5, TileID.Torches, mute: true, forced: true, style: style);
                }
            }
            for (int x = site.Left; x < site.Right; x++)
            for (int y = site.Top; y < site.Bottom; y++)
            {
                Tile t = Main.tile[x,y];
                if (t.HasTile && !Main.tileFrameImportant[t.TileType]) WorldGen.TileFrame(x, y);
                WorldGen.SquareWallFrame(x, y);
            }

            PrisonLayoutVersion = CurrentPrisonLayoutVersion;
            PrisonGenerated = true;
            WardenDefeated = PrisonEscapeAlerted = false;
            _brimstoneRegenTimer = 0;
            if (Main.netMode == NetmodeID.Server)
                for (int x = 0; x < Width; x += 32)
                    for (int y = 0; y < Height; y += 32)
                        NetMessage.SendTileSquare(-1, ox + x, oy + y, Math.Min(32, Width - x), Math.Min(32, Height - y));

            BroadcastPrisonBounds();
            BroadcastSystemState();
            EnsurePrisonResidents();
            return true;
        }

        internal void RebuildAshenGaolAdmin()
        {
            if (CurrentRitual.Active || HasPendingTransfer())
            {
                Gravebound.BroadcastChat("[Gravebound] Finish the active ritual or transfer before rebuilding.", Color.Orange);
                return;
            }
            if (!EnsureAshenGaolBuilt(rebuild: true)) return;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active || p.dead) continue;
                if (p.GetModPlayer<GraveboundPlayer>().inHellPrison ||
                    PrisonTileBounds.Contains((int)p.Center.X / 16, (int)p.Center.Y / 16))
                    BroadcastTeleport(i, GetPrisonSpawnWorldPos());
            }
            Gravebound.BroadcastChat("[Gravebound] The Hollow Crown is open. All confiscated equipment remains in the vault.", Color.Gold);
        }

        private void EnsurePrisonResidents()
        {
            void Resident(int type, int x, int floor)
            {
                int id = NPC.NewNPC(NPC.GetSource_NaturalSpawn(), (PrisonTileBounds.X + x) * 16,
                    (PrisonTileBounds.Y + floor) * 16 - 2, type);
                if (Main.netMode == NetmodeID.Server && (uint)id < Main.maxNPCs)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, id);
            }
            int trader = ModContent.NPCType<DemonWardenNPC>(), guard = ModContent.NPCType<IronImpGuard>(), boss = ModContent.NPCType<WardenOfThePit>();
            if (!NPC.AnyNPCs(trader)) Resident(trader, Crown ? Market : 86, Crown ? Exchange : 54);
            if (!NPC.AnyNPCs(guard))
            {
                var posts = Crown ? new[] { (60,21), (94,21), (149,21), (178,21), (130,42), (95,63) }
                    : new[] { (54,19), (86,28), (122,28), (100,10), (174,21), (150,63) };
                foreach (var (x, y) in posts) Resident(guard, x, y);
            }
            if (!WardenDefeated && !NPC.AnyNPCs(boss)) Resident(boss, Crown ? Pit : 190, Crown ? Depths : 62);
        }
    }
}
