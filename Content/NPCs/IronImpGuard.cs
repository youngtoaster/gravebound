using System;
using Gravebound.Common.Players;
using Gravebound.Common.Systems;
using Gravebound.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.NPCs
{
    /// <summary>
    /// Patrolling iron guard inside The Ashen Gaol.
    /// Remains completely passive until players attempt to escape or attack first!
    /// </summary>
    public class IronImpGuard : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 6;
        }

        public override void SetDefaults()
        {
            NPC.width = 28;
            NPC.height = 44;
            NPC.damage = 28;
            NPC.defense = 14;
            NPC.lifeMax = 220;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.value = 0f;
            NPC.knockBackResist = 0.35f;
            NPC.aiStyle = NPCAIStyleID.Fighter;
            AIType = NPCID.ArmoredSkeleton;
            NPC.lavaImmune = true;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            return GraveboundSystem.Instance?.PrisonEscapeAlerted == true;
        }

        public override bool PreAI()
        {
            if (GraveboundSystem.Instance?.PrisonEscapeAlerted != true)
            {
                // Calm patrol turning to watch nearby prisoners without attacking
                NPC.velocity.X *= 0.85f;
                NPC.TargetClosest(faceTarget: true);
                if (NPC.HasValidTarget)
                {
                    Player p = Main.player[NPC.target];
                    if (Math.Abs(p.Center.X - NPC.Center.X) < 280f)
                        NPC.direction = p.Center.X >= NPC.Center.X ? 1 : -1;
                }
                NPC.spriteDirection = NPC.direction;
                return false;
            }
            return true;
        }

        public override void AI()
        {
            // Ignore ghosts completely when alerted
            Player target = Main.player[NPC.target];
            if (!target.active || target.GetModPlayer<GraveboundPlayer>().isGhost)
            {
                NPC.TargetClosest(faceTarget: true);
            }
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                GraveboundSystem.Instance?.ServerTriggerPrisonEscapeAlert($"{player.name} attacked an Iron Imp Guard!");
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                GraveboundSystem.Instance?.ServerTriggerPrisonEscapeAlert("A guard was struck by a projectile!");
        }

        public override void FindFrame(int frameHeight)
        {
            if (Math.Abs(NPC.velocity.X) > 0.15f)
                NPC.direction = NPC.velocity.X >= 0f ? 1 : -1;
            NPC.spriteDirection = NPC.direction;
            NPC.frameCounter += Math.Abs(NPC.velocity.X) > 0.2f ? 1.5 : 0.65;
            if (NPC.frameCounter >= 8)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (Main.npcFrameCount[Type] * frameHeight);
            }
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<HellScrip>(), 1, 2, 4));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<VaultLockpick>(), 6));
        }
    }
}
