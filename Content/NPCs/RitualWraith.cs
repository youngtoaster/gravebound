using Gravebound.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Gravebound.Content.NPCs
{
    /// <summary>
    /// Harassing spectral wraith spawned during Revive Temple and Black Chapel rituals
    /// to knock living players out of the chalk circle.
    /// </summary>
    public class RitualWraith : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 6;
        }

        public override void SetDefaults()
        {
            NPC.width = 24;
            NPC.height = 38;
            NPC.damage = 16;
            NPC.defense = 4;
            NPC.lifeMax = 65;
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.knockBackResist = 0.7f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.aiStyle = -1;
            NPC.value = 0f;
        }

        public override void AI()
        {
            NPC.TargetClosest(faceTarget: true);
            if (!NPC.HasValidTarget)
            {
                NPC.velocity *= .94f;
                NPC.EncourageDespawn(60);
                return;
            }
            Player target = Main.player[NPC.target];

            if (!target.active || target.dead || target.GetModPlayer<GraveboundPlayer>().isGhost)
            {
                NPC.velocity *= 0.95f;
                return;
            }

            Vector2 toPlayer = (target.Center - NPC.Center).SafeNormalize(Vector2.Zero);
            NPC.localAI[0] += .07f;
            Vector2 drift = new(-toPlayer.Y, toPlayer.X);
            NPC.velocity = Vector2.Lerp(NPC.velocity, toPlayer * 3.4f + drift * (1.35f * System.MathF.Sin(NPC.localAI[0])), .06f);
            NPC.rotation = NPC.velocity.X * .035f;
            Lighting.AddLight(NPC.Center, .04f, .20f, .27f);
            NPC.spriteDirection = NPC.velocity.X >= 0f ? 1 : -1;

            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(8))
            {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(10f, 12f),
                    DustID.SpectreStaff, Vector2.Zero, 150, new Color(110, 195, 240), 0.75f);
                d.noGravity = true;
            }
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.spriteDirection = NPC.velocity.X >= 0f ? 1 : -1;
            NPC.frameCounter++;
            if (NPC.frameCounter >= 7)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (Main.npcFrameCount[Type] * frameHeight);
            }
        }
    }
}
