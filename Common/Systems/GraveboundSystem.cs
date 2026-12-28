using System;
using System.Collections.Generic;
using System.Linq;
using Gravebound.Common.Configs;
using Gravebound.Common.Players;
using Gravebound.Content.Buffs;
using Gravebound.Content.Items;
using Gravebound.Content.NPCs;
using Gravebound.Content.Tiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Gravebound.Common.Systems
{
    public class ConfiscatedItemEntry
    {
        public byte SlotType; // 0 = inventory, 1 = armor, 2 = dye, 3 = misc equipment, 4 = misc dye
        public short SlotIndex;
        public Item Item;
    }

    public class GhostLanternMarker
    {
        public Vector2 Position;
        public int OwnerWhoAmI;
        public int TimeLeft;
    }

    public class ActiveRitualState
    {
        public bool Active;
        public int TileX;
        public int TileY;
        public int ElapsedTicks;
        public int DurationTicks;
        public bool IsBlackChapel;
        public int SpawnTimer;
        public int EmptyCircleTicks;

        public Vector2 WorldCenter => new((TileX + 1.5f) * 16f, (TileY + 1.5f) * 16f);
    }

    public partial class GraveboundSystem : ModSystem
    {
        public static GraveboundSystem Instance { get; private set; }

        // Server-authoritative ghost grouping state
        public int LastGhostPlayerWhoAmI = -1;
        public Vector2 LastGhostPosition = Vector2.Zero;

        // Ashen Gaol (Hell Prison) state
        public const int CurrentPrisonLayoutVersion = 5;
        public int PrisonLayoutVersion;
        public Rectangle PrisonTileBounds = Rectangle.Empty;
        public bool PrisonGenerated;
        public bool ServerWipeActive;
        public bool WardenDefeated;
        public bool PrisonEscapeAlerted;
        public Point BlackChapelTilePos = Point.Zero;
        public Point VaultChestTilePos = Point.Zero;

        // World-generated distant Revival Temple state (a true journey from spawn!)
        public bool RevivalTempleGenerated;
        public Rectangle RevivalTempleBounds = Rectangle.Empty;
        public Point RevivalTempleAltarPos = Point.Zero;

        // Persistent player gear confiscation vault (keyed by GraveboundPlayer.PersistentKey)
        public readonly Dictionary<string, List<ConfiscatedItemEntry>> ConfiscationVault = new();

        // Active ritual & lanterns
        public readonly ActiveRitualState CurrentRitual = new();
        public readonly List<GhostLanternMarker> Lanterns = new();

        // Client visual effects
        private float _wipeFlashAlpha;
        private int _wipeShakeTicks;
        private readonly bool[] _wasPlayerActive = new bool[Main.maxPlayers];
        private int _brimstoneRegenTimer;

        // Pending delayed prison transfer so players are dragged as ghosts during the portal cutscene
        // and actually wake up inside The Ashen Gaol right as their eyelids open (3.8s mark).
        private readonly int[] _transferTicks = new int[Main.maxPlayers];
        private readonly string[] _transferKeys = new string[Main.maxPlayers];
        private readonly HashSet<string> _prisoners = new();
        private ReLogic.Content.Asset<Texture2D> _lantern;

        public bool HasPrisoners => _prisoners.Count > 0;
        public bool IsPrisoner(string key) => _prisoners.Contains(key);

        internal void ForgetPendingTransfer(int index)
        {
            if ((uint)index >= _transferTicks.Length) return;
            _transferTicks[index] = 0;
            _transferKeys[index] = null;
        }

        private bool InTransit(int index) => _transferTicks[index] > 0;

        private bool HasPendingTransfer() => Array.Exists(_transferTicks, ticks => ticks > 0);

        internal void RegisterCharacter(int index, string key)
        {
            Player player = Main.player[index];
            var mp = player.GetModPlayer<GraveboundPlayer>();
            if (!mp.KeyRegistered)
            {
                if (!Guid.TryParseExact(key, "N", out _)) return;
                mp.PersistentKey = key;
                mp.KeyRegistered = true;
                mp.inHellPrison = PrisonGenerated && IsPrisoner(key);
                if (mp.inHellPrison)
                {
                    mp.isGhost = false;
                    mp.anchorWhoAmI = -1;
                    BroadcastPlayerState(index);
                    BroadcastTeleport(index, GetPrisonSpawnWorldPos());
                }
                else if (ConfiscationVault.ContainsKey(key))
                {
                    // This character was offline when the party completed the chapel.
                    TryServerRestoreVaultForPlayer(index, silentIfEmpty: true);
                }
            }
            SendFullSnapshotToClient(index);
        }

        // Client-side closest revival waypoint set when clicking "Save Them"
        private bool _reviveWaypointActive;
        private Vector2 _reviveWaypointPos = Vector2.Zero;
        private string _reviveWaypointLabel = string.Empty;

        // Client-side ambient district banner fade inside The Ashen Gaol
        private string _lastDistrictName = string.Empty;
        private float _districtBannerTimer;

        public override void Load()
        {
            Instance = this;
            if (!Main.dedServ)
                _lantern = ModContent.Request<Texture2D>("Gravebound/Assets/GhostLantern");
        }

        public override void Unload()
        {
            _lantern = null;
            Instance = null;
        }

        public override void PostWorldLoad()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                EnsureRevivalTempleBuilt(forceRebuild: false);
                if (_prisoners.Count > 0 && PrisonGenerated && PrisonTileBounds != Rectangle.Empty)
                    EnsurePrisonResidents();
            }
        }

        /// <summary>
        /// Generates a random, distant Gothic Revival Temple far from spawn (35%-78% toward the world edge)
        /// so reaching it feels like a genuine adventure guided by the Altar Temple Compass!
        /// </summary>
        public void EnsureRevivalTempleBuilt(bool forceRebuild)
        {
            if (!forceRebuild && RevivalTempleGenerated && RevivalTempleBounds != Rectangle.Empty)
                return;

            int tw = 34;
            int th = 18;
            int spawnX = Main.spawnTileX;

            // Choose far West or far East (minimum ~35% of the way to the ocean, never next to spawn!)
            bool goEast = Main.rand.NextBool();
            int halfW = Math.Max(300, (Main.maxTilesX / 2) - 240);
            int minDist = (int)(halfW * 0.42f);
            int maxDist = (int)(halfW * 0.85f);
            int dist = Main.rand.Next(Math.Min(minDist, maxDist), Math.Max(minDist + 1, maxDist));
            int centerX = goEast ? spawnX + dist : spawnX - dist;
            centerX = Math.Clamp(centerX, 180, Main.maxTilesX - 180);

            int startX = centerX - tw / 2;

            // Scan downward from sky to locate true solid natural terrain surface
            int groundY = Math.Clamp(Main.spawnTileY, 120, (int)Main.worldSurface + 60);
            for (int y = 70; y < Main.maxTilesY - 260; y++)
            {
                Tile t = Framing.GetTileSafely(centerX, y);
                if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType] &&
                    t.TileType != TileID.Cloud && t.TileType != TileID.RainCloud && t.TileType != TileID.Sunplate)
                {
                    groundY = y;
                    break;
                }
            }

            int startY = groundY - th + 3;
            if (startY < 50) startY = 50;

            if (OccupiedSite(new Rectangle(startX - 1, startY, tw + 2, th + 16)))
            {
                Gravebound.BroadcastChat("[Gravebound] The temple site contains stored objects. Use another site or craft a Revive Temple Altar.", Color.Orange);
                return;
            }
            RevivalTempleBounds = new Rectangle(startX, startY, tw, th);

            // Clear old shape data too, so sloped terrain cannot prevent altar placement.
            for (int x = startX; x < startX + tw; x++)
            {
                for (int y = startY; y < startY + th; y++)
                {
                    Tile t = Framing.GetTileSafely(x, y);
                    t.ClearEverything();
                    t.WallType = WallID.GrayBrick;
                }
                // Ground foundation down to natural floor (up to 18 tiles deep)
                for (int fy = startY + th - 2; fy < startY + th + 16; fy++)
                {
                    Tile ft = Framing.GetTileSafely(x, fy);
                    if (fy > startY + th && ft.HasTile && Main.tileSolid[ft.TileType]) break;
                    ft.HasTile = true;
                    ft.TileType = TileID.GrayBrick;
                }
            }

            // Solid base floor & obsidian trim + central gold altar dais
            for (int x = startX; x < startX + tw; x++)
            {
                Tile fl = Framing.GetTileSafely(x, startY + th - 3);
                fl.HasTile = true;
                fl.TileType = (x >= startX + 12 && x <= startX + 21) ? TileID.GoldBrick : TileID.ObsidianBrick;
            }
            // Elevated altar dais step
            for (int x = startX + 13; x <= startX + 20; x++)
            {
                Tile dais = Framing.GetTileSafely(x, startY + th - 4);
                dais.HasTile = true;
                dais.TileType = TileID.ObsidianBrick;
            }

            // Vaulted Gothic stone & iron roof with peaked spire arch
            for (int x = startX - 1; x <= startX + tw; x++)
            {
                int distFromMid = Math.Abs(x - centerX);
                int roofY = startY + Math.Min(4, distFromMid / 4);
                for (int ry = roofY; ry <= startY + 2; ry++)
                {
                    if (ry < startY) continue;
                    Tile rt = Framing.GetTileSafely(x, ry);
                    rt.HasTile = true;
                    rt.TileType = (ry == roofY) ? TileID.ObsidianBrick : TileID.GrayBrick;
                }
            }

            // Side walls with tall 7-tile arched entry doorways on BOTH left and right!
            for (int y = startY + 2; y < startY + th - 10; y++)
            {
                Tile lw = Framing.GetTileSafely(startX, y);
                lw.HasTile = true; lw.TileType = TileID.ObsidianBrick;
                Tile rw = Framing.GetTileSafely(startX + tw - 1, y);
                rw.HasTile = true; rw.TileType = TileID.ObsidianBrick;
            }

            // Extend the roof to both entrance columns, including the outer slopes.
            for (int x = startX; x < startX + tw; x++)
            {
                int rx = Math.Min(4, Math.Abs(x - centerX) / 4);
                if (rx < 3) continue;
                Tile slope = Main.tile[x, startY + rx];
                slope.HasTile = true;
                slope.TileType = TileID.ObsidianBrick;
            }

            // Tall stained-iron lancet sanctuary windows inside rear wall
            for (int y = startY + 4; y < startY + th - 5; y++)
            {
                Framing.GetTileSafely(startX + 6, y).WallType = WallID.IronFence;
                Framing.GetTileSafely(startX + 7, y).WallType = WallID.IronFence;
                Framing.GetTileSafely(startX + tw - 7, y).WallType = WallID.IronFence;
                Framing.GetTileSafely(startX + tw - 8, y).WallType = WallID.IronFence;
                Framing.GetTileSafely(centerX, y).WallType = WallID.IronFence;
                Framing.GetTileSafely(centerX + 1, y).WallType = WallID.IronFence;
            }

            // Flanking ceiling chains, statues, candelabras & glowing cyan soul torches
            for (int cy = startY + 3; cy < startY + 8; cy++)
            {
                Tile c1 = Framing.GetTileSafely(startX + 10, cy); c1.HasTile = true; c1.TileType = TileID.Chain;
                Tile c2 = Framing.GetTileSafely(startX + tw - 11, cy); c2.HasTile = true; c2.TileType = TileID.Chain;
            }
            WorldGen.PlaceObject(startX + 9, startY + th - 4, TileID.Statues, mute: true, style: 2);
            WorldGen.PlaceObject(startX + tw - 10, startY + th - 4, TileID.Statues, mute: true, style: 2);
            WorldGen.PlaceObject(startX + 4, startY + th - 4, TileID.Candelabras, mute: true);
            WorldGen.PlaceObject(startX + tw - 5, startY + th - 4, TileID.Candelabras, mute: true);

            // Bright blue/cyan sanctuary torches marking the temple from afar!
            WorldGen.PlaceTile(startX + 2, startY + th - 8, TileID.Torches, mute: true, forced: true, style: 1);
            WorldGen.PlaceTile(startX + tw - 3, startY + th - 8, TileID.Torches, mute: true, forced: true, style: 1);
            WorldGen.PlaceTile(startX + 11, startY + 2, TileID.Torches, mute: true, forced: true, style: 1);
            WorldGen.PlaceTile(startX + tw - 12, startY + 2, TileID.Torches, mute: true, forced: true, style: 1);

            // Place the animated Revive Temple Altar (3x3) right on top of the central elevated dais!
            int ay = startY + th - 7;
            RevivalTempleAltarPos = new Point(centerX, ay + 1);
            for (int dx = 0; dx < 3; dx++)
                for (int dy = 0; dy < 3; dy++)
                {
                    Tile tile = Main.tile[centerX - 1 + dx, ay + dy];
                    tile.HasTile = true;
                    tile.TileType = (ushort)ModContent.TileType<ReviveTempleAltar>();
                    tile.TileFrameX = (short)(18 * dx);
                    tile.TileFrameY = (short)(18 * dy);
                }

            RevivalTempleGenerated = true;
            for (int x = startX; x < startX + tw; ++x)
                for (int y = startY; y < startY + th + 16; ++y)
                    if (Main.tile[x, y].HasTile && !Main.tileFrameImportant[Main.tile[x, y].TileType])
                        WorldGen.TileFrame(x, y);

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, startX - 2, startY - 2, tw + 4, th + 18);

            string dir = goEast ? "EAST" : "WEST";
            int blocks = Math.Abs(centerX - spawnX);
            Gravebound.BroadcastChat(
                $"[Gravebound] An ancient Revival Temple stands far to the {dir} (~{blocks} blocks away). Use the Altar Temple Compass to find it!",
                new Color(130, 215, 255));
        }

        public override void ClearWorld()
        {
            LastGhostPlayerWhoAmI = -1;
            LastGhostPosition = Vector2.Zero;
            PrisonLayoutVersion = 0;
            PrisonTileBounds = Rectangle.Empty;
            PrisonGenerated = false;
            ServerWipeActive = false;
            WardenDefeated = false;
            PrisonEscapeAlerted = false;
            BlackChapelTilePos = Point.Zero;
            VaultChestTilePos = Point.Zero;
            RevivalTempleGenerated = false;
            RevivalTempleBounds = Rectangle.Empty;
            RevivalTempleAltarPos = Point.Zero;
            ConfiscationVault.Clear();
            CurrentRitual.Active = false;
            Lanterns.Clear();
            _reviveWaypointActive = false;
            _reviveWaypointLabel = string.Empty;
            ResetQuest();
            _lastDistrictName = string.Empty;
            _districtBannerTimer = 0f;
            _wipeFlashAlpha = 0;
            _wipeShakeTicks = _brimstoneRegenTimer = 0;
            _prisoners.Clear();
            Array.Clear(_transferTicks);
            Array.Clear(_transferKeys);
            Array.Clear(_wasPlayerActive);
        }

        #region World Persistence (ConfiscationVault + Prison Bounds)

        public override void SaveWorldData(TagCompound tag)
        {
            tag["prisonLayoutVersion"] = PrisonLayoutVersion;
            tag["prisonGenerated"] = PrisonGenerated;
            tag["prisonX"] = PrisonTileBounds.X;
            tag["prisonY"] = PrisonTileBounds.Y;
            tag["prisonW"] = PrisonTileBounds.Width;
            tag["prisonH"] = PrisonTileBounds.Height;
            tag["serverWipeActive"] = ServerWipeActive;
            tag["wardenDefeated"] = WardenDefeated;
            tag["prisonEscapeAlerted"] = PrisonEscapeAlerted;
            tag["chapelX"] = BlackChapelTilePos.X;
            tag["chapelY"] = BlackChapelTilePos.Y;
            tag["vaultX"] = VaultChestTilePos.X;
            tag["vaultY"] = VaultChestTilePos.Y;
            tag["templeGen"] = RevivalTempleGenerated;
            tag["templeX"] = RevivalTempleBounds.X;
            tag["templeY"] = RevivalTempleBounds.Y;
            tag["templeW"] = RevivalTempleBounds.Width;
            tag["templeH"] = RevivalTempleBounds.Height;
            tag["templeAltarX"] = RevivalTempleAltarPos.X;
            tag["templeAltarY"] = RevivalTempleAltarPos.Y;

            var vaultList = new List<TagCompound>();
            foreach (var kvp in ConfiscationVault)
            {
                var entryList = new List<TagCompound>();
                foreach (var itemEntry in kvp.Value)
                {
                    if (itemEntry.Item == null || itemEntry.Item.IsAir) continue;
                    entryList.Add(new TagCompound
                    {
                        ["st"] = itemEntry.SlotType,
                        ["si"] = itemEntry.SlotIndex,
                        ["item"] = ItemIO.Save(itemEntry.Item)
                    });
                }

                vaultList.Add(new TagCompound
                {
                    ["key"] = kvp.Key,
                    ["entries"] = entryList
                });
            }
            tag["vault"] = vaultList;
            tag["prisoners"] = new List<string>(_prisoners);
        }

        public override void LoadWorldData(TagCompound tag)
        {
            PrisonLayoutVersion = tag.ContainsKey("prisonLayoutVersion") ? tag.GetInt("prisonLayoutVersion") : 0;
            PrisonGenerated = tag.GetBool("prisonGenerated");
            if (PrisonGenerated)
            {
                PrisonTileBounds = new Rectangle(
                    tag.GetInt("prisonX"),
                    tag.GetInt("prisonY"),
                    tag.GetInt("prisonW"),
                    tag.GetInt("prisonH"));
            }
            ServerWipeActive = tag.GetBool("serverWipeActive");
            WardenDefeated = tag.GetBool("wardenDefeated");
            PrisonEscapeAlerted = tag.GetBool("prisonEscapeAlerted");
            BlackChapelTilePos = new Point(tag.GetInt("chapelX"), tag.GetInt("chapelY"));
            VaultChestTilePos = new Point(tag.GetInt("vaultX"), tag.GetInt("vaultY"));
            RevivalTempleGenerated = tag.GetBool("templeGen");
            if (RevivalTempleGenerated)
            {
                RevivalTempleBounds = new Rectangle(tag.GetInt("templeX"), tag.GetInt("templeY"), tag.GetInt("templeW"), tag.GetInt("templeH"));
                RevivalTempleAltarPos = new Point(tag.GetInt("templeAltarX"), tag.GetInt("templeAltarY"));
            }

            ConfiscationVault.Clear();
            if (tag.ContainsKey("vault"))
            {
                var vaultList = tag.GetList<TagCompound>("vault");
                foreach (var vt in vaultList)
                {
                    string key = vt.GetString("key");
                    var entries = new List<ConfiscatedItemEntry>();
                    foreach (var et in vt.GetList<TagCompound>("entries"))
                    {
                        Item loaded = ItemIO.Load(et.GetCompound("item"));
                        if (!loaded.IsAir)
                        {
                            entries.Add(new ConfiscatedItemEntry
                            {
                                SlotType = et.GetByte("st"),
                                SlotIndex = et.GetShort("si"),
                                Item = loaded
                            });
                        }
                    }
                    ConfiscationVault[key] = entries;
                }
            }
            _prisoners.Clear();
            if (tag.ContainsKey("prisoners"))
                _prisoners.UnionWith(tag.GetList<string>("prisoners"));
            else if (PrisonGenerated)
                _prisoners.UnionWith(ConfiscationVault.Keys); // migrate pre-3.3 saves
        }

        #endregion

        #region Dynamic Player Counts (NO Teams/Parties)

        public static int GetActiveConnectedPlayerCount()
        {
            int count = 0;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (Main.player[i].active)
                    count++;
            }
            return count;
        }

        public static int GetLivingPlayerCount(int excludeWhoAmI = -1)
        {
            int count = 0;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (i == excludeWhoAmI) continue;
                Player p = Main.player[i];
                if (p.active && !p.dead && !p.GetModPlayer<GraveboundPlayer>().isGhost)
                    count++;
            }
            return count;
        }

        public static List<Player> GetLivingPlayers(int excludeWhoAmI = -1)
        {
            var list = new List<Player>();
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (i == excludeWhoAmI) continue;
                Player p = Main.player[i];
                if (p.active && !p.dead && !p.GetModPlayer<GraveboundPlayer>().isGhost)
                    list.Add(p);
            }
            return list;
        }

        public static List<Player> GetGhostPlayers()
        {
            var list = new List<Player>();
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p.active && p.GetModPlayer<GraveboundPlayer>().isGhost)
                    list.Add(p);
            }
            return list;
        }

        public static Player FindClosestLivingPlayer(Vector2 origin, int excludeWhoAmI = -1)
        {
            Player closest = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (i == excludeWhoAmI) continue;
                Player p = Main.player[i];
                if (!p.active || p.dead || p.GetModPlayer<GraveboundPlayer>().isGhost) continue;
                float distSq = Vector2.DistanceSquared(origin, p.Center);
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    closest = p;
                }
            }
            return closest;
        }

        #endregion

        #region Server Tick (Disconnect Handling, Rituals, Lanterns, Brimstone Regen)

        public override void PostUpdateEverything()
        {
            // Client VFX decay + auto-clear revive waypoint on arrival or when no ghosts remain
            if (Main.netMode != NetmodeID.Server)
            {
                if (_wipeFlashAlpha > 0f)
                    _wipeFlashAlpha = Math.Max(0f, _wipeFlashAlpha - 0.015f);
                if (_wipeShakeTicks > 0)
                    _wipeShakeTicks--;

                TickQuest();

                // Living Hell Citadel atmosphere: drifting embers & ash motes + district transition banner
                if (PrisonGenerated && PrisonTileBounds != Rectangle.Empty && Main.LocalPlayer != null && Main.LocalPlayer.active)
                {
                    int ptx = (int)(Main.LocalPlayer.Center.X / 16f);
                    int pty = (int)(Main.LocalPlayer.Center.Y / 16f);
                    if (PrisonTileBounds.Contains(ptx, pty))
                    {
                        string distName = GetPrisonDistrictName(ptx - PrisonTileBounds.X, pty - PrisonTileBounds.Y);
                        if (distName != _lastDistrictName)
                        {
                            _lastDistrictName = distName;
                            _districtBannerTimer = 3.2f;
                        }
                        if (_districtBannerTimer > 0f)
                            _districtBannerTimer = Math.Max(0f, _districtBannerTimer - 1f / 60f);

                        if (Main.rand.NextBool(3))
                        {
                            Vector2 sparkPos = Main.LocalPlayer.Center + Main.rand.NextVector2Circular(460f, 260f);
                            int dType = Main.rand.NextBool(3) ? DustID.Torch : DustID.Ash;
                            Dust d = Dust.NewDustPerfect(sparkPos, dType,
                                new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), dType == DustID.Torch ? Main.rand.NextFloat(-1.6f, -0.5f) : Main.rand.NextFloat(0.4f, 1.1f)),
                                130, dType == DustID.Torch ? new Color(255, 130, 48) : new Color(92, 82, 88), Main.rand.NextFloat(0.7f, 1.25f));
                            d.noGravity = true;
                        }
                    }
                    else
                    {
                        _lastDistrictName = string.Empty;
                        _districtBannerTimer = 0f;
                    }
                }
            }

            // Update Ghost Lantern timers
            for (int i = Lanterns.Count - 1; i >= 0; i--)
            {
                Lanterns[i].TimeLeft--;
                Lighting.AddLight(Lanterns[i].Position, 0.42f, 0.85f, 1.0f);
                if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(6))
                {
                    Dust d = Dust.NewDustPerfect(Lanterns[i].Position + Main.rand.NextVector2Circular(8f, 8f),
                        DustID.SpectreStaff, new Vector2(0f, -0.8f), 120, new Color(140, 225, 255), 0.9f);
                    d.noGravity = true;
                }
                if (Lanterns[i].TimeLeft <= 0)
                    Lanterns.RemoveAt(i);
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                if (CurrentRitual.Active && CurrentRitual.ElapsedTicks < CurrentRitual.DurationTicks - 1)
                    CurrentRitual.ElapsedTicks++;
                return;
            }

            // Detect joins / disconnects
            bool topologyChanged = false;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                bool activeNow = Main.player[i].active;
                if (activeNow != _wasPlayerActive[i])
                {
                    if (!activeNow) ForgetPendingTransfer(i);
                    _wasPlayerActive[i] = activeNow;
                    topologyChanged = true;

                    if (activeNow && ServerWipeActive && Main.netMode == NetmodeID.Server)
                    {
                        var mp = Main.player[i].GetModPlayer<GraveboundPlayer>();
                        if (!mp.inHellPrison)
                        {
                            Gravebound.SendChatToPlayer(i,
                                "[Gravebound] The rest of the server is imprisoned in The Ashen Gaol! You are safe at spawn — type /gb_joinprison to descend and aid them.",
                                new Color(255, 165, 85));
                        }
                    }
                }
            }

            if (topologyChanged && Main.netMode == NetmodeID.Server)
            {
                if (ServerWipeActive && !HasPrisoners && !HasPendingTransfer())
                {
                    ServerWipeActive = false;
                    BroadcastSystemState();
                }
                ServerValidateGhostAnchorsAndEdgeCases();
            }

            // Track latest ghost position while haunting
            if (LastGhostPlayerWhoAmI >= 0 && LastGhostPlayerWhoAmI < Main.maxPlayers)
            {
                Player lg = Main.player[LastGhostPlayerWhoAmI];
                if (lg.active && lg.GetModPlayer<GraveboundPlayer>().isGhost)
                {
                    LastGhostPosition = lg.Center;
                }
            }

            // Tick active Revive Temple / Black Chapel ritual
            if (CurrentRitual.Active)
            {
                ServerTickRitual();
            }

            // Periodically replenish mined Brimstone Ore inside The Ashen Gaol so players can never run out
            if (PrisonGenerated && _prisoners.Count > 0)
            {
                _brimstoneRegenTimer++;
                if (_brimstoneRegenTimer >= 60 * 35)
                {
                    _brimstoneRegenTimer = 0;
                    ReplenishBrimstoneVeins();
                }
            }

            // Independent transfers cannot overwrite one another or follow a recycled player slot.
            for (int i = 0; i < _transferTicks.Length; i++)
            {
                if (!InTransit(i)) continue;
                Player player = Main.player[i];
                var spirit = player.GetModPlayer<GraveboundPlayer>();
                if (!player.active || !spirit.isGhost || spirit.PersistentKey != _transferKeys[i])
                {
                    ForgetPendingTransfer(i);
                    continue;
                }
                if (--_transferTicks[i] != 0) continue;
                ForgetPendingTransfer(i);
                ServerSendSinglePlayerToPrison(i, notify: false);
                BroadcastSystemState();
            }

            // Detect prisoners sneaking into the restricted Black Chapel Sanctum (far-east cathedral)
            if (PrisonGenerated && !PrisonEscapeAlerted && PrisonTileBounds != Rectangle.Empty)
            {
                int restrictX = PrisonTileBounds.X + (Crown ? 166 : 178);
                int restrictY = PrisonTileBounds.Y + (Crown ? 45 : 42);
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (!p.active || p.dead) continue;
                    var mp = p.GetModPlayer<GraveboundPlayer>();
                    if (!mp.inHellPrison || mp.isGhost) continue;

                    int tx = (int)(p.Center.X / 16f);
                    int ty = (int)(p.Center.Y / 16f);
                    if (tx >= restrictX && ty >= restrictY && PrisonTileBounds.Contains(tx, ty))
                    {
                        ServerTriggerPrisonEscapeAlert($"{p.name} breached The Black Chapel Cathedral!");
                        break;
                    }
                }
            }
        }

        private void ServerValidateGhostAnchorsAndEdgeCases()
        {
            int activeCount = GetActiveConnectedPlayerCount();
            if (activeCount == 0)
            {
                LastGhostPlayerWhoAmI = -1;
                return;
            }

            // Solo fallback: if everyone else disconnected and only 1 player remains online, clear ghost mode
            if (activeCount == 1)
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (!p.active) continue;
                    var mp = p.GetModPlayer<GraveboundPlayer>();
                    if (mp.isGhost && !InTransit(i))
                    {
                        mp.isGhost = false;
                        mp.anchorWhoAmI = -1;
                        BroadcastPlayerState(i);
                        Gravebound.SendChatToPlayer(i,
                            "[Gravebound] You are the sole survivor online — your physical form returns.",
                            new Color(145, 225, 255));
                    }
                }
                LastGhostPlayerWhoAmI = -1;
                BroadcastSystemState();
                return;
            }

            // Check if any living player remains
            int livingCount = GetLivingPlayerCount();
            if (livingCount == 0)
            {
                if (GetGhostPlayers().Exists(p => !InTransit(p.whoAmI))) ServerTriggerTotalWipe();
                return;
            }

            // Reassign any ghost whose anchor disconnected or became a ghost
            bool changed = false;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active) continue;
                var mp = p.GetModPlayer<GraveboundPlayer>();
                if (!mp.isGhost || InTransit(i)) continue;

                bool anchorValid = mp.anchorWhoAmI >= 0
                    && mp.anchorWhoAmI < Main.maxPlayers
                    && Main.player[mp.anchorWhoAmI].active
                    && !Main.player[mp.anchorWhoAmI].dead
                    && !Main.player[mp.anchorWhoAmI].GetModPlayer<GraveboundPlayer>().isGhost;

                if (!anchorValid)
                {
                    Player next = FindClosestLivingPlayer(p.Center, i);
                    mp.anchorWhoAmI = next?.whoAmI ?? -1;
                    BroadcastPlayerState(i);
                    if (next != null)
                        SendAnchorDecisionPopup(next.whoAmI, i, p.name);
                    changed = true;
                }
            }

            if (changed) BroadcastSystemState();
        }

        #endregion

        #region Server-Authoritative Death, Ghost Grouping & Anchor Swap

        public void ServerHandlePlayerDeath(int whoAmI, Vector2 deathPos)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;

            int activeCount = GetActiveConnectedPlayerCount();

            // Solo online: tell client to execute normal vanilla death & respawn
            if (activeCount <= 1)
            {
                ModPacket force = Mod.GetPacket();
                force.Write((byte)PacketType.ForceVanillaDeath);
                force.Write((byte)whoAmI);
                force.Send(whoAmI);
                return;
            }

            Player dying = Main.player[whoAmI];
            deathPos = dying.Center;
            var mp = dying.GetModPlayer<GraveboundPlayer>();
            if (mp.isGhost) return;

            // Prisoners dying inside The Ashen Gaol never become ghosts — let them respawn straight back inside!
            if (mp.inHellPrison)
            {
                ModPacket force = Mod.GetPacket();
                force.Write((byte)PacketType.ForceVanillaDeath);
                force.Write((byte)whoAmI);
                force.Send(whoAmI);
                return;
            }

            int remainingLiving = GetLivingPlayerCount(excludeWhoAmI: whoAmI);

            // TOTAL SERVER WIPE: last living player just fell!
            if (remainingLiving == 0)
            {
                ServerTriggerTotalWipe();
                return;
            }

            bool isFirstGhost = GetGhostPlayers().Count == 0;
            Player closestLiving = FindClosestLivingPlayer(deathPos, excludeWhoAmI: whoAmI);

            Vector2 spawnGhostPos;
            if (isFirstGhost)
            {
                spawnGhostPos = deathPos;
            }
            else
            {
                // Subsequent fallen players immediately teleport to the last ghost's position to group up
                spawnGhostPos = LastGhostPosition != Vector2.Zero ? LastGhostPosition : deathPos;
            }

            mp.isGhost = true;
            mp.anchorWhoAmI = closestLiving?.whoAmI ?? -1;

            LastGhostPlayerWhoAmI = whoAmI;
            LastGhostPosition = spawnGhostPos;

            BroadcastPlayerState(whoAmI);
            BroadcastSystemState();

            if (!isFirstGhost)
            {
                BroadcastTeleport(whoAmI, spawnGhostPos);
            }

            string anchorName = closestLiving?.name ?? "nobody";
            Gravebound.BroadcastChat(
                $"[Gravebound] {dying.name} fell and wanders as a Spirit, tethered to {anchorName}.",
                new Color(130, 198, 240));

            ServerValidateGhostAnchorsAndEdgeCases();
            if (closestLiving != null)
            {
                SendAnchorDecisionPopup(closestLiving.whoAmI, whoAmI, dying.name);
            }
        }

        public void ServerHandleAnchorSwap(int ghostWhoAmI, int targetWhoAmI)
        {
            if (ghostWhoAmI < 0 || ghostWhoAmI >= Main.maxPlayers || !Main.player[ghostWhoAmI].active)
                return;
            if (targetWhoAmI < 0 || targetWhoAmI >= Main.maxPlayers || !Main.player[targetWhoAmI].active)
                return;

            Player ghost = Main.player[ghostWhoAmI];
            var ghostMp = ghost.GetModPlayer<GraveboundPlayer>();
            if (!ghostMp.isGhost || InTransit(ghostWhoAmI)) return;

            Player target = Main.player[targetWhoAmI];
            if (target.dead || target.GetModPlayer<GraveboundPlayer>().isGhost)
            {
                Gravebound.SendChatToPlayer(ghostWhoAmI, "[Gravebound] That player is no longer living.", new Color(240, 120, 120));
                return;
            }

            ghostMp.anchorWhoAmI = targetWhoAmI;
            Vector2 dest = target.Center + new Vector2(target.direction * -36f, -18f);

            BroadcastPlayerState(ghostWhoAmI);
            BroadcastTeleport(ghostWhoAmI, dest);

            if (LastGhostPlayerWhoAmI == ghostWhoAmI)
            {
                LastGhostPosition = dest;
                BroadcastSystemState();
            }

            // Prompt the newly anchored living player to Save Them or Send to Hell
            SendAnchorDecisionPopup(targetWhoAmI, ghostWhoAmI, ghost.name);
        }

        public void ServerHandleAnchorDecision(int anchorWhoAmI, int ghostWhoAmI, bool sendToHell)
        {
            if (anchorWhoAmI < 0 || anchorWhoAmI >= Main.maxPlayers || !Main.player[anchorWhoAmI].active)
                return;
            if (ghostWhoAmI < 0 || ghostWhoAmI >= Main.maxPlayers || !Main.player[ghostWhoAmI].active)
                return;

            Player anchor = Main.player[anchorWhoAmI];
            Player ghost = Main.player[ghostWhoAmI];
            var ghostMp = ghost.GetModPlayer<GraveboundPlayer>();
            if (!ghostMp.isGhost || InTransit(ghostWhoAmI)) return;

            var helper = anchor.GetModPlayer<GraveboundPlayer>();
            if (anchor.dead || helper.isGhost || helper.inHellPrison || anchorWhoAmI == ghostWhoAmI) return;
            helper.BanishKey = sendToHell ? ghostMp.PersistentKey : null;
            string hint = sendToHell
                ? $"Craft a Pentagram Seal ({RecipeBook.For<HellfirePentagramTome>().Summary}) or Portal of Damnation. See /gb_recipes."
                : $"Craft the Altar Temple Compass by hand ({RecipeBook.For<AltarTempleCompass>().Summary}). See /gb_recipes.";
            Gravebound.SendChatToPlayer(anchorWhoAmI, $"[Gravebound] {ghost.name} • {hint}", Color.Gold);
            if (Main.netMode == NetmodeID.Server)
            {
                var packet = Mod.GetPacket();
                packet.Write((byte)PacketType.StartObjective);
                packet.Write((byte)ghostWhoAmI);
                packet.Write(sendToHell);
                packet.Send(anchorWhoAmI);
            }
            else StartObjective(ghostWhoAmI, sendToHell);
        }

        public void NotifyLocalCompassOwned()
        {
            if (!_questActive || _questStage != 1) return;
            _questStage = 2;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket pkt = Mod.GetPacket();
                pkt.Write((byte)PacketType.RequestLocateAltar);
                pkt.Send();
            }
            else
            {
                ServerSendAltarCompassWaypoint(Main.myPlayer);
            }
        }

        public void ServerSendAltarCompassWaypoint(int whoAmI)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active) return;
            Player p = Main.player[whoAmI];
            Vector2 targetPos = FindNearestStation(p.Center, ModContent.TileType<ReviveTempleAltar>(), out bool foundAltar);
            string label = "Revival Temple Altar";

            if (foundAltar)
            {
                Gravebound.SendChatToPlayer(whoAmI,
                    "[Gravebound] Compass locked onto the closest Revival Temple Altar! Follow the beacon to bring them back to life.",
                    new Color(145, 230, 255));
            }
            else
            {
                Gravebound.SendChatToPlayer(whoAmI,
                    $"[Gravebound] No altar found. Craft one ({RecipeBook.For<ReviveTempleAltarItem>().Summary}), or use a bell or incense.",
                    new Color(255, 218, 128));
            }

            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket wp = Mod.GetPacket();
                wp.Write((byte)PacketType.SetReviveWaypoint);
                wp.Write(foundAltar);
                wp.WriteVector2(targetPos);
                wp.Write(label);
                wp.Send(whoAmI);
            }
            else
            {
                SetLocalReviveWaypoint(foundAltar, targetPos, label);
            }
        }

        public void ServerHandleRepromptGhost(int requesterWhoAmI, int ghostWhoAmI)
        {
            if (requesterWhoAmI < 0 || requesterWhoAmI >= Main.maxPlayers || !Main.player[requesterWhoAmI].active) return;
            if (ghostWhoAmI < 0 || ghostWhoAmI >= Main.maxPlayers || !Main.player[ghostWhoAmI].active) return;
            Player g = Main.player[ghostWhoAmI];
            if (!g.GetModPlayer<GraveboundPlayer>().isGhost || InTransit(ghostWhoAmI)) return;

            SendAnchorDecisionPopup(requesterWhoAmI, ghostWhoAmI, g.name);
        }

        public void ServerLeaveTestGhost(int index)
        {
            var player = Main.player[index];
            var mp = player.GetModPlayer<GraveboundPlayer>();
            if (!mp.isGhost || InTransit(index) || mp.inHellPrison) return;
            mp.isGhost = false;
            mp.anchorWhoAmI = -1;
            BroadcastPlayerState(index);
            if (GetGhostPlayers().Count == 0) LastGhostPlayerWhoAmI = -1;
            BroadcastSystemState();
        }

        public void ServerUseRite(int index, int slot, int type)
        {
            Player caster = Main.player[index];
            var mp = caster.GetModPlayer<GraveboundPlayer>();
            if (!caster.active || caster.dead || mp.isGhost || slot != caster.selectedItem ||
                (uint)slot >= caster.inventory.Length || caster.inventory[slot].IsAir ||
                caster.inventory[slot].type != type || caster.inventory[slot].ModItem is not SpiritRite) return;

            var ghosts = GetGhostPlayers();
            ghosts.RemoveAll(g => InTransit(g.whoAmI) || g.GetModPlayer<GraveboundPlayer>().inHellPrison);
            if (ghosts.Count == 0)
            {
                Gravebound.SendChatToPlayer(index, "There are no free spirits to target.", Color.LightCyan);
                return;
            }

            ghosts.Sort((a, b) => Vector2.DistanceSquared(a.Center, caster.Center).CompareTo(Vector2.DistanceSquared(b.Center, caster.Center)));
            if (type == ModContent.ItemType<AbyssalPortalTome>() || type == ModContent.ItemType<HellfirePentagramTome>())
            {
                Player target = ghosts.Find(g => g.GetModPlayer<GraveboundPlayer>().PersistentKey == mp.BanishKey)
                    ?? ghosts.Find(g => g.GetModPlayer<GraveboundPlayer>().anchorWhoAmI == index) ?? ghosts[0];
                var mode = type == ModContent.ItemType<AbyssalPortalTome>() ? CutsceneMode.PortalDrag : CutsceneMode.PentagramBeam;
                ServerBeginPortalAbduction(new List<int> { target.whoAmI }, false, mode);
                if (!InTransit(target.whoAmI)) return;
                mp.BanishKey = null;
            }
            else
            {
                bool bell = type == ModContent.ItemType<SoulTetherBell>();
                ServerHandleReviveConsumable(index, ghosts, bell ? 1 : 3, bell ? .35f : .5f, caster.Center);
            }

            SpiritRite.Spend(caster, slot, type);
            if (Main.netMode == NetmodeID.Server)
            {
                var spent = Mod.GetPacket();
                spent.Write((byte)PacketType.SpendSpiritRite);
                spent.Write((byte)slot);
                spent.Write(type);
                spent.Send(index);
            }
        }

        // Search outward in tile columns and stop as soon as all unvisited columns
        // are farther away. Most work bench queries finish within a few columns.
        private static Vector2 FindNearestStation(Vector2 origin, int type, out bool found)
        {
            bool altar = type == ModContent.TileType<ReviveTempleAltar>();
            float offsetX = altar ? 1.5f : .5f;
            float offsetY = altar ? 1.5f : .5f;
            int center = Math.Clamp((int)MathF.Round(origin.X / 16f - offsetX), 1, Main.maxTilesX - 2);
            Vector2 result = new(Main.spawnTileX * 16f, (Main.spawnTileY - 3) * 16f);
            float best = float.PositiveInfinity;
            int limit = Math.Max(center, Main.maxTilesX - center);
            for (int dx = 0; dx <= limit && (dx - 1) * 16f <= best; dx++)
            {
                for (int side = dx == 0 ? 1 : -1; side <= 1; side += 2)
                {
                    int x = center + dx * side;
                    if (x < 1 || x >= Main.maxTilesX - 1) continue;
                    int span = float.IsInfinity(best) ? Main.maxTilesY : (int)(best / 16f) + 3;
                    int top = Math.Max(1, (int)(origin.Y / 16f) - span);
                    int bottom = Math.Min(Main.maxTilesY - 2, (int)(origin.Y / 16f) + span);
                    for (int y = top; y <= bottom; y++)
                    {
                        Tile tile = Main.tile[x, y];
                        if (!tile.HasTile || tile.TileType != type) continue;
                        if (altar && (tile.TileFrameX != 0 || tile.TileFrameY != 0 || !ValidAltar(x, y, false))) continue;
                        Vector2 point = new((x + offsetX) * 16f, (y + offsetY) * 16f);
                        float distance = Vector2.Distance(origin, point);
                        if (distance >= best) continue;
                        result = point;
                        best = distance;
                    }
                }
            }
            found = !float.IsInfinity(best);
            return result;
        }

        public void SetLocalReviveWaypoint(bool active, Vector2 worldPos, string label)
        {
            _reviveWaypointActive = active;
            _reviveWaypointPos = worldPos;
            _reviveWaypointLabel = label ?? "Revive Altar";

            if (_questActive && _questStage != 3)
                _questStage = active ? 2 : 4;
        }

        private void SendAnchorDecisionPopup(int anchorWhoAmI, int ghostWhoAmI, string ghostName)
        {
            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket pkt = Mod.GetPacket();
                pkt.Write((byte)PacketType.ShowAnchorDecisionPopup);
                pkt.Write((byte)ghostWhoAmI);
                pkt.Write(ghostName ?? "A fallen ally");
                pkt.Send(anchorWhoAmI);
            }
            else if (anchorWhoAmI == Main.myPlayer)
            {
                GhostUISystem.Instance?.ShowAnchorDecision(ghostWhoAmI, ghostName);
            }
        }

        public void ServerHandlePlaceLantern(int whoAmI, Vector2 worldPos)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;
            var mp = Main.player[whoAmI].GetModPlayer<GraveboundPlayer>();
            if (!mp.isGhost || InTransit(whoAmI) || !float.IsFinite(worldPos.X) || !float.IsFinite(worldPos.Y)) return;
            if (Vector2.DistanceSquared(Main.player[whoAmI].Center, worldPos) > 1600f * 1600f) return;

            var cfg = ModContent.GetInstance<GraveboundConfig>();
            int duration = Math.Max(10, cfg?.GhostLanternDurationSeconds ?? 45) * 60;

            AddClientLantern(worldPos, whoAmI, duration);
            BroadcastLantern(worldPos, whoAmI, duration);
            BroadcastVfx(VfxEventType.LanternDrop, worldPos);
        }

        #endregion

        #region Revive Ritual & Consumables

        public void ServerHandleStartRitual(int whoAmI, int tileX, int tileY, bool isBlackChapel)
        {
            if (CurrentRitual.Active)
            {
                Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] A ritual is already in progress.", new Color(230, 190, 110));
                return;
            }

            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;
            Player starter = Main.player[whoAmI];
            var starterMp = starter.GetModPlayer<GraveboundPlayer>();
            if (starter.dead || starterMp.isGhost || !ValidAltar(tileX, tileY, isBlackChapel))
                return;
            if (isBlackChapel)
            {
                bool inside = PrisonTileBounds.Contains(tileX, tileY);
                bool escape = inside && starterMp.inHellPrison;
                bool rescue = !inside && !starterMp.inHellPrison && HasPrisoners && WardenDefeated;
                if (!escape && !rescue)
                {
                    Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] Only prisoners can chant inside. Outside, rescue trapped allies after the Warden falls.", Color.Gold);
                    return;
                }
            }

            var cfg = ModContent.GetInstance<GraveboundConfig>();
            Vector2 altarCenter = new((tileX + 1.5f) * 16f, (tileY + 1.5f) * 16f);
            float circleRadius = cfg?.RitualCircleRadius ?? 240f;

            if (Vector2.Distance(starter.Center, altarCenter) > circleRadius)
            {
                Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] Step inside the ritual chalk circle first.", new Color(235, 190, 110));
                return;
            }

            if (!isBlackChapel && !GetGhostPlayers().Exists(g => !InTransit(g.whoAmI) &&
                (cfg.AltarReviveServerWide || Vector2.Distance(g.Center, altarCenter) <= cfg.AltarReviveLocalRange)))
            {
                Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] There are no Wandering Spirits to summon right now.", new Color(170, 205, 230));
                return;
            }

            // Deduct tithe for the Overworld Revive Temple Altar (Black Chapel escape is free once you survive the pit!)
            if (!isBlackChapel)
            {
                int silverCost = cfg?.AltarTitheSilver ?? 50;
                if (silverCost > 0 && !starter.BuyItem(silverCost * 100))
                {
                    Gravebound.SendChatToPlayer(whoAmI, $"[Gravebound] The altar demands a tithe of {silverCost} silver.", new Color(235, 130, 110));
                    return;
                }
            }

            int durationTicks = Math.Max(3, cfg?.RitualDurationSeconds ?? 10) * 60;
            CurrentRitual.Active = true;
            CurrentRitual.TileX = tileX;
            CurrentRitual.TileY = tileY;
            CurrentRitual.ElapsedTicks = 0;
            CurrentRitual.DurationTicks = durationTicks;
            CurrentRitual.IsBlackChapel = isBlackChapel;
            CurrentRitual.SpawnTimer = 60;
            CurrentRitual.EmptyCircleTicks = 0;

            BroadcastRitualState();
            Gravebound.BroadcastChat(
                isBlackChapel
                    ? $"[Gravebound] {starter.name} began The Black Chapel escape ritual! Hold the circle for {durationTicks / 60}s!"
                    : $"[Gravebound] {starter.name} began the Revive Ritual! Hold the chalk circle for {durationTicks / 60}s!",
                isBlackChapel ? new Color(255, 145, 70) : new Color(255, 220, 130));

            if (isBlackChapel)
            {
                ServerTriggerPrisonEscapeAlert($"{starter.name} lit The Black Chapel!");
            }
        }

        private static bool ValidAltar(int x, int y, bool chapel)
        {
            int expected = chapel ? ModContent.TileType<BlackChapelAltar>() : ModContent.TileType<ReviveTempleAltar>();
            if (!WorldGen.InWorld(x, y, 3)) return false;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    Tile tile = Main.tile[x + i, y + j];
                    if (!tile.HasTile || tile.TileType != expected || tile.TileFrameX != i * 18 || tile.TileFrameY != j * 18)
                        return false;
                }
            return true;
        }

        private void ServerTickRitual()
        {
            var cfg = ModContent.GetInstance<GraveboundConfig>();
            float radius = cfg?.RitualCircleRadius ?? 240f;
            Vector2 center = CurrentRitual.WorldCenter;

            if (CurrentRitual.IsBlackChapel && HasPendingTransfer()) return;
            if (!ValidAltar(CurrentRitual.TileX, CurrentRitual.TileY, CurrentRitual.IsBlackChapel))
            {
                CurrentRitual.Active = false;
                BroadcastRitualState();
                BroadcastVfx(VfxEventType.RitualFail, center);
                return;
            }

            // Count living players holding the circle
            int insideCount = 0;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active || p.dead || p.GetModPlayer<GraveboundPlayer>().isGhost) continue;
                if (Vector2.Distance(p.Center, center) <= radius)
                    insideCount++;
            }

            if (insideCount == 0)
            {
                CurrentRitual.EmptyCircleTicks++;
                if (CurrentRitual.EmptyCircleTicks >= 60) // 1s grace window
                {
                    CurrentRitual.Active = false;
                    BroadcastRitualState();
                    BroadcastVfx(VfxEventType.RitualFail, center);
                    Gravebound.BroadcastChat("[Gravebound] The ritual circle broke! The spirits remain bound.", new Color(230, 100, 100));
                }
                return;
            }
            CurrentRitual.EmptyCircleTicks = 0;

            // Spawn harassing wraiths trying to knock players out of the circle
            CurrentRitual.SpawnTimer--;
            if (CurrentRitual.SpawnTimer <= 0)
            {
                CurrentRitual.SpawnTimer = CurrentRitual.IsBlackChapel ? 120 : 140;
                Vector2 spawnPos = center + Main.rand.NextVector2CircularEdge(radius + 90f, radius + 40f);
                int npcIdx = NPC.NewNPC(NPC.GetSource_NaturalSpawn(), (int)spawnPos.X, (int)spawnPos.Y, ModContent.NPCType<RitualWraith>());
                if (npcIdx >= 0 && npcIdx < Main.maxNPCs)
                {
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npcIdx);
                }
            }

            CurrentRitual.ElapsedTicks++;
            if (CurrentRitual.ElapsedTicks % 15 == 0)
            {
                BroadcastRitualState();
            }

            if (CurrentRitual.ElapsedTicks >= CurrentRitual.DurationTicks)
            {
                CurrentRitual.Active = false;
                BroadcastRitualState();

                if (CurrentRitual.IsBlackChapel)
                {
                    ServerCompleteBlackChapelEscape();
                }
                else
                {
                    ServerCompleteReviveRitual(center, cfg);
                }
            }
        }

        private void ServerCompleteReviveRitual(Vector2 altarCenter, GraveboundConfig cfg)
        {
            bool serverWide = cfg?.AltarReviveServerWide ?? true;
            float range = cfg?.AltarReviveLocalRange ?? 900f;
            var revivedList = new List<(byte whoAmI, string name)>();

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active) continue;
                var mp = p.GetModPlayer<GraveboundPlayer>();
                if (!mp.isGhost || InTransit(i)) continue;

                if (!serverWide && Vector2.Distance(p.Center, altarCenter) > range)
                    continue;

                mp.isGhost = false;
                mp.anchorWhoAmI = -1;
                p.statLife = Math.Max(1, (int)(p.statLifeMax2 * 0.75f));
                Vector2 dest = altarCenter + new Vector2(Main.rand.NextFloat(-28f, 28f), -24f);

                BroadcastPlayerState(i);
                BroadcastTeleport(i, dest);
                revivedList.Add(((byte)i, p.name));
            }

            if (revivedList.Count > 0)
                BroadcastTypedCutscene(CutsceneMode.Resurrection, revivedList);

            int revivedCount = revivedList.Count;

            if (GetGhostPlayers().Count == 0)
                LastGhostPlayerWhoAmI = -1;

            BroadcastSystemState();
            BroadcastVfx(VfxEventType.ReviveBurst, altarCenter);
            Gravebound.BroadcastChat(
                $"[Gravebound] Candlelight flares! {revivedCount} spirit{(revivedCount == 1 ? "" : "s")} returned to the living.",
                new Color(255, 224, 130));
        }

        private void ServerCompleteBlackChapelEscape()
        {
            _prisoners.Clear();
            Vector2 surfaceSpawn = new(Main.spawnTileX * 16f, (Main.spawnTileY - 3) * 16f);

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active) continue;
                var mp = p.GetModPlayer<GraveboundPlayer>();

                if (!mp.inHellPrison) continue;
                mp.inHellPrison = false;
                mp.isGhost = false;
                mp.anchorWhoAmI = -1;
                p.statLife = Math.Max(1, p.statLifeMax2);
                BroadcastPlayerState(i);
                BroadcastTeleport(i, surfaceSpawn + new Vector2(Main.rand.NextFloat(-40f, 40f), 0f));
                TryServerRestoreVaultForPlayer(i, silentIfEmpty: true);
            }

            ServerWipeActive = false;
            PrisonEscapeAlerted = false;
            if (GetGhostPlayers().Count == 0) LastGhostPlayerWhoAmI = -1;
            BroadcastSystemState();
            BroadcastVfx(VfxEventType.PrisonEscape, surfaceSpawn);
            Gravebound.BroadcastChat(
                "[Gravebound] The Black Chapel shatters its chains! All prisoners have escaped back to the surface!",
                new Color(255, 210, 120));
        }

        private void ServerHandleReviveConsumable(int userWhoAmI, List<Player> ghosts, int maxReviveCount, float hpFraction, Vector2 origin)
        {
            var revivedList = new List<(byte whoAmI, string name)>();
            foreach (Player g in ghosts)
            {
                if (revivedList.Count >= maxReviveCount) break;
                var mp = g.GetModPlayer<GraveboundPlayer>();
                mp.isGhost = false;
                mp.anchorWhoAmI = -1;
                g.statLife = Math.Max(1, (int)(g.statLifeMax2 * hpFraction));

                g.AddBuff(ModContent.BuffType<ResurrectionWeakness>(), 60 * 25, quiet: false);

                Vector2 dest = origin + new Vector2(Main.rand.NextFloat(-24f, 24f), -16f);
                BroadcastPlayerState(g.whoAmI);
                BroadcastTeleport(g.whoAmI, dest);
                BroadcastVfx(VfxEventType.ReviveBurst, dest);
                revivedList.Add(((byte)g.whoAmI, g.name));
            }
            int revived = revivedList.Count;
            if (revived > 0)
                BroadcastTypedCutscene(CutsceneMode.Resurrection, revivedList);

            if (GetGhostPlayers().Count == 0)
                LastGhostPlayerWhoAmI = -1;
            BroadcastSystemState();

            string caller = (userWhoAmI >= 0 && userWhoAmI < Main.maxPlayers) ? Main.player[userWhoAmI].name : "Someone";
            Gravebound.BroadcastChat(
                $"[Gravebound] {caller} summoned {revived} spirit{(revived == 1 ? "" : "s")} back from the veil!",
                new Color(160, 225, 255));
        }

        #endregion

        #region Total Server Wipe: The Ashen Gaol (Hell Prison)

        public void ServerTriggerTotalWipe()
        {
            var targets = new List<int>();
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (Main.player[i].active)
                    targets.Add(i);
            }
            if (targets.Count == 0) return;

            ServerBeginPortalAbduction(targets, isFullWipe: true);
        }

        /// <summary>
        /// Step 1: Turn all abducted player(s) into Wandering Spirit ghosts FIRST,
        /// then trigger the Hell Portal & demon-hands drag cutscene (multiple hands from one portal
        /// when multiple ghosts are dragged!). After 3.8s blackout, transfers them into the city prison.
        /// </summary>
        public void ServerBeginPortalAbduction(List<int> victimIds, bool isFullWipe, CutsceneMode mode = CutsceneMode.PortalDrag)
        {
            if (!EnsureAshenGaolBuilt()) return;
            BroadcastPrisonBounds();

            var cutsceneList = new List<(byte whoAmI, string name)>();

            foreach (int id in victimIds)
            {
                if (id < 0 || id >= Main.maxPlayers || !Main.player[id].active) continue;
                Player p = Main.player[id];
                var mp = p.GetModPlayer<GraveboundPlayer>();

                if (mp.inHellPrison || InTransit(id) || p.dead || ConfiscationVault.ContainsKey(mp.PersistentKey)) continue;
                if (Main.netMode == NetmodeID.Server && !mp.KeyRegistered) continue;
                if (Main.netMode == NetmodeID.Server) RemoteClient.CheckSection(id, GetPrisonSpawnWorldPos());
                if (Main.netMode == NetmodeID.SinglePlayer) mp.ApplySyncedState(true, -1, false);
                mp.isGhost = true;
                mp.anchorWhoAmI = -1;
                BroadcastPlayerState(id);
                _transferTicks[id] = SceneTiming.Transfer;
                _transferKeys[id] = mp.PersistentKey;
                cutsceneList.Add(((byte)id, p.name));
            }

            if (cutsceneList.Count == 0) return;

            if (isFullWipe)
            {
                if (WardenDefeated && !NPC.AnyNPCs(ModContent.NPCType<WardenOfThePit>()))
                    ServerSpawnWardenAdmin(Crown ? FloorPosition(GaolPlan.Pit - 5, GaolPlan.Depths) : FloorPosition(185, 62));
                ServerWipeActive = true;
                WardenDefeated = PrisonEscapeAlerted = CurrentRitual.Active = false;
                LastGhostPlayerWhoAmI = -1;
                BroadcastSystemState();
                BroadcastRitualState();
            }

            BroadcastTypedCutscene(mode, cutsceneList);

            Gravebound.BroadcastChat(
                mode == CutsceneMode.PentagramBeam
                    ? "[Gravebound] A blazing Pentagram Seal erupts! A colossal beam of light pulls the spirit straight into THE ASHEN GAOL!"
                    : (isFullWipe
                        ? "[Gravebound] THE IRON BELL TOLLS! Demon hands erupt from the abyss to drag every soul to THE ASHEN GAOL!"
                        : "[Gravebound] A Hellfire Portal tears open — demon hands seize the wandering spirit!"),
                new Color(255, 110, 60));
        }

        public void BroadcastTypedCutscene(CutsceneMode mode, List<(byte whoAmI, string name)> list)
        {
            if (list == null || list.Count == 0) return;
            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket cs = Mod.GetPacket();
                cs.Write((byte)PacketType.StartTypedCutscene);
                cs.Write((byte)mode);
                cs.Write((byte)list.Count);
                foreach (var v in list)
                {
                    cs.Write(v.whoAmI);
                    cs.Write(v.name ?? "Spirit");
                }
                foreach (var v in list) cs.Send(v.whoAmI);
            }
            else
            {
                PortalCutsceneSystem.Instance?.StartCutscene(list, mode);
            }
        }

        public void ServerSendSinglePlayerToPrison(int whoAmI, bool notify)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;

            Player p = Main.player[whoAmI];
            var mp = p.GetModPlayer<GraveboundPlayer>();
            if (mp.inHellPrison || p.dead || InTransit(whoAmI) || (Main.netMode == NetmodeID.Server && !mp.KeyRegistered)) return;
            if (!EnsureAshenGaolBuilt()) return;
            BroadcastPrisonBounds();
            string vaultKey = string.IsNullOrEmpty(mp.PersistentKey) ? p.name : mp.PersistentKey;

            // Guard against overwriting an existing vault entry — NEVER lose player items!
            if (!ConfiscationVault.ContainsKey(vaultKey))
            {
                var saved = new List<ConfiscatedItemEntry>();
                for (int i = 0; i < p.inventory.Length; i++)
                {
                    if (!p.inventory[i].IsAir)
                        saved.Add(new ConfiscatedItemEntry { SlotType = 0, SlotIndex = (short)i, Item = p.inventory[i].Clone() });
                }
                for (int i = 0; i < p.armor.Length; i++)
                {
                    if (!p.armor[i].IsAir)
                        saved.Add(new ConfiscatedItemEntry { SlotType = 1, SlotIndex = (short)i, Item = p.armor[i].Clone() });
                }
                for (int i = 0; i < p.dye.Length; i++)
                {
                    if (!p.dye[i].IsAir)
                        saved.Add(new ConfiscatedItemEntry { SlotType = 2, SlotIndex = (short)i, Item = p.dye[i].Clone() });
                }
                for (int i = 0; i < p.miscEquips.Length; i++)
                    if (!p.miscEquips[i].IsAir)
                        saved.Add(new ConfiscatedItemEntry { SlotType = 3, SlotIndex = (short)i, Item = p.miscEquips[i].Clone() });
                for (int i = 0; i < p.miscDyes.Length; i++)
                    if (!p.miscDyes[i].IsAir)
                        saved.Add(new ConfiscatedItemEntry { SlotType = 4, SlotIndex = (short)i, Item = p.miscDyes[i].Clone() });
                if (saved.Count > 0) ConfiscationVault[vaultKey] = saved;
            }
            else
            {
                // Never clear another inventory over an unresolved vault.
                Gravebound.SendChatToPlayer(whoAmI, "Your previous vault must be restored before re-entry.", Color.Orange);
                return;
            }
            _prisoners.Add(vaultKey);

            // Tell client to clear inventory & equip Burlap Prison Rags + Copper Pickaxe
            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket conf = Mod.GetPacket();
                conf.Write((byte)PacketType.ConfiscateInventoryClient);
                conf.Send(whoAmI);
            }
            else
            {
                GraveboundPlayer.LocalClearAndEquipPrisonRags();
            }

            mp.isGhost = false;
            mp.anchorWhoAmI = -1;
            bool anyoneElseInPrison = false;
            for (int k = 0; k < Main.maxPlayers; k++)
            {
                if (k != whoAmI && Main.player[k].active && Main.player[k].GetModPlayer<GraveboundPlayer>().inHellPrison)
                {
                    anyoneElseInPrison = true;
                    break;
                }
            }
            if (!anyoneElseInPrison)
            {
                PrisonEscapeAlerted = false;
                BroadcastSystemState();
            }
            mp.inHellPrison = true;
            p.statLife = Math.Max(1, p.statLifeMax2);

            Vector2 spawnPos = GetPrisonSpawnWorldPos() + new Vector2(Main.rand.NextFloat(-48f, 48f), 0f);
            BroadcastPlayerState(whoAmI);
            BroadcastTeleport(whoAmI, spawnPos);

            if (notify)
            {
                Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] You were cast into The Ashen Gaol.", new Color(255, 130, 80));
            }
        }

        /// <summary>
        /// Called when every online prisoner dies inside The Ashen Gaol.
        /// Keeps all players imprisoned inside the cell block with their ConfiscationVault intact
        /// and forces them to either be revived by allies or escape via The Black Chapel.
        /// </summary>
        public void ServerPrisonWipeReset()
        {
            if (!EnsureAshenGaolBuilt()) return;
            PrisonEscapeAlerted = false;
            CurrentRitual.Active = false;
            LastGhostPlayerWhoAmI = -1;

            Vector2 cellSpawn = GetPrisonSpawnWorldPos();
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active) continue;
                var mp = p.GetModPlayer<GraveboundPlayer>();
                mp.isGhost = false;
                mp.anchorWhoAmI = -1;
                mp.inHellPrison = true;
                p.statLife = Math.Max(1, p.statLifeMax2);

                BroadcastPlayerState(i);
                BroadcastTeleport(i, cellSpawn + new Vector2(Main.rand.NextFloat(-40f, 40f), 0f));
            }

            BroadcastSystemState();
            BroadcastRitualState();

            ModPacket fx = Mod.GetPacket();
            fx.Write((byte)PacketType.TotalWipeEffect);
            fx.Send();

            Gravebound.BroadcastChat(
                "[Gravebound] Every prisoner fell in the dark! The Ashen Gaol resets your chains — none leave except through The Black Chapel.",
                new Color(255, 115, 62));
        }

        private string GetPrisonDistrictName(int rx, int ry)
        {
            if (Crown) return GaolPlan.District(rx, ry);
            if (rx < 44 && ry < 26) return "CELL BLOCK A";
            if (rx < 58 && ry >= 44) return "BRIMSTONE QUARRY";
            if (rx >= 56 && rx < 118 && ry >= 34 && ry < 58) return "ASHEN MARKET PLAZA";
            if (rx >= 176 && ry >= 40) return "THE BLACK CHAPEL";
            if (rx >= 164 && ry < 28) return "CONFISCATION VAULT KEEP";
            if (ry >= 58) return "UNDERCROFT SEWERS";
            return "GUARD BARRACKS";
        }

        private void ReplenishBrimstoneVeins()
        {
            if (PrisonTileBounds == Rectangle.Empty) return;
            int startX = PrisonTileBounds.X;
            int startY = PrisonTileBounds.Y;

            bool anyChanged = false;
            int left = Crown ? GaolPlan.VeinLeft : 8, right = Crown ? GaolPlan.VeinRight : 52;
            for (int x = startX + left; x <= startX + right; x++)
            {
                for (int y = startY + 63; y < startY + 67; y++)
                {
                    Tile t = Framing.GetTileSafely(x, y);
                    if (!t.HasTile && !Main.player.Any(p => p.active && p.Hitbox.Intersects(new Rectangle(x * 16, y * 16, 16, 16))))
                    {
                        t.HasTile = true;
                        t.TileType = (ushort)ModContent.TileType<BrimstoneOre>();
                        WorldGen.SquareTileFrame(x, y);
                        anyChanged = true;
                    }
                }
            }

            if (anyChanged && Main.netMode == NetmodeID.Server)
            {
                NetMessage.SendTileSquare(-1, startX + left, startY + 63, right - left + 1, 4);
            }
        }

        public void ServerTriggerPrisonEscapeAlert(string reason)
        {
            if (PrisonEscapeAlerted) return;
            PrisonEscapeAlerted = true;
            BroadcastSystemState();
            BroadcastVfx(VfxEventType.RitualFail, GetPrisonSpawnWorldPos());
            Gravebound.BroadcastChat(
                $"[Gravebound] ESCAPE ALARM! {reason} The guards and Warden of the Pit now attack!",
                new Color(255, 88, 52));
        }

        public void ServerHandleOpenVault(int whoAmI)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;

            Player p = Main.player[whoAmI];
            var mp = p.GetModPlayer<GraveboundPlayer>();
            string key = string.IsNullOrEmpty(mp.PersistentKey) ? p.name : mp.PersistentKey;

            Vector2 vault = new((VaultChestTilePos.X + 1) * 16f, (VaultChestTilePos.Y + 1) * 16f);
            if (!mp.inHellPrison || mp.isGhost || p.dead || !PrisonGenerated || Vector2.Distance(p.Center, vault) > 240f) return;
            if (!ConfiscationVault.TryGetValue(key, out var entries) || entries.Count == 0)
            {
                Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] The Confiscation Vault holds nothing in your name.", new Color(195, 200, 210));
                return;
            }

            var cfg = ModContent.GetInstance<GraveboundConfig>();
            int bailCost = cfg?.VaultBailHellScripCost ?? 15;
            bool unlocked = WardenDefeated || bailCost == 0;

            if (!unlocked)
            {
                int lockpickType = ModContent.ItemType<VaultLockpick>();
                int scripType = ModContent.ItemType<HellScrip>();

                if (p.ConsumeItem(lockpickType))
                {
                    unlocked = true;
                    Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] Your Vault Lockpick snaps the shackles open!", new Color(165, 235, 190));
                }
                else if (p.CountItem(scripType) >= bailCost)
                {
                    for (int c = 0; c < bailCost; c++)
                        p.ConsumeItem(scripType);
                    unlocked = true;
                    Gravebound.SendChatToPlayer(whoAmI, $"[Gravebound] Paid {bailCost} Hell-Scrip bail to unlock your Vault!", new Color(255, 205, 110));
                }
                else
                {
                    Gravebound.SendChatToPlayer(whoAmI,
                        $"[Gravebound] Vault locked! Bring a Vault Lockpick, pay {bailCost} Hell-Scrip, or defeat the Warden of the Pit.",
                        new Color(245, 140, 100));
                    return;
                }
            }

            TryServerRestoreVaultForPlayer(whoAmI, silentIfEmpty: false);
            BroadcastVfx(VfxEventType.VaultUnlock, p.Center);
            ServerTriggerPrisonEscapeAlert($"{p.name} broke open the Confiscation Vault!");
        }

        public void TryServerRestoreVaultForPlayer(int whoAmI, bool silentIfEmpty)
        {
            if (whoAmI < 0 || whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active)
                return;

            Player p = Main.player[whoAmI];
            var mp = p.GetModPlayer<GraveboundPlayer>();
            string key = string.IsNullOrEmpty(mp.PersistentKey) ? p.name : mp.PersistentKey;

            if (!ConfiscationVault.TryGetValue(key, out var entries) || entries.Count == 0)
            {
                ConfiscationVault.Remove(key);
                if (!silentIfEmpty)
                    Gravebound.SendChatToPlayer(whoAmI, "[Gravebound] No confiscated items remain for you.", new Color(195, 200, 210));
                return;
            }

            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RestoreInventoryClient);
                packet.Write(entries.Count);
                foreach (var entry in entries)
                {
                    packet.Write(entry.SlotType);
                    packet.Write(entry.SlotIndex);
                    ItemIO.Send(entry.Item, packet, writeStack: true, writeFavorite: true);
                }
                packet.Send(whoAmI);
            }
            else
            {
                var clientList = new List<(int, int, Item)>(entries.Count);
                foreach (var e in entries)
                    clientList.Add((e.SlotType, e.SlotIndex, e.Item));
                GraveboundPlayer.LocalApplyRestoredInventory(clientList);
            }

            ConfiscationVault.Remove(key);
            BroadcastPlayerState(whoAmI);
        }

        public void ServerClearPrisonAdmin()
        {
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (!InTransit(i)) continue;
                ForgetPendingTransfer(i);
                if (Main.player[i].active) ServerLeaveTestGhost(i);
            }
            CurrentRitual.Active = false;
            BroadcastRitualState();
            ServerCompleteBlackChapelEscape();
        }

        public void ServerReviveAllAdmin()
        {
            Vector2 center = new(Main.spawnTileX * 16f, (Main.spawnTileY - 3) * 16f);
            ServerCompleteReviveRitual(center, null);
        }

        public void ServerSpawnWardenAdmin(Vector2 nearPos)
        {
            if (NPC.AnyNPCs(ModContent.NPCType<WardenOfThePit>())) return;
            int idx = NPC.NewNPC(NPC.GetSource_NaturalSpawn(), (int)nearPos.X + 80, (int)nearPos.Y - 40, ModContent.NPCType<WardenOfThePit>());
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, idx);
                Gravebound.BroadcastChat("[Gravebound] The Warden of the Pit marches forth!", new Color(255, 95, 60));
            }
        }

        #endregion

        #region Network Sync Helpers

        public void SendFullSnapshotToClient(int targetWhoAmI)
        {
            if (Main.netMode != NetmodeID.Server) return;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (!Main.player[i].active) continue;
                var mp = Main.player[i].GetModPlayer<GraveboundPlayer>();
                ModPacket pp = Mod.GetPacket();
                pp.Write((byte)PacketType.SyncPlayerState);
                pp.Write((byte)i);
                pp.Write(mp.isGhost);
                pp.Write((short)mp.anchorWhoAmI);
                pp.Write(mp.inHellPrison);
                pp.Write(HasVault(mp));
                pp.Send(targetWhoAmI);
            }

            ModPacket sp = Mod.GetPacket();
            sp.Write((byte)PacketType.SyncSystemState);
            sp.Write((short)LastGhostPlayerWhoAmI);
            sp.WriteVector2(LastGhostPosition);
            sp.Write(ServerWipeActive);
            sp.Write(WardenDefeated);
            sp.Write(PrisonEscapeAlerted);
            sp.Send(targetWhoAmI);

            ModPacket bp = Mod.GetPacket();
            bp.Write((byte)PacketType.SyncPrisonBounds);
            bp.Write(PrisonTileBounds.X);
            bp.Write(PrisonTileBounds.Y);
            bp.Write(PrisonTileBounds.Width);
            bp.Write(PrisonTileBounds.Height);
            bp.Write(PrisonGenerated);
            bp.Write(PrisonLayoutVersion);
            bp.Send(targetWhoAmI);

            ModPacket rp = Mod.GetPacket();
            rp.Write((byte)PacketType.SyncRitualState);
            rp.Write(CurrentRitual.Active);
            rp.Write((short)CurrentRitual.TileX);
            rp.Write((short)CurrentRitual.TileY);
            rp.Write(CurrentRitual.ElapsedTicks);
            rp.Write(CurrentRitual.DurationTicks);
            rp.Write(CurrentRitual.IsBlackChapel);
            rp.Send(targetWhoAmI);
        }

        public void BroadcastPlayerState(int whoAmI)
        {
            if (Main.netMode != NetmodeID.Server) return;
            var mp = Main.player[whoAmI].GetModPlayer<GraveboundPlayer>();
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.SyncPlayerState);
            packet.Write((byte)whoAmI);
            packet.Write(mp.isGhost);
            packet.Write((short)mp.anchorWhoAmI);
            packet.Write(mp.inHellPrison);
            packet.Write(HasVault(mp));
            packet.Send();
        }

        public void BroadcastSystemState()
        {
            if (Main.netMode != NetmodeID.Server) return;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.SyncSystemState);
            packet.Write((short)LastGhostPlayerWhoAmI);
            packet.WriteVector2(LastGhostPosition);
            packet.Write(ServerWipeActive);
            packet.Write(WardenDefeated);
            packet.Write(PrisonEscapeAlerted);
            packet.Send();
        }

        public void BroadcastPrisonBounds()
        {
            if (Main.netMode != NetmodeID.Server) return;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.SyncPrisonBounds);
            packet.Write(PrisonTileBounds.X);
            packet.Write(PrisonTileBounds.Y);
            packet.Write(PrisonTileBounds.Width);
            packet.Write(PrisonTileBounds.Height);
            packet.Write(PrisonGenerated);
            packet.Write(PrisonLayoutVersion);
            packet.Send();
        }

        public void BroadcastRitualState()
        {
            if (Main.netMode != NetmodeID.Server) return;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.SyncRitualState);
            packet.Write(CurrentRitual.Active);
            packet.Write((short)CurrentRitual.TileX);
            packet.Write((short)CurrentRitual.TileY);
            packet.Write(CurrentRitual.ElapsedTicks);
            packet.Write(CurrentRitual.DurationTicks);
            packet.Write(CurrentRitual.IsBlackChapel);
            packet.Send();
        }

        public void BroadcastTeleport(int whoAmI, Vector2 dest)
        {
            if ((uint)whoAmI >= Main.maxPlayers || !Main.player[whoAmI].active) return;
            Player player = Main.player[whoAmI];
            if (Main.netMode == NetmodeID.Server)
                RemoteClient.CheckSection(whoAmI, dest);
            player.Teleport(dest, TeleportationStyleID.RodOfDiscord);
            player.velocity = Vector2.Zero;
            player.fallStart = (int)(dest.Y / 16f);
            if (Main.netMode == NetmodeID.Server)
            {
                NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, whoAmI);
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.TeleportPlayer);
                packet.Write((byte)whoAmI);
                packet.WriteVector2(dest);
                packet.Write(player.statLife);
                packet.Send();
            }
        }

        public void BroadcastLantern(Vector2 pos, int ownerWho, int timeLeft)
        {
            if (Main.netMode != NetmodeID.Server) return;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.SyncLanternSpawn);
            packet.WriteVector2(pos);
            packet.Write((byte)ownerWho);
            packet.Write(timeLeft);
            packet.Send();
        }

        public void BroadcastVfx(VfxEventType vfx, Vector2 pos)
        {
            if (Main.netMode != NetmodeID.Server)
            {
                PlayLocalVfx(vfx, pos);
                return;
            }
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.PlayVfxEvent);
            packet.Write((byte)vfx);
            packet.WriteVector2(pos);
            packet.Send();
        }

        public void ApplySyncedSystemState(int lastGhostWho, Vector2 lastGhostPos, bool wipeActive, bool wardenDefeated, bool escapeAlerted)
        {
            LastGhostPlayerWhoAmI = lastGhostWho;
            LastGhostPosition = lastGhostPos;
            ServerWipeActive = wipeActive;
            WardenDefeated = wardenDefeated;
            PrisonEscapeAlerted = escapeAlerted;
        }

        public void ApplyPrisonBounds(Rectangle rect, bool generated, int layout)
        {
            PrisonLayoutVersion = layout;
            PrisonTileBounds = rect;
            PrisonGenerated = generated;
        }

        public void ApplySyncedRitual(bool active, int tileX, int tileY, int elapsed, int duration, bool isBlackChapel)
        {
            CurrentRitual.Active = active;
            CurrentRitual.TileX = tileX;
            CurrentRitual.TileY = tileY;
            CurrentRitual.ElapsedTicks = elapsed;
            CurrentRitual.DurationTicks = duration;
            CurrentRitual.IsBlackChapel = isBlackChapel;
        }

        public void AddClientLantern(Vector2 pos, int ownerWho, int timeLeft)
        {
            Lanterns.Add(new GhostLanternMarker
            {
                Position = pos,
                OwnerWhoAmI = ownerWho,
                TimeLeft = timeLeft
            });
            if (Lanterns.Count > 16)
                Lanterns.RemoveAt(0);
        }

        public void TriggerClientWipeEffect()
        {
            _wipeFlashAlpha = 1f;
            _wipeShakeTicks = 70;
            SoundEngine.PlaySound(SoundID.Item119 with { Volume = 1.0f, Pitch = -0.65f });
            SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.65f, Pitch = -0.8f });
        }

        public static void PlayLocalVfx(VfxEventType vfx, Vector2 pos)
        {
            switch (vfx)
            {
                case VfxEventType.ReviveBurst:
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.9f }, pos);
                    for (int i = 0; i < 42; i++)
                    {
                        Vector2 vel = Main.rand.NextVector2CircularEdge(5.5f, 5.5f) * Main.rand.NextFloat(0.4f, 1.2f);
                        Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, vel, 0, new Color(255, 224, 140), 1.6f);
                        d.noGravity = true;
                    }
                    break;

                case VfxEventType.LanternDrop:
                    SoundEngine.PlaySound(SoundID.Item25 with { Volume = 0.6f, Pitch = 0.35f }, pos);
                    for (int i = 0; i < 18; i++)
                    {
                        Dust d = Dust.NewDustPerfect(pos, DustID.SpectreStaff, Main.rand.NextVector2Circular(2.8f, 2.8f), 80, new Color(135, 225, 255), 1.2f);
                        d.noGravity = true;
                    }
                    break;

                case VfxEventType.RitualFail:
                    SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.8f, Pitch = -0.5f }, pos);
                    for (int i = 0; i < 24; i++)
                    {
                        Dust d = Dust.NewDustPerfect(pos, DustID.Smoke, Main.rand.NextVector2Circular(3f, 2f), 100, Color.DarkSlateGray, 1.4f);
                        d.noGravity = true;
                    }
                    break;

                case VfxEventType.VaultUnlock:
                    SoundEngine.PlaySound(SoundID.Unlock, pos);
                    for (int i = 0; i < 22; i++)
                    {
                        Dust d = Dust.NewDustPerfect(pos, DustID.GoldCoin, Main.rand.NextVector2Circular(3.2f, 3.2f), 0, default, 1.2f);
                        d.noGravity = true;
                    }
                    break;

                case VfxEventType.PrisonEscape:
                    SoundEngine.PlaySound(SoundID.Item4 with { Volume = 1f }, pos);
                    for (int i = 0; i < 60; i++)
                    {
                        Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Main.rand.NextVector2Circular(7f, 5f), 0, new Color(255, 215, 115), 1.8f);
                        d.noGravity = true;
                    }
                    break;
            }
        }

        #endregion

        #region World-Space Rendering (Spectral Chain, Ghost Lanterns, Ritual Circle, Wipe Flash)

        public override void ModifyScreenPosition()
        {
            if (_wipeShakeTicks > 0)
            {
                float mag = (_wipeShakeTicks / 70f) * 14f;
                Main.screenPosition += Main.rand.NextVector2Circular(mag, mag);
            }
        }

        public override void PostDrawTiles()
        {
            if (Main.netMode == NetmodeID.Server) return;

            SpriteBatch sb = Main.spriteBatch;
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

            // 1. Draw glowing spectral chains connecting every ghost to its living anchor
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player g = Main.player[i];
                if (!g.active) continue;
                var mp = g.GetModPlayer<GraveboundPlayer>();
                if (!mp.isGhost) continue;
                if (mp.anchorWhoAmI < 0 || mp.anchorWhoAmI >= Main.maxPlayers) continue;

                Player anchor = Main.player[mp.anchorWhoAmI];
                if (!anchor.active || anchor.dead || anchor.GetModPlayer<GraveboundPlayer>().isGhost) continue;

                DrawSpectralChain(sb, pixel, g.Center, anchor.Center);
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

            // 2. Draw glowing Ghost Lantern pings visible to both living & ghost players
            foreach (GhostLanternMarker l in Lanterns)
            {
                Vector2 screenPos = l.Position - Main.screenPosition;
                float pulse = 0.78f + 0.22f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 5f + l.Position.X);
                float fade = Math.Min(1f, l.TimeLeft / 45f);
                screenPos.Y -= MathF.Sin(Main.GlobalTimeWrappedHourly * 3f + l.OwnerWhoAmI) * 3f;
                Color outer = new Color(65, 195, 245) * (.4f * pulse * fade);
                sb.Draw(pixel, new Rectangle((int)screenPos.X - 1, (int)screenPos.Y - 64, 2, 64), outer);
                Texture2D lamp = _lantern.Value;
                sb.Draw(lamp, screenPos, null, Color.White * fade, 0, lamp.Size() / 2,
                    new Vector2(1f + pulse * .1f), SpriteEffects.None, 0);
            }

            // 3. Draw active ritual chalk circle + progress bar
            if (CurrentRitual.Active)
            {
                var cfg = ModContent.GetInstance<GraveboundConfig>();
                float radius = cfg?.RitualCircleRadius ?? 240f;
                Vector2 center = CurrentRitual.WorldCenter;
                Color ringColor = CurrentRitual.IsBlackChapel ? new Color(255, 120, 45) : new Color(255, 220, 120);

                int segments = 48;
                for (int s = 0; s < segments; s++)
                {
                    float angle = (MathHelper.TwoPi * s / segments) + Main.GlobalTimeWrappedHourly * 0.45f;
                    Vector2 pt = center + angle.ToRotationVector2() * radius - Main.screenPosition;
                    sb.Draw(pixel, new Rectangle((int)pt.X - 3, (int)pt.Y - 3, 6, 6), ringColor * 0.78f);
                }

                // Floating progress bar above altar
                float pct = CurrentRitual.DurationTicks > 0
                    ? MathHelper.Clamp(CurrentRitual.ElapsedTicks / (float)CurrentRitual.DurationTicks, 0f, 1f)
                    : 0f;
                Vector2 barPos = center + new Vector2(-46f, -58f) - Main.screenPosition;
                sb.Draw(pixel, new Rectangle((int)barPos.X - 2, (int)barPos.Y - 2, 96, 12), Color.Black * 0.75f);
                sb.Draw(pixel, new Rectangle((int)barPos.X, (int)barPos.Y, (int)(92f * pct), 8), ringColor);
            }

            sb.End();

            // 4. Fullscreen ash-crack total-wipe flash overlay
            if (_wipeFlashAlpha > 0f)
            {
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
                sb.Draw(pixel, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight),
                    new Color(210, 68, 32) * (_wipeFlashAlpha * 0.55f));
                sb.End();
            }

            // 5. Closest Revival / Work Bench Waypoint indicator (shown during BRING THEM BACK! quest or Compass use)
            if (_reviveWaypointActive && Main.LocalPlayer != null && Main.LocalPlayer.active
                && PortalCutsceneSystem.Instance?.IsPlaying != true)
            {
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

                int vw = Main.instance?.GraphicsDevice != null ? Math.Max(Main.screenWidth, Main.instance.GraphicsDevice.Viewport.Width) : Main.screenWidth;
                int vh = Main.instance?.GraphicsDevice != null ? Math.Max(Main.screenHeight, Main.instance.GraphicsDevice.Viewport.Height) : Main.screenHeight;
                Vector2 targetScreen = Vector2.Transform(_reviveWaypointPos - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
                float pad = 64f;
                Vector2 clamped = new(
                    MathHelper.Clamp(targetScreen.X, pad, vw - pad),
                    MathHelper.Clamp(targetScreen.Y, pad, vh - pad));

                int feet = (int)(Vector2.Distance(Main.LocalPlayer.Center, _reviveWaypointPos) / 8f);
                string text = $"{_reviveWaypointLabel}  ({feet} ft)";
                var font = FontAssets.MouseText.Value;
                Vector2 textSize = font.MeasureString(text);

                // Glowing diamond beacon marker
                sb.Draw(pixel, new Rectangle((int)clamped.X - 10, (int)clamped.Y - 10, 20, 20), new Color(16, 22, 34, 230));
                sb.Draw(pixel, new Rectangle((int)clamped.X - 7, (int)clamped.Y - 7, 14, 14), new Color(96, 198, 240));
                sb.Draw(pixel, new Rectangle((int)clamped.X - 3, (int)clamped.Y - 3, 6, 6), new Color(255, 228, 140));

                // Compact label pill below beacon
                Vector2 labelPos = new(MathHelper.Clamp(clamped.X - textSize.X * .5f, 10f,
                    Math.Max(10f, vw - textSize.X - 10f)), clamped.Y + 14f);
                sb.Draw(pixel, new Rectangle((int)labelPos.X - 6, (int)labelPos.Y - 2, (int)textSize.X + 12, (int)textSize.Y + 2),
                    new Color(14, 18, 28, 220));
                Utils.DrawBorderString(sb, text, labelPos, new Color(218, 174, 82));

                sb.End();
            }

            // 6. Gothic District Banner & Prison Alert Pill inside The Ashen Gaol
            if (!string.IsNullOrEmpty(_lastDistrictName) && Main.LocalPlayer != null && Main.LocalPlayer.active
                && PortalCutsceneSystem.Instance?.IsPlaying != true)
            {
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

                int vw = Main.instance?.GraphicsDevice != null ? Math.Max(Main.screenWidth, Main.instance.GraphicsDevice.Viewport.Width) : Main.screenWidth;
                float s = MathHelper.Clamp(Main.screenHeight / 1080f, 0.75f, 1.3f);

                // Subtle persistent status pill (top-center)
                string statusTxt = PrisonEscapeAlerted ? "ESCAPE ALARM" : "PRISON: CALM";
                Color statusCol = PrisonEscapeAlerted ? new Color(255, 86, 56) : new Color(218, 174, 82);
                string pill = $"{_lastDistrictName}   |   {statusTxt}";
                var pf = FontAssets.MouseText.Value;
                Vector2 psz = pf.MeasureString(pill) * (0.95f * s);
                int pxX = (int)(vw * 0.5f - psz.X * 0.5f) - 12;
                int pxY = (int)(22 * s);
                sb.Draw(pixel, new Rectangle(pxX, pxY, (int)psz.X + 24, (int)psz.Y + 8), new Color(12, 14, 22, 205));
                sb.Draw(pixel, new Rectangle(pxX, pxY + (int)psz.Y + 7, (int)psz.X + 24, 2), statusCol * 0.85f);
                Utils.DrawBorderStringFourWay(sb, pf, pill, pxX + 12, pxY + 5, statusCol, Color.Black, Vector2.Zero, 0.95f * s);

                // Dramatic fading arrival title whenever entering a new district!
                if (_districtBannerTimer > 0f)
                {
                    float a = _districtBannerTimer > 2.6f ? (3.2f - _districtBannerTimer) / 0.6f : MathHelper.Clamp(_districtBannerTimer / 0.9f, 0f, 1f);
                    var df = FontAssets.DeathText.Value;
                    float ds = 0.62f * s;
                    Vector2 dsz = df.MeasureString(_lastDistrictName) * ds;
                    Utils.DrawBorderStringFourWay(sb, df, _lastDistrictName,
                        vw * 0.5f - dsz.X * 0.5f, 88f * s,
                        new Color(235, 196, 108) * a, Color.Black * a, Vector2.Zero, ds);
                }

                sb.End();
            }

        }

        private static void DrawSpectralChain(SpriteBatch sb, Texture2D pixel, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            float dist = delta.Length();
            if (dist < 16f) return;

            Vector2 dir = delta / dist;
            int links = (int)Math.Min(dist / 22f, 45f);
            float maxDrawnDist = Math.Min(dist, 990f);

            for (int i = 1; i <= links; i++)
            {
                float t = i / (float)(links + 1);
                float worldDist = t * maxDrawnDist;
                Vector2 wave = new Vector2(-dir.Y, dir.X) * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 4f + i * 0.75f) * 3.5f;
                Vector2 pos = start + dir * worldDist + wave - Main.screenPosition;
                float fade = MathHelper.Clamp(1f - (worldDist / 1100f), 0.15f, 0.9f);

                Color c = Color.Lerp(new Color(90, 185, 232), new Color(210, 245, 255), (float)Math.Sin(i * 0.8f) * 0.5f + 0.5f) * (fade * 0.85f);
                sb.Draw(pixel, new Rectangle((int)pos.X - 3, (int)pos.Y - 3, 6, 6), c);
            }
        }

        #endregion
    }
}
