using System;
using System.IO;
using Gravebound.Common.Players;
using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Gravebound
{
    /// <summary>
    /// Strongly-typed network message identifiers for server-authoritative Gravebound syncing.
    /// </summary>
    public enum PacketType : byte
    {
        // Client -> Server requests
        RequestEnterGhost = 1,
        RequestSwapAnchor = 2,
        RequestPlaceLantern = 3,
        RequestStartRitual = 4,
        RequestUseReviveItem = 5,
        RequestOpenVault = 6,
        RegisterPlayerKey = 7,
        RequestSyncSnapshot = 8,
        RequestJoinPrison = 9,
        AnchorDecisionResponse = 10,
        RequestBanishGhost = 11,
        RequestLocateAltar = 12,
        RequestRepromptGhost = 13,

        // Server -> Client authoritative broadcasts
        SyncPlayerState = 20,
        SyncSystemState = 21,
        SyncRitualState = 22,
        SyncLanternSpawn = 23,
        TeleportPlayer = 24,
        ForceVanillaDeath = 25,
        TotalWipeEffect = 26,
        PlayVfxEvent = 27,
        SyncPrisonBounds = 28,
        RestoreInventoryClient = 29,
        ConfiscateInventoryClient = 30,
        ShowAnchorDecisionPopup = 31,
        SetReviveWaypoint = 32,
        StartPortalCutscene = 33,
        StartTypedCutscene = 34
    }

    public enum VfxEventType : byte
    {
        ReviveBurst = 1,
        LanternDrop = 2,
        RitualFail = 3,
        VaultUnlock = 4,
        PrisonEscape = 5
    }

    public class Gravebound : Mod
    {
        public static Gravebound Instance { get; private set; }
        public static ModKeybind GhostLanternKeybind { get; private set; }

        public override void Load()
        {
            Instance = this;
            GhostLanternKeybind = KeybindLoader.RegisterKeybind(this, "DropGhostLantern", "G");
        }

        public override void Unload()
        {
            GhostLanternKeybind = null;
            Instance = null;
        }

        /// <summary>
        /// Central server-authoritative packet router.
        /// Clients only request transitions; the server validates and broadcasts final state.
        /// </summary>
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            PacketType type = (PacketType)reader.ReadByte();
            bool isServer = Main.netMode == NetmodeID.Server;

            switch (type)
            {
                case PacketType.RegisterPlayerKey:
                    {
                        byte playerIndex = reader.ReadByte();
                        string key = reader.ReadString();
                        if (isServer)
                        {
                            byte authIndex = (byte)whoAmI;
                            if (authIndex < Main.maxPlayers && Main.player[authIndex].active)
                            {
                                var mp = Main.player[authIndex].GetModPlayer<GraveboundPlayer>();
                                mp.PersistentKey = string.IsNullOrWhiteSpace(key) ? Main.player[authIndex].name : key;
                                GraveboundSystem.Instance?.SendFullSnapshotToClient(whoAmI);
                            }
                        }
                        else if (playerIndex < Main.maxPlayers && Main.player[playerIndex].active)
                        {
                            Main.player[playerIndex].GetModPlayer<GraveboundPlayer>().PersistentKey = key;
                        }
                        break;
                    }

                case PacketType.RequestSyncSnapshot:
                    if (isServer)
                    {
                        GraveboundSystem.Instance?.SendFullSnapshotToClient(whoAmI);
                    }
                    break;

                case PacketType.RequestEnterGhost:
                    {
                        Vector2 deathPos = reader.ReadVector2();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandlePlayerDeath(whoAmI, deathPos);
                        }
                        break;
                    }

                case PacketType.RequestSwapAnchor:
                    {
                        int targetWhoAmI = reader.ReadByte();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleAnchorSwap(whoAmI, targetWhoAmI);
                        }
                        break;
                    }

                case PacketType.RequestPlaceLantern:
                    {
                        Vector2 worldPos = reader.ReadVector2();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandlePlaceLantern(whoAmI, worldPos);
                        }
                        break;
                    }

                case PacketType.RequestStartRitual:
                    {
                        int tileX = reader.ReadInt16();
                        int tileY = reader.ReadInt16();
                        bool isBlackChapel = reader.ReadBoolean();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleStartRitual(whoAmI, tileX, tileY, isBlackChapel);
                        }
                        break;
                    }

                case PacketType.RequestUseReviveItem:
                    {
                        byte maxCount = reader.ReadByte();
                        float hpFraction = reader.ReadSingle();
                        bool applyWeakness = reader.ReadBoolean();
                        Vector2 origin = reader.ReadVector2();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleReviveConsumable(whoAmI, maxCount, hpFraction, applyWeakness, origin);
                        }
                        break;
                    }

                case PacketType.RequestOpenVault:
                    if (isServer)
                    {
                        GraveboundSystem.Instance?.ServerHandleOpenVault(whoAmI);
                    }
                    break;

                case PacketType.RequestJoinPrison:
                    if (isServer)
                    {
                        GraveboundSystem.Instance?.ServerSendSinglePlayerToPrison(whoAmI, notify: true);
                    }
                    break;

                case PacketType.AnchorDecisionResponse:
                    {
                        int ghostWhoAmI = reader.ReadByte();
                        bool sendToHell = reader.ReadBoolean();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleAnchorDecision(whoAmI, ghostWhoAmI, sendToHell);
                        }
                        break;
                    }

                case PacketType.RequestBanishGhost:
                    {
                        CutsceneMode mode = (CutsceneMode)reader.ReadByte();
                        Vector2 origin = reader.ReadVector2();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleBanishSpell(whoAmI, mode, origin);
                        }
                        break;
                    }

                case PacketType.RequestLocateAltar:
                    if (isServer)
                    {
                        GraveboundSystem.Instance?.ServerSendAltarCompassWaypoint(whoAmI);
                    }
                    break;

                case PacketType.RequestRepromptGhost:
                    {
                        int ghostWhoAmI = reader.ReadByte();
                        if (isServer)
                        {
                            GraveboundSystem.Instance?.ServerHandleRepromptGhost(whoAmI, ghostWhoAmI);
                        }
                        break;
                    }

                case PacketType.StartTypedCutscene:
                    {
                        CutsceneMode mode = (CutsceneMode)reader.ReadByte();
                        int count = reader.ReadByte();
                        var list = new System.Collections.Generic.List<(byte whoAmI, string name)>(count);
                        for (int i = 0; i < count; i++)
                        {
                            byte wid = reader.ReadByte();
                            string wname = reader.ReadString();
                            list.Add((wid, wname));
                        }
                        if (!isServer)
                        {
                            PortalCutsceneSystem.Instance?.StartCutscene(list, mode);
                        }
                        break;
                    }

                case PacketType.ShowAnchorDecisionPopup:
                    {
                        int ghostWhoAmI = reader.ReadByte();
                        string ghostName = reader.ReadString();
                        if (!isServer)
                        {
                            GhostUISystem.Instance?.ShowAnchorDecision(ghostWhoAmI, ghostName);
                        }
                        break;
                    }

                case PacketType.SetReviveWaypoint:
                    {
                        bool active = reader.ReadBoolean();
                        Vector2 worldPos = reader.ReadVector2();
                        string label = reader.ReadString();
                        if (!isServer)
                        {
                            GraveboundSystem.Instance?.SetLocalReviveWaypoint(active, worldPos, label);
                        }
                        break;
                    }

                case PacketType.StartPortalCutscene:
                    {
                        int count = reader.ReadByte();
                        var list = new System.Collections.Generic.List<(byte whoAmI, string name)>(count);
                        for (int i = 0; i < count; i++)
                        {
                            byte wid = reader.ReadByte();
                            string wname = reader.ReadString();
                            list.Add((wid, wname));
                        }
                        if (!isServer)
                        {
                            PortalCutsceneSystem.Instance?.StartCutscene(list);
                        }
                        break;
                    }

                case PacketType.SyncPlayerState:
                    {
                        byte playerIdx = reader.ReadByte();
                        bool isGhost = reader.ReadBoolean();
                        int anchorIdx = reader.ReadSByte();
                        bool inPrison = reader.ReadBoolean();
                        if (playerIdx < Main.maxPlayers)
                        {
                            Player p = Main.player[playerIdx];
                            if (p != null)
                            {
                                var mp = p.GetModPlayer<GraveboundPlayer>();
                                mp.ApplySyncedState(isGhost, anchorIdx, inPrison);
                            }
                        }
                        break;
                    }

                case PacketType.SyncSystemState:
                    {
                        int lastGhostWho = reader.ReadSByte();
                        Vector2 lastGhostPos = reader.ReadVector2();
                        bool wipeActive = reader.ReadBoolean();
                        bool wardenDefeated = reader.ReadBoolean();
                        bool escapeAlerted = reader.ReadBoolean();
                        GraveboundSystem.Instance?.ApplySyncedSystemState(lastGhostWho, lastGhostPos, wipeActive, wardenDefeated, escapeAlerted);
                        break;
                    }

                case PacketType.SyncPrisonBounds:
                    {
                        int x = reader.ReadInt32();
                        int y = reader.ReadInt32();
                        int w = reader.ReadInt32();
                        int h = reader.ReadInt32();
                        bool generated = reader.ReadBoolean();
                        GraveboundSystem.Instance?.ApplyPrisonBounds(new Rectangle(x, y, w, h), generated);
                        break;
                    }

                case PacketType.SyncRitualState:
                    {
                        bool active = reader.ReadBoolean();
                        int tileX = reader.ReadInt16();
                        int tileY = reader.ReadInt16();
                        int elapsed = reader.ReadInt32();
                        int duration = reader.ReadInt32();
                        bool isBlackChapel = reader.ReadBoolean();
                        GraveboundSystem.Instance?.ApplySyncedRitual(active, tileX, tileY, elapsed, duration, isBlackChapel);
                        break;
                    }

                case PacketType.SyncLanternSpawn:
                    {
                        Vector2 pos = reader.ReadVector2();
                        int ownerWho = reader.ReadByte();
                        int timeLeft = reader.ReadInt32();
                        GraveboundSystem.Instance?.AddClientLantern(pos, ownerWho, timeLeft);
                        break;
                    }

                case PacketType.TeleportPlayer:
                    {
                        byte playerIdx = reader.ReadByte();
                        Vector2 dest = reader.ReadVector2();
                        if (playerIdx < Main.maxPlayers && Main.player[playerIdx].active)
                        {
                            Player p = Main.player[playerIdx];
                            p.Teleport(dest, TeleportationStyleID.RodOfDiscord);
                            p.velocity = Vector2.Zero;
                            p.fallStart = (int)(p.position.Y / 16f);
                        }
                        break;
                    }

                case PacketType.ForceVanillaDeath:
                    {
                        byte playerIdx = reader.ReadByte();
                        if (!isServer && playerIdx == Main.myPlayer)
                        {
                            Player p = Main.LocalPlayer;
                            var mp = p.GetModPlayer<GraveboundPlayer>();
                            mp.ForceAllowNextVanillaDeath = true;
                            p.KillMe(Terraria.DataStructures.PlayerDeathReason.ByCustomReason(
                                NetworkText.FromLiteral($"{p.name} met their fate alone.")), p.statLifeMax2, 0);
                        }
                        break;
                    }

                case PacketType.TotalWipeEffect:
                    {
                        if (!isServer)
                        {
                            GraveboundSystem.Instance?.TriggerClientWipeEffect();
                        }
                        break;
                    }

                case PacketType.PlayVfxEvent:
                    {
                        VfxEventType vfx = (VfxEventType)reader.ReadByte();
                        Vector2 pos = reader.ReadVector2();
                        if (!isServer)
                        {
                            GraveboundSystem.PlayLocalVfx(vfx, pos);
                        }
                        break;
                    }

                case PacketType.ConfiscateInventoryClient:
                    {
                        if (!isServer)
                        {
                            GraveboundPlayer.LocalClearAndEquipPrisonRags();
                        }
                        break;
                    }

                case PacketType.RestoreInventoryClient:
                    {
                        int itemCount = reader.ReadInt32();
                        var restored = new System.Collections.Generic.List<(int slotType, int slotIndex, Item item)>(itemCount);
                        for (int i = 0; i < itemCount; i++)
                        {
                            int slotType = reader.ReadByte();
                            int slotIndex = reader.ReadInt16();
                            Item item = Terraria.ModLoader.IO.ItemIO.Receive(reader, readStack: true, readFavorite: true);
                            restored.Add((slotType, slotIndex, item));
                        }
                        if (!isServer)
                        {
                            GraveboundPlayer.LocalApplyRestoredInventory(restored);
                        }
                        break;
                    }

                default:
                    Logger.Warn($"[Gravebound] Unknown PacketType received: {(byte)type}");
                    break;
            }
        }

        public static void BroadcastChat(string text, Color color)
        {
            if (Main.netMode == NetmodeID.Server)
            {
                ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(text), color);
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                Main.NewText(text, color);
            }
        }

        public static void SendChatToPlayer(int whoAmI, string text, Color color)
        {
            if (Main.netMode == NetmodeID.Server)
            {
                ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral(text), color, whoAmI);
            }
            else if (Main.netMode == NetmodeID.SinglePlayer || whoAmI == Main.myPlayer)
            {
                Main.NewText(text, color);
            }
        }
    }
}
