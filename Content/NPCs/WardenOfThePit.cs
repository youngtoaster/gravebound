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
    /// Mini-boss guarding the exit chamber & Black Chapel of The Ashen Gaol.
    /// Defeating it unlocks the Confiscation Vault for all imprisoned players.
    /// </summary>
    [AutoloadBossHead]
    public class WardenOfThePit : ModNPC
    {
        private int _emberTimer;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 6;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
        }

        public override void SetDefaults()
        {
            NPC.width = 58;
            NPC.height = 84;
            NPC.damage = 42;
            NPC.defense = 20;
            NPC.lifeMax = 2600;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.knockBackResist = 0.08f;
            NPC.boss = true;
            NPC.lavaImmune = true;
            NPC.noGravity = false;
            NPC.aiStyle = NPCAIStyleID.Fighter;
            AIType = NPCID.Herpling;
            Music = MusicID.Boss2;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            return GraveboundSystem.Instance?.PrisonEscapeAlerted == true;
        }

        public override bool PreAI()
        {
            if (GraveboundSystem.Instance?.PrisonEscapeAlerted != true)
            {
                // Stands silent watch over The Black Chapel, turning toward approaching prisoners
                NPC.velocity.X *= 0.8f;
                NPC.TargetClosest(faceTarget: true);
                if (NPC.HasValidTarget)
                {
                    Player p = Main.player[NPC.target];
                    if (System.Math.Abs(p.Center.X - NPC.Center.X) < 420f)
                        NPC.direction = p.Center.X >= NPC.Center.X ? 1 : -1;
                }
                NPC.spriteDirection = NPC.direction;
                return false;
            }
            return true;
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                GraveboundSystem.Instance?.ServerTriggerPrisonEscapeAlert($"{player.name} challenged the Warden of the Pit!");
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                GraveboundSystem.Instance?.ServerTriggerPrisonEscapeAlert("The Warden of the Pit was struck!");
        }

        public override void AI()
        {
            Player target = Main.player[NPC.target];
            if (!target.active || target.dead || target.GetModPlayer<GraveboundPlayer>().isGhost)
            {
                NPC.TargetClosest(faceTarget: true);
                target = Main.player[NPC.target];
            }

            // Periodic ember volley so the mini-boss fight stays lively inside the chamber
            if (Main.netMode != NetmodeID.MultiplayerClient && target.active && !target.dead)
            {
                _emberTimer++;
                if (_emberTimer >= 135)
                {
                    _emberTimer = 0;
                    Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX * NPC.direction);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 vel = dir.RotatedBy(i * 0.22f) * 6.5f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel,
                            ProjectileID.Fireball, 18, 2f, Main.myPlayer);
                    }
                }
            }
        }

        public override void FindFrame(int frameHeight)
        {
            if (System.Math.Abs(NPC.velocity.X) > 0.15f)
                NPC.direction = NPC.velocity.X >= 0f ? 1 : -1;
            NPC.spriteDirection = NPC.direction;
            NPC.frameCounter += System.Math.Abs(NPC.velocity.X) > 0.25f ? 1.45 : 0.75;
            if (NPC.frameCounter >= 8)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (Main.npcFrameCount[Type] * frameHeight);
            }
        }

        public override void OnKill()
        {
            var sys = GraveboundSystem.Instance;
            if (sys != null)
            {
                sys.WardenDefeated = true;
                sys.BroadcastSystemState();
            }

            Gravebound.BroadcastChat(
                "[Gravebound] The Warden of the Pit has fallen! The Confiscation Vault is now unlocked for all prisoners!",
                new Color(255, 212, 105));
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<HellScrip>(), 1, 10, 18));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<VaultLockpick>(), 1, 1, 2));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LazarusIncense>(), 1));
        }
    }
}
