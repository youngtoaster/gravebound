using Gravebound.Common.Configs;
using Gravebound.Common.Players;
using Gravebound.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    public partial class GraveboundSystem
    {
        private bool _questActive;
        private int _questStage; // 1 compass, 2 beacon, 3 banishment, 4 missing altar
        private int _questPlayer = -1;
        private string _questName = "";
        private bool HasVault(GraveboundPlayer mp) =>
            ConfiscationVault.TryGetValue(mp.PersistentKey, out var items) && items.Count > 0;

        internal void ResetQuest()
        {
            _questActive = _reviveWaypointActive = false;
            _questStage = 0;
            _questPlayer = -1;
            _questName = "";
        }

        internal void StartObjective(int index, bool banish)
        {
            ResetQuest();
            if ((uint)index >= Main.maxPlayers) return;
            _questActive = true;
            _questStage = banish ? 3 : 1;
            _questPlayer = index;
            _questName = Main.player[index].name;
            if (!banish && RecipeBook.Contains<AltarTempleCompass>(Main.LocalPlayer)) NotifyLocalCompassOwned();
        }

        internal void Practice(int mode)
        {
            if (_questActive && _questPlayer >= 0)
            {
                Main.NewText("Finish your active spirit quest before starting practice.", Color.Gold);
                return;
            }
            ResetQuest();
            if (mode == 0) return;
            _questActive = true;
            _questName = "PRACTICE";
            _questStage = mode == 1 ? 1 : 3;
            Main.NewText("Practice tracks your inventory. No spirit, gear or ritual is created.", Color.Gold);
        }

        private void TickQuest()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            if (_questActive)
            {
                var mp = p.GetModPlayer<GraveboundPlayer>();
                if (mp.inHellPrison || mp.isGhost) { ResetQuest(); return; }
                if (_questPlayer >= 0)
                {
                    var ally = Main.player[_questPlayer];
                    if (!ally.active || ally.name != _questName || !ally.GetModPlayer<GraveboundPlayer>().isGhost)
                    { ResetQuest(); return; }
                }
                if ((_questStage == 2 || _questStage == 4) && !RecipeBook.Contains<AltarTempleCompass>(p))
                {
                    _questStage = 1;
                    _reviveWaypointActive = false;
                }
            }
            if (_reviveWaypointActive && Vector2.Distance(p.Center, _reviveWaypointPos) <= 128f)
                _reviveWaypointActive = false;
        }

        private static string Direction(Player p, Vector2 point)
        {
            Vector2 delta = (point - p.Center) / 16f;
            string x = delta.X > 0 ? "east" : "west", y = delta.Y > 0 ? "down" : "up";
            return delta.Length() < 8 ? "within reach" : $"{(int)System.Math.Abs(delta.X)} {x}, {(int)System.Math.Abs(delta.Y)} {y}";
        }

        internal (string Title, string Step, string Detail) Objective(Player p)
        {
            var mp = p.GetModPlayer<GraveboundPlayer>();
            var cfg = ModContent.GetInstance<GraveboundConfig>();
            if (mp.isGhost) return default;
            if (CurrentRitual.Active && (mp.inHellPrison == CurrentRitual.IsBlackChapel || _questActive ||
                Vector2.Distance(p.Center, CurrentRitual.WorldCenter) < cfg.RitualCircleRadius * 2))
            {
                string action = Vector2.Distance(p.Center, CurrentRitual.WorldCenter) <= cfg.RitualCircleRadius
                    ? "Hold the ritual circle" : "Return to the circle";
                return (CurrentRitual.IsBlackChapel ? "BREAK THE CHAINS" : "BRING THEM BACK", action,
                    $"{(CurrentRitual.DurationTicks - CurrentRitual.ElapsedTicks + 59) / 60}s remaining");
            }
            if (mp.inHellPrison && PrisonGenerated)
            {
                bool stored = Main.netMode == NetmodeID.SinglePlayer ? HasVault(mp) : mp.VaultWaiting;
                int coins = p.CountItem(ModContent.ItemType<HellScrip>());
                if (stored && !WardenDefeated && !RecipeBook.Contains<VaultLockpick>(p) && coins < cfg.VaultBailHellScripCost)
                    return ("BREAK THE CHAINS   /   1", "Mine the western quarry or defeat the Warden",
                        $"{coins}/{cfg.VaultBailHellScripCost} Hell-Scrip   •   /gb_recipes for a lockpick");
                if (stored)
                    return ("BREAK THE CHAINS   /   2", "Open the vault for your gear (optional)",
                        Direction(p, FloorPosition(Crown ? GaolPlan.Vault : 190, Crown ? 21 : 26)) + "   •   Then head to the chapel");
                return ("BREAK THE CHAINS   /   3", "Right-click the Black Chapel altar",
                    Direction(p, FloorPosition(Crown ? GaolPlan.Chapel : 202, Crown ? 63 : 66)) + $"   •   Hold for {cfg.RitualDurationSeconds}s");
            }
            if (!_questActive) return default;
            if (_questStage == 3)
            {
                bool hasSpell = RecipeBook.Contains<HellfirePentagramTome>(p) || RecipeBook.Contains<AbyssalPortalTome>(p);
                if (_questPlayer < 0 && hasSpell)
                    return ("BANISH   /   PRACTICE", "Spell ready", "Use Previews to end practice. No spell was spent.");
                return ("BANISH   /   " + _questName, hasSpell ? "Use the seal or portal tome" : "Craft a Pentagram Seal or Portal of Damnation",
                    hasSpell ? "Right-click the spirit to change your choice." : "Seal   " + RecipeBook.For<HellfirePentagramTome>().Progress(p));
            }
            string title = "BRING THEM BACK   /   " + _questName;
            if (_questStage == 1)
                return (title, "Craft the Altar Temple Compass by hand", RecipeBook.For<AltarTempleCompass>().Progress(p));
            if (_questStage == 4)
                return (title, "Place a Revive Temple Altar, then use the compass", RecipeBook.For<ReviveTempleAltarItem>().Progress(p));
            if (_questPlayer < 0 && Vector2.Distance(p.Center, _reviveWaypointPos) <= 128f)
                return (title, "Practice complete", "Use Previews to end practice. No tithe was paid.");
            return (title, "Revive altar   •   " + Direction(p, _reviveWaypointPos),
                $"Right-click   •   {cfg.AltarTitheSilver} silver   •   Hold for {cfg.RitualDurationSeconds}s");
        }
    }
}
