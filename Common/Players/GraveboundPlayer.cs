using System;
using System.Collections.Generic;
using Gravebound.Common.Configs;
using Gravebound.Common.Systems;
using Gravebound.Content.Buffs;
using Gravebound.Content.Items.Armor;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Gravebound.Common.Players
{
    public class GraveboundPlayer : ModPlayer
    {
        // Core replicated state
        public bool isGhost;
        public int anchorWhoAmI = -1;
        public bool inHellPrison;

        // Persistent player identifier used to key the server-side ConfiscationVault safely
        public string PersistentKey = string.Empty;

        // Local edge-case guards & smooth velocity tracking for jitter-free multiplayer ghosts
        public bool ForceAllowNextVanillaDeath;
        private int _deathRequestCooldown;
        private int _lanternCooldown;
        private Vector2 _ghostSmoothVel = Vector2.Zero;
        private bool _wasSentKey;

        internal bool? CinematicGhost;
        internal float CinematicOpacity = 1f;
        private bool Locked => Player.whoAmI == Main.myPlayer && PortalCutsceneSystem.Instance?.ShouldLockControls == true;
        private bool DrawAsGhost => CinematicGhost ?? isGhost;
        internal bool KeyRegistered;
        internal bool AdminSession, VaultWaiting;
        internal string BanishKey;
        internal Vector2? AdminReturn;

        public override void PlayerDisconnect()
        {
            GraveboundSystem.Instance?.ForgetPendingTransfer(Player.whoAmI);
            KeyRegistered = AdminSession = VaultWaiting = false;
            BanishKey = null;
            AdminReturn = null;
            isGhost = inHellPrison = false;
            anchorWhoAmI = -1;
        }

        // Ghost visual tint
        private static readonly Color GhostTint = new(115, 185, 232, 115);

        public override void Initialize()
        {
            if (string.IsNullOrEmpty(PersistentKey))
            {
                PersistentKey = Guid.NewGuid().ToString("N");
            }
        }

        public override void SaveData(TagCompound tag)
        {
            tag["persistentKey"] = string.IsNullOrEmpty(PersistentKey) ? Guid.NewGuid().ToString("N") : PersistentKey;
            tag["isGhost"] = isGhost;
            tag["inHellPrison"] = inHellPrison;
        }

        public override void LoadData(TagCompound tag)
        {
            PersistentKey = tag.ContainsKey("persistentKey")
                ? tag.GetString("persistentKey")
                : Guid.NewGuid().ToString("N");
            isGhost = tag.GetBool("isGhost");
            inHellPrison = tag.GetBool("inHellPrison");
        }

        public override void OnEnterWorld()
        {
            _wasSentKey = false;
            AdminReturn = null;
            BanishKey = null;
            _deathRequestCooldown = 0;

            if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
            {
                SendRegisterKey();
                _wasSentKey = true;
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                // Solo players never remain soft-locked in ghost mode.
                if (isGhost)
                {
                    isGhost = false;
                    anchorWhoAmI = -1;
                }
                // Prison membership belongs to the world that holds this character's vault.
                var world = GraveboundSystem.Instance;
                inHellPrison = world != null && world.IsPrisoner(PersistentKey);
                if (!inHellPrison) world?.TryServerRestoreVaultForPlayer(Player.whoAmI, silentIfEmpty: true);
                // If solo player logged out while imprisoned, return them to the cell block.
                if (inHellPrison && GraveboundSystem.Instance?.PrisonGenerated == true)
                {
                    Player.Teleport(GraveboundSystem.Instance.GetPrisonSpawnWorldPos(), TeleportationStyleID.RodOfDiscord);
                }
            }
        }

        public override void OnRespawn()
        {
            // Anyone who dies while imprisoned in The Ashen Gaol stays trapped inside the prison cell
            // unless they escape via The Black Chapel or are revived by another player's item/ritual.
            if (inHellPrison && GraveboundSystem.Instance?.PrisonGenerated == true)
            {
                Vector2 cellSpawn = GraveboundSystem.Instance.GetPrisonSpawnWorldPos();
                Player.Teleport(cellSpawn, TeleportationStyleID.RodOfDiscord);
                Player.velocity = Vector2.Zero;
                Player.fallStart = (int)(Player.position.Y / 16f);
                if (Player.whoAmI == Main.myPlayer)
                {
                    Main.NewText("You cannot die your way out of The Ashen Gaol. Escape through The Black Chapel!", new Color(255, 130, 75));
                }
            }
        }

        private void SendRegisterKey()
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)PacketType.RegisterPlayerKey);
            packet.Write(PersistentKey ?? Player.name);
            packet.Send();
        }

        public void ApplySyncedState(bool ghost, int anchor, bool prison)
        {
            bool becameGhost = !isGhost && ghost;
            bool becameAlive = isGhost && !ghost;

            isGhost = ghost;
            anchorWhoAmI = anchor;
            inHellPrison = prison;

            if (becameGhost)
            {
                Player.statLife = Math.Max(1, Player.statLifeMax2 / 2);
                Player.respawnTimer = 0;
                Player.dead = false;
                Player.velocity = Vector2.Zero;
                Player.ClearBuff(BuffID.OnFire);
                Player.ClearBuff(BuffID.Poisoned);
                Player.ClearBuff(BuffID.CursedInferno);
                Player.ClearBuff(BuffID.OnFire3);
                Player.mount?.Dismount(Player);
                Player.RemoveAllGrapplingHooks();
                Player.chest = -1;
                Player.sign = -1;
                Player.SetTalkNPC(-1);

                if (Player.whoAmI == Main.myPlayer)
                {
                    Main.playerInventory = false;
                    Main.npcChatText = "";
                    Main.SetNPCShopIndex(0);
                    Main.editChest = false;
                    Main.editSign = false;
                    SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.7f, Pitch = -0.35f }, Player.Center);
                    Main.NewText($"You have become a Wandering Spirit. Stay within {ModContent.GetInstance<GraveboundConfig>().GhostTetherRadius / 16f:0.#} blocks of your anchor.", new Color(130, 200, 240));
                }
            }
            else if (becameAlive)
            {
                Player.dead = false;
                Player.respawnTimer = 0;
                if (Player.whoAmI == Main.myPlayer)
                {
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.85f, Pitch = 0.1f }, Player.Center);
                }
            }
        }

        public override void ResetEffects()
        {
            if (_deathRequestCooldown > 0) _deathRequestCooldown--;
            if (_lanternCooldown > 0) _lanternCooldown--;

            if (isGhost)
            {
                Player.noItems = true;
                Player.cursed = true;
                Player.aggro = -9999;
                Player.noFallDmg = true;
                Player.noKnockback = true;
                Player.ignoreWater = true;
                Player.gills = true;
                Player.lavaImmune = true;
                Player.fireWalk = true;
                Player.breath = Player.breathMax;
                Player.statLife = Math.Max(1, Player.statLife);
                Player.dead = false;
                Player.respawnTimer = 0;

                // tileRangeX/Y are global. Never let a remote spirit disable the local player's reach.
                Player.blockRange = -1000;
                Player.pickSpeed = 9999f;
            }
        }

        public override void PreUpdate()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && !_wasSentKey)
            {
                SendRegisterKey();
                _wasSentKey = true;
            }

            if (Player.whoAmI == Main.myPlayer && FieldGuide.Visible)
            {
                Player.mouseInterface = true;
                Player.controlUseTile = Player.controlUseItem = Player.controlThrow = false;
            }

            // Lock movement & actions cleanly during the Hell Portal drag & wake-up cutscene
            if (Locked)
            {
                _ghostSmoothVel = Vector2.Zero;
                Player.controlInv = Player.controlThrow = Player.controlSmart = false;
                Player.controlQuickHeal = Player.controlQuickMana = false;
                Player.noItems = true;
                Player.noFallDmg = true;
                Player.fallStart = (int)(Player.position.Y / 16f);
                Player.controlLeft = false;
                Player.controlRight = false;
                Player.controlUp = false;
                Player.controlDown = false;
                Player.controlJump = false;
                Player.controlUseItem = false;
                Player.controlUseTile = false;
                Player.controlHook = false;
                Player.controlMount = false;
                Player.velocity = Vector2.Zero;
            }

            if (isGhost)
            {
                Player.gravity = 0f;
                Player.maxFallSpeed = 0f;
                Player.controlUseItem = false;
                Player.controlUseTile = false;
                Player.releaseUseTile = false;
                Player.controlThrow = false;
                Player.controlHook = false;
                Player.controlMount = false;
                Player.controlInv = false;
                Player.controlSmart = false;
                Player.controlQuickHeal = false;
                Player.controlQuickMana = false;
                Player.controlTorch = false;
                Player.itemTime = 0;
                Player.itemAnimation = 0;
                Player.wet = false;
                Player.lavaWet = false;
                Player.honeyWet = false;
                Player.shimmerWet = false;
                Player.shimmering = false;
                Player.wingTime = 0f;
                Player.rocketTime = 0;
                Player.mount?.Dismount(Player);
                Player.RemoveAllGrapplingHooks();

                // Force-close any open inventories, chests, signs, or NPC dialogues/shops
                Player.chest = -1;
                Player.sign = -1;
                Player.SetTalkNPC(-1);
                if (Player.whoAmI == Main.myPlayer)
                {
                    Main.playerInventory = false;
                    Main.npcChatText = "";
                    Main.SetNPCShopIndex(0);
                    Main.editChest = false;
                    Main.editSign = false;
                }
            }
        }

        public override void PreUpdateMovement()
        {
            if (!isGhost)
            {
                _ghostSmoothVel = Vector2.Zero;
                return;
            }

            var cfg = ModContent.GetInstance<GraveboundConfig>();
            float maxSpeed = cfg?.GhostMoveSpeed ?? 6.5f;
            float tetherRadius = cfg?.GhostTetherRadius ?? 240f;

            if (Player.whoAmI == Main.myPlayer)
            {
                Vector2 moveDir = Vector2.Zero;
                if (Player.controlLeft) moveDir.X -= 1f;
                if (Player.controlRight) moveDir.X += 1f;
                if (Player.controlUp || Player.controlJump) moveDir.Y -= 1f;
                if (Player.controlDown) moveDir.Y += 1f;

                if (moveDir != Vector2.Zero)
                    moveDir.Normalize();

                // Smooth inertial acceleration/deceleration so gliding feels buttery & never snaps
                _ghostSmoothVel = Vector2.Lerp(_ghostSmoothVel, moveDir * maxSpeed, 0.28f);
                if (_ghostSmoothVel.LengthSquared() < 0.01f && moveDir == Vector2.Zero)
                    _ghostSmoothVel = Vector2.Zero;

                Vector2 nextCenter = Player.Center + _ghostSmoothVel;

                // Enforce hard 15-block tether radius around current living anchor
                if (anchorWhoAmI >= 0 && anchorWhoAmI < Main.maxPlayers)
                {
                    Player anchor = Main.player[anchorWhoAmI];
                    if (anchor.active && !anchor.dead && !anchor.GetModPlayer<GraveboundPlayer>().isGhost)
                    {
                        Vector2 offset = nextCenter - anchor.Center;
                        float dist = offset.Length();
                        if (dist > tetherRadius && dist > 0.001f)
                        {
                            nextCenter = anchor.Center + offset * (tetherRadius / dist);
                            // Trim outward velocity component so ghost slides smoothly along tether edge
                            Vector2 outDir = offset / dist;
                            float outward = Vector2.Dot(_ghostSmoothVel, outDir);
                            if (outward > 0f)
                                _ghostSmoothVel -= outDir * outward;
                        }
                    }
                }

                // Clamp cleanly inside world boundaries
                nextCenter.X = MathHelper.Clamp(nextCenter.X, 40 * 16f, (Main.maxTilesX - 40) * 16f);
                nextCenter.Y = MathHelper.Clamp(nextCenter.Y, 40 * 16f, (Main.maxTilesY - 40) * 16f);

                // Integrate directly BEFORE setting velocity=0 so Terraria's solid-tile resolver
                // cannot block phasing, then PostUpdate restores velocity for silky network sync!
                Player.Center = nextCenter;
                Player.velocity = Vector2.Zero;
                Player.fallStart = (int)(Player.position.Y / 16f);
            }
            else
            {
                // Remote ghost client interpolation: glide smoothly along last synced velocity vector
                // between PlayerControls packets (never freezing & teleport-jumping!).
                _ghostSmoothVel = Player.velocity;
                Vector2 remoteNext = Player.Center + _ghostSmoothVel;
                if (anchorWhoAmI >= 0 && anchorWhoAmI < Main.maxPlayers)
                {
                    Player anchor = Main.player[anchorWhoAmI];
                    if (anchor.active && !anchor.dead && !anchor.GetModPlayer<GraveboundPlayer>().isGhost)
                    {
                        Vector2 offset = remoteNext - anchor.Center;
                        float dist = offset.Length();
                        if (dist > tetherRadius && dist > 0.001f)
                            remoteNext = anchor.Center + offset * (tetherRadius / dist);
                    }
                }
                Player.velocity = Vector2.Zero;
                Player.Center = remoteNext;
            }
        }

        public override void PostUpdate()
        {
            if (isGhost)
            {
                // Restore real smooth velocity after Terraria's solid collision step so both
                // local PlayerControls sync AND remote extrapolation glide cleanly at 60fps!
                Player.velocity = _ghostSmoothVel;

                // Keep all UI inventories/chests/NPC dialogs strictly closed for ghosts
                Player.chest = -1;
                Player.sign = -1;
                Player.SetTalkNPC(-1);
                if (Player.whoAmI == Main.myPlayer)
                {
                    Main.playerInventory = false;
                    Main.npcChatText = "";
                    Main.SetNPCShopIndex(0);
                    Main.editChest = false;
                    Main.editSign = false;
                }

                // Re-enforce tether after any external movement so ghosts can never drift past 15 blocks
                if (Player.whoAmI == Main.myPlayer && anchorWhoAmI >= 0 && anchorWhoAmI < Main.maxPlayers)
                {
                    Player anchor = Main.player[anchorWhoAmI];
                    if (anchor.active && !anchor.dead && !anchor.GetModPlayer<GraveboundPlayer>().isGhost)
                    {
                        float tetherRadius = ModContent.GetInstance<GraveboundConfig>()?.GhostTetherRadius ?? 240f;
                        Vector2 offset = Player.Center - anchor.Center;
                        float dist = offset.Length();
                        if (dist > tetherRadius && dist > 0.001f)
                        {
                            Player.Center = anchor.Center + offset * (tetherRadius / dist);
                            Player.velocity = Vector2.Zero;
                        }
                    }
                }

                // Ensure ghosts emit soft ash-blue lantern light so they can scout dark caves/rooms
                Lighting.AddLight(Player.Center, 0.28f, 0.52f, 0.72f);

                // Subtle trailing spirit motes
                if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(4))
                {
                    Vector2 pos = Player.position + new Vector2(Main.rand.NextFloat(Player.width), Main.rand.NextFloat(Player.height));
                    Dust d = Dust.NewDustPerfect(pos, DustID.SpectreStaff, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(-1.1f, -0.2f)), 140, GhostTint, 0.9f);
                    d.noGravity = true;
                }

                // Spirit's Hum proximity aura for our anchor
                if (anchorWhoAmI >= 0 && anchorWhoAmI < Main.maxPlayers)
                {
                    Player anchor = Main.player[anchorWhoAmI];
                    var cfg = ModContent.GetInstance<GraveboundConfig>();
                    float humRadius = cfg?.SpiritsHumRadius ?? 200f;

                    if (anchor.active && !anchor.dead && !anchor.GetModPlayer<GraveboundPlayer>().isGhost)
                    {
                        if (Vector2.Distance(Player.Center, anchor.Center) <= humRadius)
                        {
                            anchor.AddBuff(ModContent.BuffType<SpiritsHum>(), 10);
                        }
                    }
                }

                // Allow Right-Click to drop a Ghost Lantern ping when not hovering UI,
                // then swallow mouseRight so no tile/object/NPC can ever react to it.
                if (Main.netMode != NetmodeID.Server &&
                    Player.whoAmI == Main.myPlayer &&
                    !Locked && Main.mouseRight && Main.mouseRightRelease &&
                    !Main.LocalPlayer.mouseInterface &&
                    _lanternCooldown <= 0)
                {
                    TryRequestDropLantern(Main.MouseWorld);
                    Main.mouseRight = false;
                }
            }
            else if (inHellPrison && Player.whoAmI == Main.myPlayer)
            {
                // Hard prison containment: Magic Mirrors, Recall Potions, or beds cannot bypass The Ashen Gaol.
                var sys = GraveboundSystem.Instance;
                if (sys != null && sys.PrisonGenerated && sys.PrisonTileBounds != Rectangle.Empty)
                {
                    Rectangle grace = sys.PrisonTileBounds;
                    grace.Inflate(3, 3);
                    int tx = (int)(Player.Center.X / 16f);
                    int ty = (int)(Player.Center.Y / 16f);
                    if (!grace.Contains(tx, ty))
                    {
                        Vector2 cellSpawn = sys.GetPrisonSpawnWorldPos();
                        Player.Teleport(cellSpawn, TeleportationStyleID.RodOfDiscord);
                        Player.velocity = Vector2.Zero;
                        Player.fallStart = (int)(Player.position.Y / 16f);
                        Main.NewText("Dark iron chains drag you back into The Ashen Gaol! Find The Black Chapel to escape.", new Color(255, 120, 68));
                    }
                }
            }

            // Living players can freely do everything — only right-clicking directly ON a ghost re-opens the decision popup!
            if (!isGhost && !Locked &&
                Main.netMode != NetmodeID.Server &&
                Player.whoAmI == Main.myPlayer &&
                Main.mouseRight && Main.mouseRightRelease &&
                !Player.mouseInterface)
            {
                Vector2 mw = Main.MouseWorld;
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    if (i == Player.whoAmI) continue;
                    Player g = Main.player[i];
                    if (!g.active || !g.GetModPlayer<GraveboundPlayer>().isGhost) continue;

                    Rectangle hit = g.Hitbox;
                    hit.Inflate(16, 16);
                    if (hit.Contains((int)mw.X, (int)mw.Y))
                    {
                        if (Main.netMode == NetmodeID.MultiplayerClient)
                        {
                            ModPacket pkt = Mod.GetPacket();
                            pkt.Write((byte)PacketType.RequestRepromptGhost);
                            pkt.Write((byte)i);
                            pkt.Send();
                        }
                        else
                        {
                            GhostUISystem.Instance?.ShowAnchorDecision(i, g.name);
                        }
                        break;
                    }
                }
            }
        }

        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (!isGhost || Locked || Player.whoAmI != Main.myPlayer)
                return;

            if (Gravebound.GhostLanternKeybind != null && Gravebound.GhostLanternKeybind.JustPressed && _lanternCooldown <= 0)
            {
                TryRequestDropLantern(Player.Center);
            }
        }

        private void TryRequestDropLantern(Vector2 targetWorldPos)
        {
            _lanternCooldown = 45; // 0.75s anti-spam
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket p = Mod.GetPacket();
                p.Write((byte)PacketType.RequestPlaceLantern);
                p.WriteVector2(targetWorldPos);
                p.Send();
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                GraveboundSystem.Instance?.ServerHandlePlaceLantern(Player.whoAmI, targetWorldPos);
            }
        }

        public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
        {
            // Ghosts can never die again.
            if (isGhost)
            {
                playSound = false;
                genDust = false;
                return false;
            }

            // Inside The Ashen Gaol (Hell Prison): never become a ghost again —
            // die normally and let OnRespawn() return you straight to the prison cell block!
            if (inHellPrison)
            {
                return true;
            }

            // Server told us to allow vanilla death (solo fallback edge case).
            if (ForceAllowNextVanillaDeath)
            {
                ForceAllowNextVanillaDeath = false;
                return true;
            }

            int activeCount = GraveboundSystem.GetActiveConnectedPlayerCount();

            // Solo player online: skip all ghost/underworld logic so vanilla respawn works normally.
            if (activeCount <= 1)
            {
                return true;
            }

            // Multiplayer (2+ active players): suppress vanilla death screen & respawn timer.
            playSound = false;
            genDust = false;
            Player.statLife = Math.Max(1, Player.statLifeMax2 / 2);
            Player.respawnTimer = 0;
            Player.dead = false;
            Player.immune = true;
            Player.immuneTime = 60;

            if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer && _deathRequestCooldown <= 0)
            {
                _deathRequestCooldown = 30;
                ModPacket packet = Mod.GetPacket();
                packet.Write((byte)PacketType.RequestEnterGhost);
                packet.WriteVector2(Player.Center);
                packet.Send();
            }
            else if (Main.netMode == NetmodeID.Server)
            {
                GraveboundSystem.Instance?.ServerHandlePlayerDeath(Player.whoAmI, Player.Center);
            }

            return false;
        }

        public override void UpdateDead()
        {
            // Safety guard: if a ghost somehow enters vanilla dead state, force out of it immediately.
            if (isGhost)
            {
                Player.dead = false;
                Player.respawnTimer = 0;
                Player.statLife = Math.Max(1, Player.statLifeMax2 / 2);
            }
        }

        public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable) => isGhost || Locked;

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => !isGhost;
        public override bool CanBeHitByProjectile(Projectile proj) => !isGhost;
        public override bool CanHitNPC(NPC target) => !isGhost;
        public override bool? CanHitNPCWithItem(Item item, NPC target) => isGhost ? false : null;
        public override bool? CanHitNPCWithProj(Projectile proj, NPC target) => isGhost ? false : null;
        public override bool CanHitPvp(Item item, Player target) => !isGhost && !target.GetModPlayer<GraveboundPlayer>().isGhost;
        public override bool CanHitPvpWithProj(Projectile proj, Player target) => !isGhost && !target.GetModPlayer<GraveboundPlayer>().isGhost;
        public override bool CanUseItem(Item item) => !isGhost && !Locked;

        public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
        {
            if (!DrawAsGhost)
                return;

            // Translucent ash-blue Wandering Spirit tint across all player layers
            drawInfo.colorArmorHead = ApplyGhostTint(drawInfo.colorArmorHead);
            drawInfo.colorArmorBody = ApplyGhostTint(drawInfo.colorArmorBody);
            drawInfo.colorArmorLegs = ApplyGhostTint(drawInfo.colorArmorLegs);
            drawInfo.colorBodySkin = ApplyGhostTint(drawInfo.colorBodySkin);
            drawInfo.colorEyeWhites = ApplyGhostTint(drawInfo.colorEyeWhites);
            drawInfo.colorEyes = new Color(185, 240, 255, 200);
            drawInfo.colorHair = ApplyGhostTint(drawInfo.colorHair);
            drawInfo.colorHead = ApplyGhostTint(drawInfo.colorHead);
            drawInfo.colorLegs = ApplyGhostTint(drawInfo.colorLegs);
            drawInfo.colorPants = ApplyGhostTint(drawInfo.colorPants);
            drawInfo.colorShirt = ApplyGhostTint(drawInfo.colorShirt);
            drawInfo.colorShoes = ApplyGhostTint(drawInfo.colorShoes);
            drawInfo.colorUnderShirt = ApplyGhostTint(drawInfo.colorUnderShirt);
            drawInfo.colorElectricity = GhostTint;
            drawInfo.colorMount = ApplyGhostTint(drawInfo.colorMount);
        }

        public override void TransformDrawData(ref PlayerDrawSet drawInfo)
        {
            if (!CinematicGhost.HasValue || CinematicOpacity >= 1f) return;
            for (int i = 0; i < drawInfo.DrawDataCache.Count; i++)
            {
                DrawData entry = drawInfo.DrawDataCache[i];
                entry.color *= CinematicOpacity;
                drawInfo.DrawDataCache[i] = entry;
            }
        }

        private static Color ApplyGhostTint(Color original)
        {
            float r = MathHelper.Lerp(original.R, 110f, 0.72f);
            float g = MathHelper.Lerp(original.G, 185f, 0.72f);
            float b = MathHelper.Lerp(original.B, 232f, 0.72f);
            return new Color((int)r, (int)g, (int)b, 105);
        }

        public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
        {
            if (CinematicGhost.HasValue) fullBright = true;
            if (DrawAsGhost)
            {
                r = 0.45f;
                g = 0.75f;
                b = 0.96f;
                a *= CinematicGhost.HasValue ? .85f : .58f;
                fullBright = true;
            }
        }

        /// <summary>
        /// Client-side helper executed after the server has persisted the player's inventory into ConfiscationVault.
        /// Equips tattered Burlap Prison Rags and a dull Copper Pickaxe so prisoners can mine Brimstone Ore.
        /// </summary>
        public static void LocalClearAndEquipPrisonRags()
        {
            Player p = Main.LocalPlayer;
            for (int i = 0; i < p.inventory.Length; i++) p.inventory[i].TurnToAir();
            for (int i = 0; i < p.armor.Length; i++) p.armor[i].TurnToAir();
            for (int i = 0; i < p.dye.Length; i++) p.dye[i].TurnToAir();
            p.mount?.Dismount(p);
            p.RemoveAllGrapplingHooks();
            for (int i = 0; i < p.miscEquips.Length; i++) p.miscEquips[i].TurnToAir();
            for (int i = 0; i < p.miscDyes.Length; i++) p.miscDyes[i].TurnToAir();

            // Equip Burlap Prison Rags in armor/vanity slots
            p.armor[0].SetDefaults(ModContent.ItemType<PrisonRagsHood>());
            p.armor[1].SetDefaults(ModContent.ItemType<PrisonRagsShirt>());
            p.armor[2].SetDefaults(ModContent.ItemType<PrisonRagsPants>());

            // Give starter mining pick so player can mine Brimstone Ore immediately
            p.inventory[0].SetDefaults(ItemID.CopperPickaxe);

            SyncEquipment(p);
        }

        private static void SyncEquipment(Player p)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) return;
            void Sync(Item[] items, int first)
            {
                for (int i = 0; i < items.Length; ++i)
                    NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, p.whoAmI, first + i, items[i].prefix);
            }
            Sync(p.inventory, PlayerItemSlotID.Inventory0);
            Sync(p.armor, PlayerItemSlotID.Armor0);
            Sync(p.dye, PlayerItemSlotID.Dye0);
            Sync(p.miscEquips, PlayerItemSlotID.Misc0);
            Sync(p.miscDyes, PlayerItemSlotID.MiscDye0);
        }

        /// <summary>
        /// Client-side restoration helper called when unlocking the Confiscation Vault.
        /// Any item colliding with an occupied slot is spilled safely at the player's feet — never deleted.
        /// </summary>
        public static void LocalApplyRestoredInventory(List<(int slotType, int slotIndex, Item item)> entries)
        {
            Player p = Main.LocalPlayer;
            foreach (var (slotType, slotIndex, item) in entries)
            {
                if (item == null || item.IsAir) continue;

                switch (slotType)
                {
                    case 0: // main inventory / hotbar / coins / ammo
                        if (slotIndex >= 0 && slotIndex < p.inventory.Length && p.inventory[slotIndex].IsAir)
                            p.inventory[slotIndex] = item;
                        else
                            PlaceOrDrop(p, item);
                        break;

                    case 1: // armor / accessories / vanity
                        if (slotIndex >= 0 && slotIndex < p.armor.Length)
                        {
                            Item existing = p.armor[slotIndex].Clone();
                            p.armor[slotIndex] = item;
                            if (!existing.IsAir && !IsPrisonRag(existing.type))
                                PlaceOrDrop(p, existing);
                        }
                        else
                            PlaceOrDrop(p, item);
                        break;

                    case 2: // dyes
                        if (slotIndex >= 0 && slotIndex < p.dye.Length && p.dye[slotIndex].IsAir)
                            p.dye[slotIndex] = item;
                        else
                            PlaceOrDrop(p, item);
                        break;

                    case 3: // light pet, pet, minecart, mount, grappling hook
                    case 4: // corresponding dyes
                        Item[] slots = slotType == 3 ? p.miscEquips : p.miscDyes;
                        if (slotIndex >= 0 && slotIndex < slots.Length && slots[slotIndex].IsAir)
                            slots[slotIndex] = item;
                        else
                            PlaceOrDrop(p, item);
                        break;

                    default:
                        PlaceOrDrop(p, item);
                        break;
                }
            }

            SyncEquipment(p);
            SoundEngine.PlaySound(SoundID.Unlock, p.Center);
            Main.NewText("Your confiscated gear has been restored from the Vault!", new Color(255, 215, 110));
        }

        private static bool IsPrisonRag(int type)
        {
            return type == ModContent.ItemType<PrisonRagsHood>()
                || type == ModContent.ItemType<PrisonRagsShirt>()
                || type == ModContent.ItemType<PrisonRagsPants>();
        }

        private static void PlaceOrDrop(Player p, Item item)
        {
            for (int i = 0; i < 50; i++)
            {
                if (p.inventory[i].IsAir)
                {
                    p.inventory[i] = item;
                    return;
                }
            }
            p.QuickSpawnItem(p.GetSource_Misc("GraveboundVaultRestore"), item, item.stack);
        }
    }
}
