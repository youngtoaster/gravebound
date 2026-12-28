using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Common.Systems
{
    /// <summary>
    /// Halves the max health of vanilla Hellbats across all difficulties (Classic, Expert, Master).
    /// </summary>
    public class HellbatNerfGlobalNPC : GlobalNPC
    {
        public override void SetDefaults(NPC npc)
        {
            if (npc.type == NPCID.Hellbat)
            {
                npc.lifeMax = Math.Max(1, npc.lifeMax / 2);
                npc.life = npc.lifeMax;
            }
        }
    }
}
