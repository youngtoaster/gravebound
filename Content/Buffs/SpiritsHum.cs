using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.Buffs
{
    public class SpiritsHum : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.debuff[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            // Minor life & mana regeneration boost while a Wandering Spirit stays close
            player.lifeRegen += 3;
            player.manaRegenBonus += 15;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(12))
            {
                Vector2 pos = player.position + new Vector2(Main.rand.NextFloat(player.width), Main.rand.NextFloat(player.height));
                Dust d = Dust.NewDustPerfect(pos, DustID.SpectreStaff, new Vector2(0f, -0.6f), 150, new Color(130, 220, 255), 0.75f);
                d.noGravity = true;
            }
        }
    }
}
