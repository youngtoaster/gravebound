using System;
using Terraria;

namespace Gravebound.Content.NPCs
{
    internal static class GaolAnimation
    {
        // Frames 0–1 are idle poses, 2–5 are a complete stride. Advance with
        // distance travelled so stationary guards never march in place.
        internal static void Walk(NPC npc, int frameHeight)
        {
            float speed = Math.Abs(npc.velocity.X);
            if (speed > .15f) npc.direction = Math.Sign(npc.velocity.X);
            npc.spriteDirection = npc.direction;
            int frame = npc.frame.Y / Math.Max(1, frameHeight);
            if (!npc.noGravity && Math.Abs(npc.velocity.Y) > .25f)
            {
                npc.frame.Y = 3 * frameHeight;
                npc.frameCounter = 0;
                return;
            }
            bool walking = speed > .15f;
            int first = walking ? 2 : 0;
            int count = walking ? 4 : 2;
            if (frame < first || frame >= first + count)
            {
                frame = first;
                npc.frameCounter = 0;
            }
            npc.frameCounter += walking ? Math.Clamp(speed, .6f, 4f) : 1;
            int period = walking ? 10 : 22;
            if (npc.frameCounter >= period)
            {
                npc.frameCounter %= period;
                frame = first + (frame - first + 1) % count;
            }
            npc.frame.Y = frame * frameHeight;
        }
    }
}
