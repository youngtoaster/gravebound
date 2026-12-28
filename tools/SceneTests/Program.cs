using System.Collections.Generic;
using static Gravebound.Common.Systems.GaolPlan;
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

// Walk a two-tile-wide, three-tile-tall player across both ledges and drop-through lifts.
var tiles = Build().Tiles;
bool Solid(int x, int y) => tiles[x,y] is Block.Basalt or Block.Brass or Block.Iron or Block.Ore;
bool Floor(int x, int y) => Solid(x,y) || tiles[x,y] == Block.Platform;
bool Room(int x, int y)
{
    if (x < 1 || x >= Width-1 || y < 4 || y >= Height) return false;
    for (int k=1; k<=3; k++)
        if (Solid(x,y-k) || Solid(x+1,y-k)) return false;
    return true;
}
var seen = new HashSet<(int x,int y)>();
var queue = new Queue<(int x,int y)>();
void Walk(int x, int y)
{
    if (Room(x,y) && Floor(x,y) && Floor(x+1,y) && seen.Add((x,y))) queue.Enqueue((x,y));
}
Walk(Spawn,Intake);
while (queue.Count>0)
{
    var (x,y) = queue.Dequeue();
    Walk(x-1,y); Walk(x+1,y);
    foreach (int step in new[]{-1,1})
    for (int d=1;d<=4;d++)
    {
        int dest = y + step*d;
        if (!Room(x,dest)) break;
        Walk(x,dest);
    }
}
foreach (var site in new[]{(Market,Exchange),(Vault-2,Intake),(Chapel-2,Depths),(Pit,Depths),(12,Depths),(30,Exchange)})
    if (!seen.Contains(site)) throw new Exception($"No starter route to {site}");
for (int x=VeinLeft; x<=VeinRight; x++)
    for (int y=Depths; y<=VeinBottom; y++) Check(tiles[x,y]==Block.Ore);
foreach (var (left,floor,n) in new[]{(Vault,Intake,2),(Chapel,Depths,3)})
for (int x=left; x<left+n; x++)
{
    Check(Solid(x,floor));
    for(int i=1;i<=n;i++) Check(tiles[x,floor-i]==Block.Air);
}
for(int x=0; x<Width; x++) Check(Solid(x,0) && Solid(x,Height-1));
for(int y=0; y<Height; y++) Check(Solid(0,y) && Solid(Width-1,y));
Console.WriteLine($"Gaol paths, vault, chapel, ore and perimeter passed ({seen.Count} standing positions)");
