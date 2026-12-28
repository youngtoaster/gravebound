using System;

namespace Gravebound.Common.Systems
{
    // All server transfers and local animation beats use gameplay ticks (60 per second).
    internal static class SceneTiming
    {
        internal const int MaxActors = 8;
        internal const int Blackout = 219;
        internal const int Transfer = 228;
        internal const int Wake = 267;
        internal const int PortalEnd = 408;
        internal const int Transform = 153;
        internal const int Land = 312;
        internal const int RevivalEnd = 372;
        internal const int Beam = 63;

        internal static int Grab(int actor, int count) => 84 + actor * Math.Min(8, 24 / Math.Max(1, count - 1));

        internal static float Progress(float tick, int from, int to) =>
            Math.Clamp((tick - from) / (to - from), 0f, 1f);

        internal static float Ease(float tick, int from, int to)
        {
            float t = Progress(tick, from, to);
            return t * t * (3f - 2f * t);
        }

        internal static float Reach(int tick, int grab) => Ease(tick, grab - 30, grab);
        internal static float Pull(int tick, int grab) => Ease(tick, grab + 12, grab + 96);
        internal static float Altitude(int tick) => Ease(tick, 0, 134) - Ease(tick, 180, Land);
    }
}
