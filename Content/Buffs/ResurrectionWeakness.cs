using Terraria;
using Terraria.ModLoader;

namespace Gravebound.Content.Buffs
{
    public class ResurrectionWeakness : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.pvpBuff[Type] = false;
            Main.buffNoSave[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.statDefense -= 8;
            player.GetDamage(DamageClass.Generic) *= 0.82f;
            player.moveSpeed *= 0.88f;
        }
    }
}
