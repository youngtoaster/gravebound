using System;
using static Gravebound.Common.Systems.SceneTiming;

static void Check(bool pass)
{
    if (!pass) throw new Exception("Unexpected cinematic timing");
}

Check(Beam < Blackout && Blackout < Transfer && Transfer < Wake && Wake < PortalEnd);
Check(Altitude(0) == 0 && Altitude(Transform) == 1 && Altitude(Land) == 0 && Land < RevivalEnd);
for (int tick = 1; tick <= RevivalEnd; tick++)
{
    float change = Altitude(tick) - Altitude(tick - 1);
    Check(Math.Abs(change) < .02f);
    Check(tick < Transform ? change >= 0 : change <= 0);
}
for (int count = 1; count <= MaxActors; count++)
{
    for (int i = 0; i < count; i++)
    {
        int grab = Grab(i, count);
        Check(Reach(grab - 30, grab) == 0 && Reach(grab, grab) == 1);
        Check(Pull(grab + 12, grab) == 0 && Pull(Blackout - 15, grab) == 1);
        for (int tick = 1; tick <= Transfer; tick++)
        {
            Check(Pull(tick, grab) <= Reach(tick, grab));
            Check(Reach(tick, grab) >= Reach(tick - 1, grab));
            Check(Pull(tick, grab) >= Pull(tick - 1, grab));
            Check(Pull(tick, grab) - Pull(tick - 1, grab) <= .02f);
        }
    }
}
Console.WriteLine("Cinematic timing passed");
