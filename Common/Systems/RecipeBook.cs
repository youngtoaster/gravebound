using System;
using System.Collections.Generic;
using System.Linq;
using Gravebound.Content.Items;
using Gravebound.Content.Items.Armor;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    // The UI, material kits, quest checklist and native Terraria recipes all read these same entries.
    internal readonly record struct Material(int Type, int Amount, bool Bars = false)
    {
        public string Name => Bars ? "Iron / Lead Bar" : Lang.GetItemNameValue(Type);
        public int Owned(Player player)
        {
            int count = 0;
            // Terraria crafts from inventory slots 0..57, not the mouse item.
            for (int i = 0; i < 58; i++)
            {
                Item item = player.inventory[i];
                if (item.type == Type || (Bars && item.type == ItemID.LeadBar)) count += item.stack;
            }
            return count;
        }
    }

    internal sealed record Blueprint(int Type, int Amount, Material[] Parts)
    {
        public string Name => Lang.GetItemNameValue(Type);
        public bool Ready(Player p) => Parts.All(m => m.Owned(p) >= m.Amount);
        public string Summary => string.Join(" + ", Parts.Select(m => $"{m.Amount} {m.Name}"));
        public string Progress(Player p) => string.Join("   ", Parts.Select(m => $"{Math.Min(m.Owned(p), m.Amount)}/{m.Amount} {m.Name}"));
    }

    public sealed class RecipeBook : ModSystem
    {
        internal static readonly List<Blueprint> Entries = new();
        internal static Blueprint For<T>() where T : ModItem => Entries.First(b => b.Type == ModContent.ItemType<T>());
        internal static int Index<T>() where T : ModItem => Entries.FindIndex(b => b.Type == ModContent.ItemType<T>());
        internal static bool Contains<T>(Player p) where T : ModItem => p.HasItem(ModContent.ItemType<T>());
        public override void Unload() => Entries.Clear();

        public override void PostSetupRecipes()
        {
            if (!Main.dedServ) return;
            var enabled = Main.recipe.Take(Recipe.numRecipes)
                .Where(recipe => recipe != null && recipe.Mod == Mod && !recipe.Disabled && recipe.requiredTile.Count == 0)
                .ToList();
            int results = enabled.Select(recipe => recipe.createItem.type).Distinct().Count();
            Console.WriteLine($"Gravebound recipes loaded: {enabled.Count} enabled, {results} distinct items");
        }

        public override void AddRecipes()
        {
            Entries.Clear();
            static Material Bars(int n) => new(ItemID.IronBar, n, true);
            static Material Stars(int n) => new(ItemID.FallenStar, n);
            static Material Stone(int n) => new(ItemID.StoneBlock, n);
            static Material Ash(int n) => new(ItemID.AshBlock, n);
            static Material Chunks(int n) => new(ModContent.ItemType<BrimstoneChunk>(), n);
            static Material Scrip(int n) => new(ModContent.ItemType<HellScrip>(), n);
            static void Add<T>(int count, params Material[] parts) where T : ModItem
            {
                int type = ModContent.ItemType<T>();
                Recipe recipe = Recipe.Create(type, count);
                foreach (Material part in parts)
                {
                    if (part.Bars) recipe.AddRecipeGroup(RecipeGroupID.IronBar, part.Amount);
                    else recipe.AddIngredient(part.Type, part.Amount);
                }
                recipe.Register();
                Entries.Add(new Blueprint(type, count, parts));
            }

            // No station gates. A fresh prisoner can craft using just the two quarry drops.
            Add<AltarTempleCompass>(1, Bars(2), Stars(1));
            Add<ReviveTempleAltarItem>(1, Stone(24), new(ItemID.Torch, 6), Stars(2));
            Add<SoulTetherBell>(1, Bars(3), new(ItemID.SilverBar, 2), Stars(1));
            Add<SoulTetherBell>(1, Bars(3), new(ItemID.TungstenBar, 2), Stars(1));
            Add<LazarusIncense>(1, new(ModContent.ItemType<SoulTetherBell>(), 1), new(ItemID.LifeCrystal, 1), Stars(3));
            Add<HellfirePentagramTome>(1, Stone(8), new(ItemID.Torch, 3), Stars(1));
            Add<AbyssalPortalTome>(1, Stone(8), Ash(3), Stars(1));
            Add<AbyssalPortalTome>(1, new(ItemID.Obsidian, 5), Stars(1));
            Add<BrimstoneChunk>(3, Ash(6), new(ItemID.Obsidian, 2));
            Add<HellScrip>(2, Chunks(4));
            Add<VaultLockpick>(1, Bars(2), new(ItemID.Chain, 1));
            Add<VaultLockpick>(1, Chunks(6), Scrip(3));
            Add<BrimstoneInfusion>(1, Chunks(2), new(ItemID.BottledWater, 1));
            Add<BrimstoneInfusion>(1, Chunks(3), Scrip(1));
            Add<AshenCleaver>(1, Chunks(8), Scrip(4));
            Add<BlackChapelAltarItem>(1, new(ItemID.Obsidian, 12), Chunks(10), Scrip(5));
            Add<PrisonRagsHood>(1, Chunks(1), Scrip(1));
            Add<PrisonRagsShirt>(1, Chunks(3), Scrip(1));
            Add<PrisonRagsPants>(1, Chunks(2), Scrip(1));
        }
    }
}
