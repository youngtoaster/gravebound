// Isolated CI test mod. Excluded from the Gravebound package and never published.
using System;
using System.Linq;
using Gravebound.Common.Systems;
using Gravebound.Content.NPCs;
using Gravebound.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace GaolTest
{
    public sealed class GaolTest : Mod { }

    public sealed class VerifyWorld : ModSystem
    {
        public override void PostWorldLoad()
        {
            if (!Main.dedServ || Environment.GetEnvironmentVariable("GRAVEBOUND_DISPOSABLE_WORLD") != "yes"
                || Main.worldName != "GaolTestWorld") return;
            if (!ModLoader.TryGetMod("Gravebound",out var mod)) throw new Exception("Gravebound not loaded");
            var commands = mod.GetContent<ModCommand>().Select(command => command.Command).ToHashSet();
            foreach (string name in new[]{"gb_admin","gb_recipes","gb_map","gb_access"})
                if (!commands.Contains(name)) throw new Exception("Missing command " + name);
            var items = mod.GetContent<ModItem>().ToList();
            if (items.Count != 15) throw new Exception("Incomplete item set");
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.DisplayName.Value) || string.IsNullOrWhiteSpace(item.Tooltip.Value))
                    throw new Exception("Missing item text for " + item.Name);
                if (!Main.recipe.Take(Recipe.numRecipes).Any(r => !r.Disabled && r.createItem.type == item.Type &&
                    r.requiredTile.Count == 0 && r.requiredItem.Count > 0))
                    throw new Exception("No craftable recipe for " + item.Name);
            }
            var system = GraveboundSystem.Instance;
            if (!system.RevivalTempleGenerated || !system.EnsureAshenGaolBuilt())
                throw new Exception("Test world has no temple or prison");
            var bounds = system.PrisonTileBounds;
            var spawn = system.GetPrisonSpawnWorldPos();
            if (bounds.Width != 220 || bounds.Height != 72 || system.PrisonLayoutVersion != 5 ||
                Collision.SolidCollision(spawn,20,42) || Collision.LavaCollision(spawn,20,42))
                throw new Exception("Invalid intake landing");
            void CheckFixture(Point top, int size, int type)
            {
                for (int i=0; i<size; i++)
                for (int j=0; j<size; j++)
                {
                    Tile t = Main.tile[top.X+i,top.Y+j];
                    if (!t.HasTile || t.TileType != type || t.TileFrameX != i*18 || t.TileFrameY != j*18)
                        throw new Exception($"Incorrect tile at {top.X+i},{top.Y+j} for {type}");
                }
            }
            var altar = system.RevivalTempleAltarPos;
            CheckFixture(new Point(altar.X-1,altar.Y-1),3,ModContent.TileType<ReviveTempleAltar>());
            CheckFixture(system.BlackChapelTilePos,3,ModContent.TileType<BlackChapelAltar>());
            CheckFixture(system.VaultChestTilePos,2,ModContent.TileType<ConfiscationVaultChest>());
            int ore = 0;
            for (int x=bounds.Left;x<bounds.Right;x++)
            for (int y=bounds.Top;y<bounds.Bottom;y++)
            {
                var tile = Main.tile[x,y];
                if (tile.HasTile && tile.TileType == ModContent.TileType<BrimstoneOre>()) ore++;
            }
            if (ore != 140 || !NPC.AnyNPCs(ModContent.NPCType<DemonWardenNPC>()) ||
                !NPC.AnyNPCs(ModContent.NPCType<WardenOfThePit>()) || !NPC.AnyNPCs(ModContent.NPCType<IronImpGuard>()))
                throw new Exception($"Missing world resources or residents, ore={ore}");
            if (!system.EnsureAshenGaolBuilt() || bounds != system.PrisonTileBounds)
                throw new Exception("Repeated generation changed prison bounds");
            Console.WriteLine("Gravebound world passed: temple, intake, vault, chapel, 140 ore and residents, 15 named items and four commands");
        }
    }
}
