using Gravebound.Common.Configs;
using Gravebound.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    /// <summary>
    /// Protects The Ashen Gaol prison perimeter and fixtures from breaking, placement, or explosives,
    /// while intentionally allowing Brimstone Ore inside the mining pit to be mined.
    /// </summary>
    public class GraveboundWorldProtection : GlobalTile
    {
        private static bool IsInsideProtectedPrison(int i, int j)
        {
            var cfg = ModContent.GetInstance<GraveboundConfig>();
            if (cfg != null && !cfg.ProtectPrisonZone) return false;

            var sys = GraveboundSystem.Instance;
            if (sys == null || !sys.PrisonGenerated || sys.PrisonTileBounds == Rectangle.Empty) return false;
            return sys.PrisonTileBounds.Contains(i, j);
        }

        public override bool CanKillTile(int i, int j, int type, ref bool blockDamaged)
        {
            if (IsInsideProtectedPrison(i, j))
            {
                if (type == ModContent.TileType<BrimstoneOre>())
                    return true;
                return false;
            }
            return base.CanKillTile(i, j, type, ref blockDamaged);
        }

        public override bool CanExplode(int i, int j, int type)
        {
            if (IsInsideProtectedPrison(i, j))
                return false;
            return base.CanExplode(i, j, type);
        }

        public override bool CanPlace(int i, int j, int type)
        {
            if (IsInsideProtectedPrison(i, j))
                return false;
            return base.CanPlace(i, j, type);
        }
    }

    public class GraveboundWallProtection : GlobalWall
    {
        public override bool CanExplode(int i, int j, int type)
        {
            var sys = GraveboundSystem.Instance;
            if (ModContent.GetInstance<GraveboundConfig>().ProtectPrisonZone && sys != null && sys.PrisonGenerated && sys.PrisonTileBounds.Contains(i, j))
                return false;
            return base.CanExplode(i, j, type);
        }
    }
}
