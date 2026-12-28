using System;
using System.Collections.Generic;
using Gravebound.Common.Players;
using Gravebound.Content.Items;
using Gravebound.Content.NPCs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    internal enum TestAction : byte
    {
        Open, Give, Materials, AllItems, Compass, CompassKit, Books, BookKit, Coins,
        Temple, Prison, Market, Quarry, Vault, Arena, Chapel, Spawn, Return,
        Merchant, Guard, Wraith, Warden, Alert, Restock, Ghost, Revive, Enter,
        Wipe, Free, BuildPrison, BuildTemple, StopRitual, Recover, Status
    }

    internal static class AdminTools
    {
        internal static bool Allowed(int id) => Main.netMode == NetmodeID.SinglePlayer ||
            (Main.netMode == NetmodeID.Server && (NetMessage.DoesPlayerSlotCountAsAHost(id) ||
             Main.player[id].GetModPlayer<GraveboundPlayer>().AdminSession));

        internal static void Request(TestAction action, int index = 0, int count = 1)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
                Execute(Main.myPlayer, action, index, count);
            else if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                var msg = Gravebound.Instance.GetPacket();
                msg.Write((byte)PacketType.RequestAdmin);
                msg.Write((byte)action);
                msg.Write((short)index);
                msg.Write((byte)count);
                msg.Send();
            }
        }

        internal static void Execute(int id, TestAction action, int index, int count)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || (uint)id >= Main.maxPlayers || !Main.player[id].active) return;
            void Reply(string text) => Gravebound.SendChatToPlayer(id, "[Gravebound] " + text, Color.Gold);
            if (!Allowed(id))
            {
                Reply($"Testing requires the host or a server console grant (gb_access grant {id}).");
                return;
            }
            if (action == TestAction.Open)
            {
                if (Main.netMode == NetmodeID.SinglePlayer) FieldGuide.Open(true);
                else
                {
                    var response = Gravebound.Instance.GetPacket();
                    response.Write((byte)PacketType.ShowAdmin);
                    response.Send(id);
                }
                return;
            }
            var sys = GraveboundSystem.Instance;
            if (sys == null) return;
            Player player = Main.player[id];
            var mp = player.GetModPlayer<GraveboundPlayer>();
            if (action == TestAction.Status)
            {
                Reply($"Players {GraveboundSystem.GetActiveConnectedPlayerCount()}   Spirits {GraveboundSystem.GetGhostPlayers().Count}   Vaults {sys.ConfiscationVault.Count}   Layout v{sys.PrisonLayoutVersion}");
                return;
            }
            if (action == TestAction.Free) { sys.ServerClearPrisonAdmin(); return; }
            if (action == TestAction.Revive) { sys.ServerReviveAllAdmin(); return; }
            if (action == TestAction.StopRitual) { sys.CurrentRitual.Active = false; sys.BroadcastRitualState(); return; }
            if (player.dead || sys.Transferring(id)) { Reply("Wait until you have respawned or arrived."); return; }

            if (action == TestAction.Ghost)
            {
                if (mp.inHellPrison) { Reply("Leave prison first."); return; }
                if (mp.isGhost) sys.ServerLeaveTestGhost(id);
                else
                {
                    var anchor = GraveboundSystem.FindClosestLivingPlayer(player.Center, id);
                    mp.ApplySyncedState(true, anchor?.whoAmI ?? -1, false);
                    sys.BroadcastPlayerState(id);
                }
                return;
            }
            if (mp.isGhost) { Reply("Turn off ghost mode first."); return; }

            void Give(int type, int quantity)
            {
                int limit = Terraria.GameContent.ContentSamples.ItemsByType[type].maxStack;
                player.QuickSpawnItem(player.GetSource_Misc("GraveboundTest"), type, Math.Clamp(quantity, 1, Math.Max(1, limit)));
            }
            void Kit(Blueprint recipe)
            {
                foreach (var part in recipe.Parts) Give(part.Type, part.Amount);
            }
            void Spawn(int type)
            {
                int n = NPC.NewNPC(NPC.GetSource_NaturalSpawn(), (int)player.Center.X + 72, (int)player.Bottom.Y, type);
                if (Main.netMode == NetmodeID.Server && (uint)n < Main.maxNPCs)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, n);
            }

            if ((byte)action >= (byte)TestAction.Temple && (byte)action <= (byte)TestAction.Return)
            {
                sys.TestTravel(player, action);
                return;
            }
            switch (action)
            {
                case TestAction.Give:
                case TestAction.Materials:
                    if ((uint)index >= RecipeBook.Entries.Count) return;
                    var selected = RecipeBook.Entries[index];
                    if (action == TestAction.Give) Give(selected.Type, Math.Clamp(count, 1, 99));
                    else Kit(selected);
                    break;
                case TestAction.AllItems:
                    HashSet<int> seen = new();
                    foreach (var b in RecipeBook.Entries)
                        if (seen.Add(b.Type)) Give(b.Type, 1);
                    break;
                case TestAction.Compass: Give(RecipeBook.For<AltarTempleCompass>().Type, 1); break;
                case TestAction.CompassKit: Kit(RecipeBook.For<AltarTempleCompass>()); break;
                case TestAction.Books:
                    Give(RecipeBook.For<HellfirePentagramTome>().Type, 1);
                    Give(RecipeBook.For<AbyssalPortalTome>().Type, 1);
                    break;
                case TestAction.BookKit:
                    Kit(RecipeBook.For<HellfirePentagramTome>());
                    Kit(RecipeBook.For<AbyssalPortalTome>());
                    break;
                case TestAction.Coins: Give(ItemID.GoldCoin, 10); Give(ModContent.ItemType<HellScrip>(), 50); break;
                case TestAction.Merchant: Spawn(ModContent.NPCType<DemonWardenNPC>()); break;
                case TestAction.Guard: Spawn(ModContent.NPCType<IronImpGuard>()); break;
                case TestAction.Wraith: Spawn(ModContent.NPCType<RitualWraith>()); break;
                case TestAction.Warden:
                    if (NPC.AnyNPCs(ModContent.NPCType<WardenOfThePit>())) Reply("A Warden is already alive. Visit the arena to find him.");
                    else sys.ServerSpawnWardenAdmin(player.Center);
                    break;
                case TestAction.Alert:
                    sys.PrisonEscapeAlerted = !sys.PrisonEscapeAlerted;
                    sys.BroadcastSystemState();
                    Reply(sys.PrisonEscapeAlerted ? "Prison alarm raised." : "Prison alarm cleared.");
                    break;
                case TestAction.Restock: sys.RestockForTest(); break;
                case TestAction.Enter: sys.ServerSendSinglePlayerToPrison(id, true); break;
                case TestAction.Wipe: sys.ServerTriggerTotalWipe(); break;
                case TestAction.BuildPrison: sys.RebuildAshenGaolAdmin(); break;
                case TestAction.BuildTemple: sys.EnsureRevivalTempleBuilt(true); break;
                case TestAction.Recover: sys.TryServerRestoreVaultForPlayer(id, false); break;
            }
        }
    }

    public partial class GraveboundSystem
    {
        internal bool Transferring(int id) => InTransit(id);
        internal void RestockForTest() { if (PrisonGenerated) ReplenishBrimstoneVeins(); }

        internal void TestTravel(Player p, TestAction action)
        {
            var mp = p.GetModPlayer<GraveboundPlayer>();
            void Reply(string msg) => Gravebound.SendChatToPlayer(p.whoAmI, "[Gravebound] " + msg, Color.Gold);
            bool inside = (byte)action >= (byte)TestAction.Prison && (byte)action <= (byte)TestAction.Chapel;
            if (mp.inHellPrison && !inside) { Reply("Finish the escape or free prisoners before leaving."); return; }
            if (inside && !EnsureAshenGaolBuilt()) return;
            if (action == TestAction.Temple)
            {
                EnsureRevivalTempleBuilt(false);
                if (!RevivalTempleGenerated) { Reply("No temple could be built."); return; }
            }
            if (action == TestAction.Return && mp.AdminReturn == null) { Reply("No previous location saved."); return; }
            Vector2 target = action switch {
                TestAction.Temple => new Vector2((RevivalTempleAltarPos.X - 3) * 16, (RevivalTempleAltarPos.Y - 2) * 16),
                TestAction.Spawn => new Vector2(Main.spawnTileX * 16, (Main.spawnTileY - 3) * 16),
                TestAction.Return => mp.AdminReturn.Value,
                TestAction.Market => Crown ? FloorPosition(GaolPlan.Market + 3, 42) : FloorPosition(87,56),
                TestAction.Quarry => FloorPosition(12,63),
                TestAction.Vault => FloorPosition(VaultChestTilePos.X - PrisonTileBounds.X - 2, VaultChestTilePos.Y - PrisonTileBounds.Y + 2),
                TestAction.Arena => Crown ? FloorPosition(GaolPlan.Pit - 6, 63) : FloorPosition(187,66),
                TestAction.Chapel => FloorPosition(BlackChapelTilePos.X - PrisonTileBounds.X - 2, BlackChapelTilePos.Y - PrisonTileBounds.Y + 3),
                _ => GetPrisonSpawnWorldPos()
            };
            // Visit without confiscation. Resolve a walkable landing before changing position.
            for (int r = 0; r <= 14; r++)
            for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                int x = (int)(target.X + p.width / 2) / 16 + dx;
                int y = (int)Math.Round((target.Y + p.height) / 16f) + dy;
                if (!WorldGen.InWorld(x, y, 12) || (inside && !PrisonTileBounds.Contains(x, y - 1))) continue;
                Tile floor = Main.tile[x, y];
                if (!floor.HasTile || !Main.tileSolid[floor.TileType] || floor.IsActuated) continue;
                Vector2 dest = new(x * 16 + 8 - p.width / 2, y * 16 - p.height);
                if (Collision.SolidCollision(dest, p.width, p.height) || Collision.LavaCollision(dest, p.width, p.height)) continue;
                mp.AdminReturn = p.position;
                BroadcastTeleport(p.whoAmI, dest);
                return;
            }
            Reply("No clear landing was found near that destination.");
        }
    }
}
