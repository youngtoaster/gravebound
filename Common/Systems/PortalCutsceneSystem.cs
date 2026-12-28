using System;
using System.Collections.Generic;
using Gravebound.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace Gravebound.Common.Systems
{
    public enum CutsceneMode : byte
    {
        PortalDrag = 0,
        PentagramBeam = 1,
        Resurrection = 2
    }

    public class DraggedGhostVisual
    {
        public byte WhoAmI;
        public string Name;
        public Vector2 StartOffset;
        public float GrabDelay;
        public bool DidGrabImpact;
    }

    /// <summary>
    /// Full-screen edge-to-edge cinematic cutscene suite rendered strictly in raw viewport pixels
    /// (Matrix.Identity over GraphicsDevice.Viewport) with letterbox cinema bars, expanding rune shockwaves,
    /// whipping Hellfire chains, counter-rotating double pentagrams, beam spirals, and unfolding celestial wings!
    /// </summary>
    [Autoload(Side = ModSide.Client)]
    public class PortalCutsceneSystem : ModSystem
    {
        public static PortalCutsceneSystem Instance { get; private set; }

        public bool IsPlaying { get; private set; }
        public CutsceneMode CurrentMode { get; private set; }
        public bool ShouldLockControls => IsPlaying && _elapsed < (CurrentMode == CutsceneMode.Resurrection ? 5.2f : 5.75f);

        private float _elapsed;
        private float _totalDuration = 6.80f;
        private bool _playedSlamSound;
        private bool _playedBellSound;
        private bool _playedWakeSound;
        private bool _playedTransformFlash;
        private bool _playedLandingRipple;
        private bool _playedPortalBurst;
        private float _grabFlashAlpha;

        private readonly List<DraggedGhostVisual> _dragged = new();
        private readonly List<EmberSpark> _embers = new();
        private readonly List<ShockwaveRing> _shockwaves = new();

        private Asset<Texture2D> _portalTex;
        private Asset<Texture2D> _glowTex;
        private Asset<Texture2D> _pentagramTex;
        private Asset<Texture2D> _heavenGlowTex;
        private Asset<Texture2D> _handOpenTex;
        private Asset<Texture2D> _handGrabTex;
        private Asset<Texture2D> _armSegTex;
        private Asset<Texture2D> _wingsTex;
        private Asset<Texture2D> _shockwaveTex;
        private Asset<Texture2D> _chainTex;

        private struct EmberSpark
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Life;
            public float MaxLife;
            public Color Color;
            public float Size;
        }

        private struct ShockwaveRing
        {
            public Vector2 Center;
            public float Life;
            public float MaxLife;
            public float StartScale;
            public float EndScale;
            public float AspectY;
            public Color Color;
            public float RotSpeed;
        }

        public override void Load()
        {
            Instance = this;
            _portalTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/HellPortal");
            _glowTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/PortalGlow");
            _pentagramTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/HellPentagram");
            _heavenGlowTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/HeavenGlow");
            _handOpenTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/DemonHandOpen");
            _handGrabTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/DemonHandGrab");
            _armSegTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/DemonArmSegment");
            _wingsTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/CelestialWings");
            _shockwaveTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/SoulShockwave");
            _chainTex = ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/HellChains");
        }

        public override void Unload()
        {
            _portalTex = null;
            _glowTex = null;
            _pentagramTex = null;
            _heavenGlowTex = null;
            _handOpenTex = null;
            _handGrabTex = null;
            _armSegTex = null;
            _wingsTex = null;
            _shockwaveTex = null;
            _chainTex = null;
            Instance = null;
        }

        public void StartCutscene(List<(byte whoAmI, string name)> victims, CutsceneMode mode = CutsceneMode.PortalDrag)
        {
            _dragged.Clear();
            _embers.Clear();
            _shockwaves.Clear();
            CurrentMode = mode;

            float s = GetResScale();
            int count = Math.Max(1, victims.Count);

            for (int i = 0; i < count; i++)
            {
                (byte whoAmI, string name) v = i < victims.Count
                    ? victims[i]
                    : ((byte)Main.myPlayer, Main.LocalPlayer?.name ?? "Spirit");

                Vector2 offset;
                if (mode == CutsceneMode.PortalDrag)
                {
                    if (count == 1)
                    {
                        offset = new Vector2(290f * s, 12f * s);
                    }
                    else
                    {
                        bool rightSide = (i % 2 == 0);
                        int lane = i / 2;
                        float x = (rightSide ? 1f : -1f) * ((255f + lane * 55f) * s);
                        float y = MathHelper.Lerp(-95f, 95f, count <= 2 ? 0.5f : (i / (float)(count - 1))) * s;
                        offset = new Vector2(x, y);
                    }
                }
                else
                {
                    float spread = count == 1 ? 0f : MathHelper.Lerp(-120f, 120f, i / (float)(count - 1)) * s;
                    offset = new Vector2(spread, 0f);
                }

                _dragged.Add(new DraggedGhostVisual
                {
                    WhoAmI = v.whoAmI,
                    Name = v.name,
                    StartOffset = offset,
                    GrabDelay = i * 0.14f,
                    DidGrabImpact = false
                });
            }

            _elapsed = 0f;
            _totalDuration = mode == CutsceneMode.Resurrection ? 6.20f : 6.80f;
            _grabFlashAlpha = 0f;
            _playedSlamSound = false;
            _playedBellSound = false;
            _playedWakeSound = false;
            _playedTransformFlash = false;
            _playedLandingRipple = false;
            _playedPortalBurst = false;
            IsPlaying = true;

            if (mode == CutsceneMode.Resurrection)
            {
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.95f, Pitch = 0.15f });
            }
            else if (mode == CutsceneMode.PentagramBeam)
            {
                SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.9f, Pitch = -0.35f });
                SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.85f, Pitch = -0.55f });
            }
            else
            {
                SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.85f, Pitch = -0.65f });
                SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.85f, Pitch = -0.52f });
            }
        }

        private static float GetResScale() => MathHelper.Clamp(Main.screenHeight / 1080f, 0.72f, 1.45f);

        private static (int vw, int vh) GetViewportSize()
        {
            int vw = Main.instance?.GraphicsDevice != null ? Math.Max(Main.screenWidth, Main.instance.GraphicsDevice.Viewport.Width) : Main.screenWidth;
            int vh = Main.instance?.GraphicsDevice != null ? Math.Max(Main.screenHeight, Main.instance.GraphicsDevice.Viewport.Height) : Main.screenHeight;
            return (vw, vh);
        }

        private void SpawnShockwave(Vector2 center, float startScale, float endScale, float maxLife, float aspectY, Color color, float rotSpeed = 1.6f)
        {
            _shockwaves.Add(new ShockwaveRing
            {
                Center = center,
                Life = 0f,
                MaxLife = maxLife,
                StartScale = startScale,
                EndScale = endScale,
                AspectY = aspectY,
                Color = color,
                RotSpeed = rotSpeed
            });
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (!IsPlaying) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _elapsed += dt;
            if (_grabFlashAlpha > 0f)
                _grabFlashAlpha = Math.Max(0f, _grabFlashAlpha - dt * 2.4f);

            var (vw, vh) = GetViewportSize();
            float s = GetResScale();

            // Update shockwave rings
            for (int i = _shockwaves.Count - 1; i >= 0; i--)
            {
                var sw = _shockwaves[i];
                sw.Life += dt;
                if (sw.Life >= sw.MaxLife) _shockwaves.RemoveAt(i);
                else _shockwaves[i] = sw;
            }

            // Ambient particle emitters per mode
            if (CurrentMode == CutsceneMode.PortalDrag && _elapsed < 3.65f && _embers.Count < 140)
            {
                Vector2 pc = new(_dragged.Count == 1 ? vw * 0.36f : vw * 0.50f, vh * 0.50f);
                if (!_playedPortalBurst && _elapsed > 0.25f)
                {
                    _playedPortalBurst = true;
                    SpawnShockwave(pc, 0.2f * s, 2.5f * s, 0.85f, 1.15f, new Color(255, 118, 42), 2.1f);
                }

                Vector2 dir = Main.rand.NextVector2CircularEdge(1f, 1.35f);
                _embers.Add(new EmberSpark
                {
                    Pos = pc + dir * Main.rand.NextFloat(30f, 155f) * s,
                    Vel = dir * Main.rand.NextFloat(55f, 220f) * s + new Vector2(0f, -45f * s),
                    Life = 0f,
                    MaxLife = Main.rand.NextFloat(0.45f, 1.05f),
                    Color = Main.rand.NextBool(3) ? new Color(255, 224, 112) : new Color(255, 86, 28),
                    Size = Main.rand.NextFloat(4f, 10f) * s
                });
            }
            else if (CurrentMode == CutsceneMode.PentagramBeam && _elapsed < 3.45f && _embers.Count < 150)
            {
                Vector2 ground = new(vw * 0.5f, vh * 0.72f);
                float rx = Main.rand.NextFloat(-190f, 190f) * s;
                _embers.Add(new EmberSpark
                {
                    Pos = ground + new Vector2(rx, Main.rand.NextFloat(-25f, 25f) * s),
                    Vel = new Vector2(-rx * 0.35f, -Main.rand.NextFloat(180f, 480f) * s),
                    Life = 0f,
                    MaxLife = Main.rand.NextFloat(0.4f, 0.95f),
                    Color = Main.rand.NextBool(2) ? new Color(255, 212, 74) : new Color(255, 62, 26),
                    Size = Main.rand.NextFloat(4f, 11f) * s
                });
            }
            else if (CurrentMode == CutsceneMode.Resurrection && _elapsed < 5.5f && _embers.Count < 150)
            {
                Vector2 basePos = new(vw * 0.5f + Main.rand.NextFloat(-220f, 220f) * s, vh * 0.80f);
                _embers.Add(new EmberSpark
                {
                    Pos = basePos,
                    Vel = new Vector2(Main.rand.NextFloat(-36f, 36f) * s, -Main.rand.NextFloat(100f, 260f) * s),
                    Life = 0f,
                    MaxLife = Main.rand.NextFloat(0.6f, 1.35f),
                    Color = _elapsed < 2.60f ? new Color(145, 232, 255) : new Color(255, 236, 148),
                    Size = Main.rand.NextFloat(4f, 10f) * s
                });
            }

            for (int i = _embers.Count - 1; i >= 0; i--)
            {
                var e = _embers[i];
                e.Life += dt;
                e.Pos += e.Vel * dt;
                e.Vel *= 0.958f;
                if (e.Life >= e.MaxLife) _embers.RemoveAt(i);
                else _embers[i] = e;
            }

            // Sound & shockwave beats
            if (CurrentMode == CutsceneMode.Resurrection)
            {
                if (!_playedTransformFlash && _elapsed >= 2.55f)
                {
                    _playedTransformFlash = true;
                    _grabFlashAlpha = 1.0f;
                    Vector2 sky = new(vw * 0.50f, vh * 0.28f);
                    SpawnShockwave(sky, 0.25f * s, 3.2f * s, 0.95f, 1.0f, new Color(255, 238, 150), 2.4f);
                    SpawnShockwave(sky, 0.15f * s, 2.2f * s, 0.72f, 1.0f, new Color(140, 232, 255), -2.8f);
                    SpawnBurst(sky, s, new Color(255, 240, 155), new Color(165, 238, 255), 52);
                    SoundEngine.PlaySound(SoundID.Item4 with { Volume = 1.0f, Pitch = 0.05f });
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.95f, Pitch = 0.35f });
                }
                if (!_playedLandingRipple && _elapsed >= 5.15f)
                {
                    _playedLandingRipple = true;
                    Vector2 ground = new(vw * 0.50f, vh * 0.72f);
                    SpawnShockwave(ground, 0.25f * s, 2.1f * s, 0.75f, 0.36f, new Color(255, 224, 128), 1.4f);
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f, Pitch = 0.0f });
                }
            }
            else
            {
                if (!_playedSlamSound && _elapsed >= 3.55f)
                {
                    _playedSlamSound = true;
                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.95f, Pitch = -0.5f });
                }
                if (!_playedBellSound && _elapsed >= 3.85f)
                {
                    _playedBellSound = true;
                    SoundEngine.PlaySound(SoundID.Item35 with { Volume = 1.0f, Pitch = -0.78f });
                }
                if (!_playedWakeSound && _elapsed >= 4.55f)
                {
                    _playedWakeSound = true;
                    SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.6f, Pitch = -0.35f });
                }
            }

            if (_elapsed >= _totalDuration)
            {
                IsPlaying = false;
                _dragged.Clear();
                _embers.Clear();
                _shockwaves.Clear();
            }
        }

        public override void ModifyScreenPosition()
        {
            if (!IsPlaying) return;

            float shake = 0f;
            if (CurrentMode == CutsceneMode.Resurrection)
            {
                if (_elapsed > 2.3f && _elapsed < 3.1f)
                    shake = _grabFlashAlpha * 11f;
            }
            else
            {
                if (_elapsed < 1.15f)
                    shake = MathHelper.Lerp(2f, 7f, _elapsed / 1.15f);
                else if (_elapsed < 3.55f)
                    shake = MathHelper.Lerp(7f, 16f, (_elapsed - 1.15f) / 2.4f);
                else if (_elapsed < 4.1f)
                    shake = MathHelper.Lerp(16f, 0f, (_elapsed - 3.55f) / 0.55f);
                shake += _grabFlashAlpha * 15f;
            }

            if (shake > 0.1f)
                Main.screenPosition += Main.rand.NextVector2Circular(shake, shake);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (!IsPlaying) return;

            layers.Add(new LegacyGameInterfaceLayer(
                "Gravebound: PortalDragCutscene",
                delegate
                {
                    SpriteBatch sb = Main.spriteBatch;
                    sb.End();
                    sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                        DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

                    try
                    {
                        if (CurrentMode == CutsceneMode.PentagramBeam)
                            DrawPentagramBeamCutscene(sb);
                        else if (CurrentMode == CutsceneMode.Resurrection)
                            DrawResurrectionCutscene(sb);
                        else
                            DrawPortalDragCutscene(sb);
                    }
                    finally
                    {
                        sb.End();
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                            DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
                    }
                    return true;
                },
                InterfaceScaleType.UI));
        }

        #region Cutscene 1: Hellfire Portal + Whipping Chains + Demon Hand Grab

        private void DrawPortalDragCutscene(SpriteBatch sb)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            var (vw, vh) = GetViewportSize();
            float s = GetResScale();
            bool singleVictim = _dragged.Count == 1;
            Vector2 portalCenter = new(singleVictim ? vw * 0.36f : vw * 0.50f, vh * 0.50f);

            if (_elapsed < 3.65f)
            {
                float openPct = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(_elapsed / 0.90f, 0f, 1f));
                float closePct = _elapsed > 3.22f ? MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((_elapsed - 3.22f) / 0.43f, 0f, 1f)) : 0f;
                float portalScale = MathHelper.Lerp(0.06f, 1.0f, openPct) * (1f - closePct * 0.92f) * (1.16f * s);

                // Layered atmospheric backdrop + crimson lower haze
                sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(8, 3, 7) * MathHelper.Lerp(0.62f, 0.96f, openPct));
                sb.Draw(px, new Rectangle(0, (int)(vh * 0.62f), vw, (int)(vh * 0.38f)), new Color(96, 22, 14) * (0.22f * openPct));

                // Smooth radial fiery aura
                Texture2D glowTex = _glowTex?.Value;
                if (glowTex != null && portalScale > 0.1f)
                {
                    float pulse = 0.92f + 0.08f * (float)Math.Sin(_elapsed * 9.5f);
                    sb.Draw(glowTex, portalCenter, null, Color.White * openPct,
                        0f, glowTex.Size() * 0.5f, portalScale * 2.75f * pulse, SpriteEffects.None, 0f);
                }

                // Counter-rotating subtle energy ring framing the portal stone arch
                Texture2D ringTex = _shockwaveTex?.Value;
                if (ringTex != null && portalScale > 0.2f)
                {
                    sb.Draw(ringTex, portalCenter, null, new Color(255, 118, 38) * (0.38f * openPct),
                        _elapsed * 1.1f, ringTex.Size() * 0.5f, new Vector2(1.45f, 1.85f) * portalScale * 0.85f, SpriteEffects.None, 0f);
                }

                // Whipping Hellfire chains shooting outward diagonally from the portal edges!
                Texture2D chainTex = _chainTex?.Value;
                if (chainTex != null && _elapsed > 0.5f)
                {
                    float chainOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((_elapsed - 0.5f) / 0.55f, 0f, 1f)) * (1f - closePct);
                    DrawTiledChain(sb, chainTex, portalCenter + new Vector2(-115f * s, -125f * s), portalCenter + new Vector2(-340f * s * chainOut, -220f * s * chainOut), s * 0.8f);
                    DrawTiledChain(sb, chainTex, portalCenter + new Vector2(115f * s, -125f * s), portalCenter + new Vector2(360f * s * chainOut, -210f * s * chainOut), s * 0.8f);
                    DrawTiledChain(sb, chainTex, portalCenter + new Vector2(-115f * s, 125f * s), portalCenter + new Vector2(-340f * s * chainOut, 210f * s * chainOut), s * 0.8f);
                    DrawTiledChain(sb, chainTex, portalCenter + new Vector2(115f * s, 125f * s), portalCenter + new Vector2(360f * s * chainOut, 210f * s * chainOut), s * 0.8f);
                }

                // Crisp high-detail Hellfire Portal sprite
                Texture2D pTex = _portalTex?.Value;
                if (pTex != null && portalScale > 0.02f)
                {
                    float wobble = 1f + 0.024f * (float)Math.Sin(_elapsed * 8.5f);
                    sb.Draw(pTex, portalCenter, null, Color.White,
                        0f, pTex.Size() * 0.5f, portalScale * wobble, SpriteEffects.None, 0f);
                }

                var activeDraws = new List<(DraggedGhostVisual g, Vector2 armOrigin, Vector2 gripCenter, float tilt, bool grabbing, bool showPlayer, bool showArm, bool leftSide, float dragPct, Vector2 prevPos1, Vector2 prevPos2)>();

                foreach (var ghost in _dragged)
                {
                    float localT = _elapsed - 0.90f - ghost.GrabDelay;
                    bool leftSide = ghost.StartOffset.X < 0f;
                    Vector2 startPos = portalCenter + ghost.StartOffset;
                    Vector2 armOrigin = portalCenter + new Vector2(leftSide ? -10f * s : 10f * s, ghost.StartOffset.Y * 0.18f);

                    Vector2 gripPos = startPos + new Vector2(
                        (float)Math.Sin(_elapsed * 6.5f + ghost.WhoAmI) * 5f * s,
                        (float)Math.Cos(_elapsed * 5.2f + ghost.WhoAmI) * 6f * s);
                    Vector2 prev1 = gripPos;
                    Vector2 prev2 = gripPos;

                    float tilt = 0f;
                    bool grabbing = false;
                    bool showPlayer = _elapsed < 3.48f;
                    bool showArm = localT > 0f;
                    float dragPct = 0f;

                    if (localT >= 0f && localT < 0.50f)
                    {
                        // Smooth anticipation lunge curve!
                        float reach = MathHelper.SmoothStep(0f, 1f, localT / 0.50f);
                        gripPos = Vector2.Lerp(armOrigin, gripPos, reach);
                    }
                    else if (localT >= 0.50f && localT < 0.78f)
                    {
                        grabbing = true;
                        tilt = leftSide ? -0.22f : 0.22f;
                        if (!ghost.DidGrabImpact)
                        {
                            ghost.DidGrabImpact = true;
                            _grabFlashAlpha = 0.92f;
                            SpawnShockwave(gripPos, 0.2f * s, 1.85f * s, 0.55f, 1.0f, new Color(255, 196, 86), 3.4f);
                            SpawnBurst(gripPos, s, new Color(165, 238, 255), new Color(255, 198, 72), 40);
                            SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = 0.9f, Pitch = -0.62f });
                            SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.75f, Pitch = 0.12f });
                        }
                    }
                    else if (localT >= 0.78f)
                    {
                        grabbing = true;
                        dragPct = MathHelper.Clamp((localT - 0.78f) / 1.40f, 0f, 1f);
                        float eased = dragPct * dragPct * 0.80f + dragPct * 0.20f;
                        gripPos = Vector2.Lerp(startPos, armOrigin, eased);
                        prev1 = Vector2.Lerp(startPos, armOrigin, Math.Max(0f, eased - 0.09f));
                        prev2 = Vector2.Lerp(startPos, armOrigin, Math.Max(0f, eased - 0.18f));
                        tilt = (leftSide ? -1f : 1f) * MathHelper.Lerp(0.22f, 0.92f, eased);
                        if (dragPct >= 0.94f) showPlayer = false;
                    }

                    activeDraws.Add((ghost, armOrigin, gripPos, tilt, grabbing, showPlayer, showArm, leftSide, dragPct, prev1, prev2));
                }

                Texture2D segTex = _armSegTex?.Value;
                if (segTex != null)
                {
                    foreach (var d in activeDraws)
                        if (d.showArm) DrawHorizontalArm(sb, segTex, d.armOrigin, d.gripCenter, d.leftSide, s);
                }

                // Render REAL player ghost + trailing spirit afterimages during drag!
                sb.End();
                Matrix invGameView = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
                foreach (var d in activeDraws)
                {
                    if (!d.showPlayer) continue;
                    if (d.dragPct > 0.05f)
                    {
                        DrawRealPlayerAtScreenPos(d.g.WhoAmI, d.prevPos2, invGameView, d.tilt * 0.85f, forceGhostTint: true);
                        DrawRealPlayerAtScreenPos(d.g.WhoAmI, d.prevPos1, invGameView, d.tilt * 0.92f, forceGhostTint: true);
                    }
                    DrawRealPlayerAtScreenPos(d.g.WhoAmI, d.gripCenter, invGameView, d.tilt, forceGhostTint: true);
                }
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

                Texture2D openTex = _handOpenTex?.Value;
                Texture2D grabTex = _handGrabTex?.Value;
                foreach (var d in activeDraws)
                {
                    if (!d.showArm) continue;
                    Texture2D claw = d.grabbing ? grabTex : openTex;
                    if (claw == null) continue;

                    float handScale = (d.grabbing ? MathHelper.Lerp(0.50f, 0.36f, d.dragPct) : 0.48f) * s;
                    SpriteEffects fx = d.leftSide ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                    float originX = d.leftSide ? claw.Width * 0.25f : claw.Width * 0.75f;
                    sb.Draw(claw, d.gripCenter, null, Color.White, 0f, new Vector2(originX, claw.Height * 0.48f), handScale, fx, 0f);

                    if (d.showPlayer && d.dragPct < 0.75f && !string.IsNullOrEmpty(d.g.Name))
                    {
                        var nf = FontAssets.MouseText.Value;
                        Vector2 ns = nf.MeasureString(d.g.Name);
                        Utils.DrawBorderStringFourWay(sb, nf, d.g.Name,
                            d.gripCenter.X - ns.X * 0.5f * s, d.gripCenter.Y - 48f * s,
                            new Color(185, 240, 255), Color.Black, Vector2.Zero, s);
                    }
                }

                DrawShockwaves(sb);
                DrawEmbers(sb, px);
                DrawLetterboxBars(sb, px, vw, vh, s, openPct * (1f - closePct * 0.5f));

                if (_grabFlashAlpha > 0f)
                    sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(255, 165, 92) * (_grabFlashAlpha * 0.34f));

                if (_elapsed > 0.65f && _elapsed < 3.45f)
                {
                    DrawBannerText(sb, vw, vh - 102f * s,
                        _dragged.Count > 1 ? "THE ABYSS CLAIMS ALL SOULS..." : "SEIZED BY THE ASHEN GAOL...",
                        new Color(255, 146, 72), 0.65f * s);
                }
            }
            else
            {
                DrawPrisonWakeup(sb, px, vw, vh, s);
            }
        }

        #endregion

        #region Cutscene 2: Counter-Rotating Double Pentagram + Spiraling Beam + Chains

        private void DrawPentagramBeamCutscene(SpriteBatch sb)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            var (vw, vh) = GetViewportSize();
            float s = GetResScale();
            Vector2 groundCenter = new(vw * 0.50f, vh * 0.72f);

            if (_elapsed < 3.65f)
            {
                float openPct = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(_elapsed / 0.85f, 0f, 1f));
                sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(10, 3, 6) * MathHelper.Lerp(0.58f, 0.96f, openPct));
                sb.Draw(px, new Rectangle(0, (int)(vh * 0.55f), vw, (int)(vh * 0.45f)), new Color(115, 24, 14) * (0.28f * openPct));

                // Whipping diagonal Hellfire chains anchoring the ritual ground seal!
                Texture2D chainTex = _chainTex?.Value;
                if (chainTex != null && _elapsed > 0.6f)
                {
                    float cOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((_elapsed - 0.6f) / 0.5f, 0f, 1f));
                    DrawTiledChain(sb, chainTex, groundCenter + new Vector2(-240f * s, -40f * s), groundCenter + new Vector2(-420f * s * cOut, -200f * s * cOut), s * 0.75f);
                    DrawTiledChain(sb, chainTex, groundCenter + new Vector2(240f * s, -40f * s), groundCenter + new Vector2(420f * s * cOut, -200f * s * cOut), s * 0.75f);
                }

                if (_elapsed >= 1.05f)
                {
                    float beamIn = MathHelper.Clamp((_elapsed - 1.05f) / 0.32f, 0f, 1f);
                    float beamOut = _elapsed > 3.25f ? MathHelper.Clamp((_elapsed - 3.25f) / 0.4f, 0f, 1f) : 0f;
                    float beamW = (210f * s) * beamIn * (1f - beamOut * 0.85f) * (0.94f + 0.06f * (float)Math.Sin(_elapsed * 24f));

                    if (!(_dragged.Count > 0 && _dragged[0].DidGrabImpact))
                    {
                        if (_dragged.Count > 0) _dragged[0].DidGrabImpact = true;
                        _grabFlashAlpha = 0.94f;
                        SpawnShockwave(groundCenter, 0.3f * s, 3.0f * s, 0.85f, 0.38f, new Color(255, 198, 66), 2.2f);
                        SpawnShockwave(groundCenter, 0.2f * s, 2.2f * s, 0.65f, 0.38f, new Color(255, 86, 32), -2.8f);
                        SpawnBurst(groundCenter, s, new Color(255, 200, 68), new Color(255, 68, 28), 52);
                        SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.95f, Pitch = -0.35f });
                    }

                    // Multi-layered roaring vertical beam
                    sb.Draw(px, new Rectangle((int)(groundCenter.X - beamW * 1.05f), 0, (int)(beamW * 2.1f), (int)groundCenter.Y + 42), new Color(200, 38, 18) * 0.32f);
                    sb.Draw(px, new Rectangle((int)(groundCenter.X - beamW * 0.56f), 0, (int)(beamW * 1.12f), (int)groundCenter.Y + 28), new Color(255, 126, 32) * 0.68f);
                    sb.Draw(px, new Rectangle((int)(groundCenter.X - beamW * 0.22f), 0, (int)(beamW * 0.44f), (int)groundCenter.Y + 16), new Color(255, 240, 175) * 0.95f);

                    // Swirling energy spiral bands curling around the vertical pillar!
                    for (int sp = 0; sp < 14; sp++)
                    {
                        float p = (sp / 14f + _elapsed * 0.9f) % 1f;
                        float sy = p * groundCenter.Y;
                        float sx = groundCenter.X + (float)Math.Sin(p * MathHelper.TwoPi * 3f + _elapsed * 10f) * (beamW * 0.68f);
                        sb.Draw(px, new Rectangle((int)sx - 6, (int)sy - 4, 12, 8), new Color(255, 224, 118) * 0.85f);
                    }
                }

                Texture2D glowTex = _glowTex?.Value;
                if (glowTex != null)
                {
                    sb.Draw(glowTex, groundCenter, null, Color.White * openPct, 0f,
                        glowTex.Size() * 0.5f, new Vector2(3.1f * s, 1.15f * s), SpriteEffects.None, 0f);
                }

                // Counter-rotating DOUBLE Pentagram ground rings in perspective!
                Texture2D pentTex = _pentagramTex?.Value;
                if (pentTex != null)
                {
                    float pScale = (1.32f * s) * openPct;
                    sb.Draw(pentTex, groundCenter, null, Color.White * 0.95f, _elapsed * 0.85f,
                        pentTex.Size() * 0.5f, new Vector2(pScale, pScale * 0.42f), SpriteEffects.None, 0f);
                    sb.Draw(pentTex, groundCenter, null, new Color(255, 212, 112) * 0.65f, -_elapsed * 1.45f,
                        pentTex.Size() * 0.5f, new Vector2(pScale * 0.68f, pScale * 0.28f), SpriteEffects.None, 0f);
                }

                // Pull REAL ghost player straight down with trailing soul afterimages!
                sb.End();
                Matrix invGameView = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
                foreach (var g in _dragged)
                {
                    float pull = _elapsed < 1.25f ? 0f : MathHelper.Clamp((_elapsed - 1.25f) / 1.95f, 0f, 1f);
                    if (pull >= 0.96f) continue;

                    float eased = pull * pull;
                    Vector2 start = new(vw * 0.50f + g.StartOffset.X, vh * 0.26f);
                    Vector2 cur = Vector2.Lerp(start, groundCenter, eased);
                    cur.X += (float)Math.Sin(_elapsed * 14f + g.WhoAmI) * (1f - eased) * 14f * s;
                    float tilt = (float)Math.Sin(_elapsed * 10f) * 0.25f + eased * 1.5f;

                    if (pull > 0.05f)
                    {
                        Vector2 p1 = Vector2.Lerp(start, groundCenter, Math.Max(0f, eased - 0.10f));
                        DrawRealPlayerAtScreenPos(g.WhoAmI, p1, invGameView, tilt * 0.8f, forceGhostTint: true);
                    }
                    DrawRealPlayerAtScreenPos(g.WhoAmI, cur, invGameView, tilt, forceGhostTint: true);
                }
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

                DrawShockwaves(sb);
                DrawEmbers(sb, px);
                DrawLetterboxBars(sb, px, vw, vh, s, openPct);

                if (_grabFlashAlpha > 0f)
                    sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(255, 165, 70) * (_grabFlashAlpha * 0.35f));

                if (_elapsed > 0.5f && _elapsed < 3.45f)
                    DrawBannerText(sb, vw, vh - 96f * s, "SEALED BY THE PENTAGRAM!", new Color(255, 198, 72), 0.65f * s);
            }
            else
            {
                DrawPrisonWakeup(sb, px, vw, vh, s);
            }
        }

        #endregion

        #region Cutscene 3: Celestial Wings Ascension -> Supernova Flash -> Living Descent

        private void DrawResurrectionCutscene(SpriteBatch sb)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            var (vw, vh) = GetViewportSize();
            float s = GetResScale();

            Vector2 groundPos = new(vw * 0.50f, vh * 0.72f);
            Vector2 skyPos = new(vw * 0.50f, vh * 0.28f);

            float barPct = _elapsed < 0.6f ? _elapsed / 0.6f : (_elapsed > 5.4f ? (6.2f - _elapsed) / 0.8f : 1f);
            float bgAlpha = barPct * 0.80f;
            sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(8, 16, 30) * bgAlpha);

            Vector2 curPos;
            bool showAsGhost;
            float wingOpen;
            if (_elapsed < 2.25f)
            {
                float t = MathHelper.SmoothStep(0f, 1f, _elapsed / 2.25f);
                curPos = Vector2.Lerp(groundPos, skyPos, t);
                curPos.X += (float)Math.Sin(_elapsed * 3.5f) * 14f * s;
                showAsGhost = true;
                wingOpen = MathHelper.SmoothStep(0.15f, 1.0f, _elapsed / 1.4f);
            }
            else if (_elapsed < 3.05f)
            {
                curPos = skyPos + new Vector2(0f, (float)Math.Sin(_elapsed * 6f) * 6f * s);
                showAsGhost = _elapsed < 2.60f;
                wingOpen = 1.15f;
            }
            else
            {
                float t = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((_elapsed - 3.05f) / 2.15f, 0f, 1f));
                curPos = Vector2.Lerp(skyPos, groundPos, t);
                showAsGhost = false;
                wingOpen = MathHelper.Lerp(1.1f, 0.25f, t);
            }

            // Heavenly golden-cyan radial halo & light pillar
            Texture2D hGlow = _heavenGlowTex?.Value;
            if (hGlow != null)
            {
                float haloScale = _elapsed < 2.6f
                    ? MathHelper.Lerp(0.8f, 2.5f, _elapsed / 2.6f) * s
                    : MathHelper.Lerp(3.6f, 1.1f, MathHelper.Clamp((_elapsed - 2.6f) / 2.8f, 0f, 1f)) * s;
                sb.Draw(hGlow, curPos, null, Color.White * (showAsGhost ? 0.68f : 0.92f), 0f,
                    hGlow.Size() * 0.5f, haloScale, SpriteEffects.None, 0f);
            }

            if (_elapsed > 1.7f && _elapsed < 4.3f)
            {
                float pAlpha = (float)Math.Sin(MathHelper.Clamp((_elapsed - 1.7f) / 2.6f, 0f, 1f) * Math.PI);
                int pw = (int)(190f * s * (0.65f + 0.45f * pAlpha));
                sb.Draw(px, new Rectangle((int)curPos.X - pw / 2, 0, pw, vh), new Color(255, 242, 182) * (0.40f * pAlpha));
            }

            // Majestic unfolding & gently flapping CELESTIAL WINGS behind the REAL player!
            Texture2D wingsTex = _wingsTex?.Value;
            if (wingsTex != null && wingOpen > 0.1f)
            {
                float flap = 1f + 0.12f * (float)Math.Sin(_elapsed * 7.5f);
                foreach (var g in _dragged)
                {
                    Vector2 wp = curPos + g.StartOffset;
                    sb.Draw(wingsTex, wp + new Vector2(0f, -6f * s), null,
                        Color.White * MathHelper.Clamp(barPct, 0f, 1f),
                        0f, wingsTex.Size() * 0.5f,
                        new Vector2(wingOpen * 0.85f * s, wingOpen * 0.85f * s * flap), SpriteEffects.None, 0f);
                }
            }

            // Render REAL player transitioning live from ghost -> full-color living human!
            sb.End();
            Matrix invGameView = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
            foreach (var g in _dragged)
            {
                DrawRealPlayerAtScreenPos(g.WhoAmI, curPos + g.StartOffset, invGameView, 0f, forceGhostTint: showAsGhost, forceLivingColors: !showAsGhost);
            }
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

            DrawShockwaves(sb);
            DrawEmbers(sb, px);
            DrawLetterboxBars(sb, px, vw, vh, s, barPct);

            if (_grabFlashAlpha > 0f)
                sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(255, 248, 214) * MathHelper.Clamp(_grabFlashAlpha * 0.96f, 0f, 0.96f));

            if (_elapsed > 3.1f)
            {
                float a = _elapsed < 3.6f ? (_elapsed - 3.1f) / 0.5f : (_elapsed > 5.4f ? (6.2f - _elapsed) / 0.8f : 1f);
                DrawBannerText(sb, vw, vh * 0.14f, "SOUL RESTORED", new Color(255, 224, 128) * a, 0.80f * s);
            }
        }

        #endregion

        #region Shared Full-Screen Helpers

        private void DrawPrisonWakeup(SpriteBatch sb, Texture2D px, int vw, int vh, float s)
        {
            if (_elapsed < 4.45f)
            {
                float t = (_elapsed - 3.65f) / 0.8f;
                Color flash = Color.Lerp(new Color(235, 86, 26), Color.Black, MathHelper.Clamp(t * 1.35f, 0f, 1f));
                sb.Draw(px, new Rectangle(0, 0, vw, vh), flash);
            }
            else
            {
                float wt = (_elapsed - 4.45f) / 2.35f;
                float openAmt;
                if (wt < 0.30f) openAmt = MathHelper.Lerp(0f, 0.42f, wt / 0.30f);
                else if (wt < 0.46f) openAmt = MathHelper.Lerp(0.42f, 0.04f, (wt - 0.30f) / 0.16f);
                else openAmt = MathHelper.SmoothStep(0.04f, 1.0f, (wt - 0.46f) / 0.54f);

                int lidHeight = (int)Math.Ceiling(vh * 0.52f * (1f - openAmt));
                if (lidHeight > 0)
                {
                    sb.Draw(px, new Rectangle(0, 0, vw, lidHeight), Color.Black);
                    sb.Draw(px, new Rectangle(0, vh - lidHeight, vw, lidHeight + 4), Color.Black);
                }

                float haze = (1f - openAmt) * 0.48f;
                if (haze > 0.02f)
                    sb.Draw(px, new Rectangle(0, 0, vw, vh), new Color(24, 10, 12) * haze);

                float textAlpha = wt < 0.25f ? wt / 0.25f : (wt > 0.78f ? (1f - wt) / 0.22f : 1f);
                if (textAlpha > 0.02f)
                {
                    DrawBannerText(sb, vw, vh * 0.20f, "THE ASHEN GAOL", new Color(218, 174, 82) * textAlpha, 0.85f * s);
                    var sf = FontAssets.MouseText.Value;
                    string sub = "You awake in chains inside the citadel. Find The Black Chapel to escape.";
                    Vector2 ssz = sf.MeasureString(sub) * (1.1f * s);
                    Utils.DrawBorderStringFourWay(sb, sf, sub, vw * 0.5f - ssz.X * 0.5f, vh * 0.20f + 56f * s,
                        new Color(224, 232, 244) * textAlpha, Color.Black * textAlpha, Vector2.Zero, 1.1f * s);
                }
            }
        }

        private void DrawShockwaves(SpriteBatch sb)
        {
            Texture2D ring = _shockwaveTex?.Value;
            if (ring == null) return;
            foreach (var sw in _shockwaves)
            {
                float t = sw.Life / sw.MaxLife;
                float sc = MathHelper.Lerp(sw.StartScale, sw.EndScale, MathHelper.SmoothStep(0f, 1f, t));
                float a = 1f - t;
                sb.Draw(ring, sw.Center, null, sw.Color * (a * 0.92f),
                    t * sw.RotSpeed, ring.Size() * 0.5f, new Vector2(sc, sc * sw.AspectY), SpriteEffects.None, 0f);
            }
        }

        private static void DrawTiledChain(SpriteBatch sb, Texture2D chainTex, Vector2 start, Vector2 end, float scale)
        {
            Vector2 delta = end - start;
            float dist = delta.Length();
            if (dist < 10f) return;
            float angle = delta.ToRotation();
            float step = chainTex.Width * scale * 0.82f;
            int count = Math.Max(1, (int)Math.Ceiling(dist / step));
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector2 p = Vector2.Lerp(start, end, t);
                sb.Draw(chainTex, p, null, Color.White, angle, chainTex.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }
        }

        private static void DrawLetterboxBars(SpriteBatch sb, Texture2D px, int vw, int vh, float s, float pct)
        {
            int barH = (int)(Math.Clamp(pct, 0f, 1f) * 58f * s);
            if (barH <= 0) return;
            sb.Draw(px, new Rectangle(0, 0, vw, barH), Color.Black);
            sb.Draw(px, new Rectangle(0, vh - barH, vw, barH + 2), Color.Black);
        }

        private static void DrawRealPlayerAtScreenPos(byte whoAmI, Vector2 screenPos, Matrix invGameView, float tilt, bool forceGhostTint, bool forceLivingColors = false)
        {
            Player target = (whoAmI < Main.maxPlayers && Main.player[whoAmI].active) ? Main.player[whoAmI] : Main.LocalPlayer;
            if (target == null) return;

            Vector2 worldCenter = Main.screenPosition + Vector2.Transform(screenPos, invGameView);
            Vector2 rotOrigin = new(target.width * 0.5f, target.height * 0.52f);
            Vector2 worldTopLeft = worldCenter - rotOrigin;

            var mp = target.GetModPlayer<GraveboundPlayer>();
            bool prevGhost = mp.isGhost;
            mp.isGhost = forceLivingColors ? false : (forceGhostTint ? true : prevGhost);
            Main.PlayerRenderer.DrawPlayer(Main.Camera, target, worldTopLeft, tilt, rotOrigin, shadow: 0f, scale: 1.0f);
            mp.isGhost = prevGhost;
        }

        private static void DrawHorizontalArm(SpriteBatch sb, Texture2D segTex, Vector2 origin, Vector2 gripPos, bool leftSide, float s)
        {
            float wristX = gripPos.X + (leftSide ? 28f * s : -28f * s);
            float startX = origin.X;
            float span = leftSide ? (startX - wristX) : (wristX - startX);
            if (span <= 6f) return;

            float segDrawW = 36f * s;
            int count = Math.Max(1, (int)Math.Ceiling(span / (segDrawW * 0.72f)));
            SpriteEffects fx = leftSide ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float pxX = MathHelper.Lerp(startX, wristX, t);
                float pyY = MathHelper.Lerp(origin.Y, gripPos.Y, t);
                float scY = (0.48f * s) * MathHelper.Lerp(1.06f, 0.88f, t);
                float scX = segDrawW / segTex.Width;
                sb.Draw(segTex, new Vector2(pxX, pyY), null, Color.White, 0f, segTex.Size() * 0.5f, new Vector2(scX, scY), fx, 0f);
            }
        }

        private void DrawEmbers(SpriteBatch sb, Texture2D px)
        {
            foreach (var e in _embers)
            {
                float a = 1f - (e.Life / e.MaxLife);
                int sz = (int)Math.Max(2f, e.Size * a);
                sb.Draw(px, new Rectangle((int)e.Pos.X - sz / 2, (int)e.Pos.Y - sz / 2, sz, sz), e.Color * a);
            }
        }

        private static void DrawBannerText(SpriteBatch sb, int vw, float y, string text, Color color, float scale)
        {
            var font = FontAssets.DeathText.Value;
            Vector2 sz = font.MeasureString(text) * scale;
            Utils.DrawBorderStringFourWay(sb, font, text, vw * 0.5f - sz.X * 0.5f, y, color, Color.Black, Vector2.Zero, scale);
        }

        private void SpawnBurst(Vector2 pos, float s, Color c1, Color c2, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 vel = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(110f, 320f) * s;
                _embers.Add(new EmberSpark
                {
                    Pos = pos,
                    Vel = vel,
                    Life = 0f,
                    MaxLife = Main.rand.NextFloat(0.32f, 0.78f),
                    Color = i % 2 == 0 ? c1 : c2,
                    Size = Main.rand.NextFloat(5f, 10f) * s
                });
            }
        }

        #endregion
    }
}
