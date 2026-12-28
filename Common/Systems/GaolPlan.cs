using System;

namespace Gravebound.Common.Systems
{
    // Relative tile coordinates. Kept independent of Terraria so the actual collision map
    // can be tested with starter movement before a world is changed.
    internal static class GaolPlan
    {
        internal const int Width = 220, Height = 72, Intake = 21, Exchange = 42, Depths = 63;
        internal const int Spawn = 14, Vault = 189, Market = 82, Chapel = 199, Pit = 138;
        internal const int VeinLeft = 9, VeinRight = 43, VeinBottom = 66;
        internal enum Block : byte { Air, Basalt, Iron, Brass, Platform, Ore, Chain }
        internal enum Back : byte { Dark, Stone, Cage, Ember, Red, Steel }
        internal sealed class Map
        {
            public readonly Block[,] Tiles = new Block[Width, Height];
            public readonly Back[,] Walls = new Back[Width, Height];
        }
        internal static string District(int x, int y) => y < Intake + 2
            ? x < 49 ? "THE HOLD" : x < 109 ? "WATCH GALLERY" : x < 161 ? "HALL OF SENTENCES" : "TREASURY"
            : y < Exchange + 2
                ? x < 49 ? "FOUNDRY" : x < 109 ? "CINDER EXCHANGE" : x < 161 ? "CHAIN BRIDGE" : "CHOIR LOFT"
                : x < 49 ? "BRIMSTONE QUARRY" : x < 109 ? "SMUGGLERS' WALK" : x < 166 ? "WARDEN'S PIT" : "BLACK CHAPEL";

        internal static Map Build()
        {
            var plan = new Map();
            var tile = plan.Tiles;
            var wall = plan.Walls;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++) tile[x, y] = Block.Basalt;

            // Twelve barrel-vaulted halls, three connected promenades, no doors or
            // single-use switches. Every hall leaves a level six-tile passage.
            int[] edge = { 4, 49, 109, 162, Width - 4 };
            Back[,] finishes = {
                { Back.Stone, Back.Steel, Back.Dark, Back.Red },
                { Back.Ember, Back.Red, Back.Cage, Back.Stone },
                { Back.Dark, Back.Steel, Back.Ember, Back.Dark }
            };
            for (int row = 0; row < 3; row++)
            {
                int floor = Intake * (row + 1);
                for (int bay = 0; bay < 4; bay++)
                {
                    int left = edge[bay], right = edge[bay + 1];
                    for (int x = left; x < right; x++)
                    {
                        int d = Math.Min(x - left, right - x - 1);
                        int crown = Math.Max(0, 10 - d);
                        int top = floor - 17 + crown * crown / 10;
                        tile[x, top - 1] = d % 8 == 0 ? Block.Brass : Block.Iron;
                        tile[x, floor] = (d < 3 || bay == 3) ? Block.Brass : Block.Iron;
                        for (int y = top; y < floor; y++)
                        {
                            tile[x, y] = Block.Air;
                            wall[x, y] = d < 3 ? Back.Steel : finishes[row, bay];
                            if (d >= 4 && (x - left) % 11 < 3 && y < floor - 2)
                                wall[x, y] = Back.Cage;
                        }
                        if (d >= 9 && ((x - left) % 14 == 9))
                            for (int y = top; y < top + 3 + (x % 4); y++) tile[x, y] = Block.Chain;
                    }
                }
            }
            // The brass bell belfry opens two decks into a single chamber.
            for (int x = 99; x <= 119; x++)
                for (int y = 9; y < Exchange; y++)
                {
                    int dx = Math.Abs(x - 109);
                    tile[x,y] = y == Intake ? Block.Platform : Block.Air;
                    wall[x,y] = dx is 8 or 9 ? Back.Steel : dx < 2 || y is 15 or 16 ? Back.Ember : Back.Cage;
                }

            // Stepped arena galleries and the broken outline of a crown in the chapel.
            for (int x = 118; x < 156; x++)
                if (x < 131 || x > 143) tile[x, 59] = Block.Platform;
            for (int x = 170; x < 214; x++)
            {
                int dx = Math.Abs(x - 193);
                for (int y = 46; y <= 60; y++)
                    if (dx < 15 && (dx % 7 == 0 || y == 55 || y == 56 || y == 52 - dx % 7))
                        wall[x,y] = Back.Ember;
                if (dx > 15 && dx < 19) tile[x, 54] = Block.Platform;
            }
            for (int x = 8; x <= 41; x++)
                if (x % 8 < 2)
                    for (int y = 8; y < Intake; y++) wall[x, y] = Back.Cage;
            for (int x = VeinLeft; x <= VeinRight; x++)
                for (int y = Depths; y <= VeinBottom; y++) tile[x,y] = Block.Ore;

            // The three seven-wide lifts have a landing on each deck. Drop through
            // platforms to descend, jump three blocks to climb even without accessories.
            foreach (int center in new[] { 49, 109, 162 })
                for (int x = center - 3; x <= center + 3; x++)
                    for (int y = Intake - 5; y < Depths; y++)
                    {
                        tile[x,y] = y >= Intake && y % 3 == 0 ? Block.Platform : Block.Air;
                        wall[x,y] = Math.Abs(x - center) == 3 ? Back.Ember : Back.Cage;
                    }
            return plan;
        }
    }
}
