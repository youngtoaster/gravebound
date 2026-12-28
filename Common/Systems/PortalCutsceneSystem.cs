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
using static Gravebound.Common.Systems.SceneTiming;

namespace Gravebound.Common.Systems
{
    public enum CutsceneMode : byte { PortalDrag, PentagramBeam, Resurrection }

    [Autoload(Side = ModSide.Client)]
    public sealed class PortalCutsceneSystem : ModSystem
    {
        public static PortalCutsceneSystem Instance { get; private set; }
        public bool IsPlaying { get; private set; }
        public CutsceneMode CurrentMode { get; private set; }
        public bool ShouldLockControls => IsPlaying && !_preview;
        public bool IsPreview => IsPlaying && _preview;

        private readonly record struct Actor(byte Id, string Name);
        private readonly record struct Pose(Vector2 Root, Vector2 Hand, Vector2 Body, float Tilt, float Reach, float Pull);
        private readonly List<Actor> _actors = new(MaxActors);
        private readonly List<(int Born, Vector2 Origin, Color Tint, float Radius, float Aspect)> _rings = new();
        private readonly List<(int Born, Vector2 Origin, Vector2 Velocity, int Life, Color Tint)> _sparks = new();
        private readonly Dictionary<string, Asset<Texture2D>> _art = new();
        private int _tick, _total, _lastHit, _waiting;
        private bool _preview;
        private bool Heavenly => CurrentMode == CutsceneMode.Resurrection;
        private float Time => _tick / 60f;
        private int EndTick => Heavenly ? RevivalEnd : PortalEnd;
        private Texture2D Art(string name) => _art[name].Value;
        private static Texture2D Pixel => TextureAssets.MagicPixel.Value;

        public override void Load()
        {
            Instance = this;
            foreach (string name in new[] { "HellPortal", "PortalGlow", "HellPentagram", "HeavenGlow",
                "DemonHandOpen", "DemonHandGrab", "DemonArmSegment", "CelestialWings", "SoulShockwave",
                "HellChains", "GaolVista", "Sanctuary" })
                _art.Add(name, ModContent.Request<Texture2D>("Gravebound/Assets/Cutscene/" + name));
        }

        public override void Unload()
        {
            Stop();
            _art.Clear();
            Instance = null;
        }

        public override void ClearWorld() => Stop();
        public override void OnWorldUnload() => Stop();

        private void Stop()
        {
            IsPlaying = _preview = false;
            _actors.Clear();
            _rings.Clear();
            _sparks.Clear();
        }

        public void StopPreview()
        {
            if (IsPreview) Stop();
        }

        public void StartCutscene(List<(byte whoAmI, string name)> victims, CutsceneMode mode = CutsceneMode.PortalDrag, bool preview = false)
        {
            if (victims == null || victims.Count == 0 || Main.gameMenu || (byte)mode > (byte)CutsceneMode.Resurrection) return;
            if (preview && ShouldLockControls) return;
            int self = victims.FindIndex(v => v.whoAmI == Main.myPlayer);
            if (self < 0) return;

            Stop();
            _preview = preview;
            CurrentMode = mode;
            _total = victims.Count;
            // Bound draw calls on large servers. Every victim sees their own character.
            int first = victims.Count > MaxActors ? self : 0;
            for (int i = 0; i < Math.Min(victims.Count, MaxActors); i++)
            {
                var v = victims[(first + i) % victims.Count];
                if (v.whoAmI < Main.maxPlayers) _actors.Add(new Actor(v.whoAmI, v.name));
            }
            if (_actors.Count == 0) return;
            _tick = _waiting = 0;
            _lastHit = -60;
            IsPlaying = true;
            if (Heavenly) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.7f, Pitch = 0.15f });
            else if (mode == CutsceneMode.PentagramBeam)
                SoundEngine.PlaySound(SoundID.Item119 with { Volume = 0.7f, Pitch = -0.35f });
            else SoundEngine.PlaySound(SoundID.Roar with { Volume = 0.65f, Pitch = -0.65f });
        }

        // Stage positions are in design pixels around the viewport center. Resize and UI
        // zoom changes never invalidate an existing pose or a particle's origin.
        private Vector2 Portal => new(_actors.Count == 1 ? -164f : 0f, 0f);
        private static readonly Vector2 Seal = new(0, 293);
        private Vector2 Seat(int index)
        {
            if (_actors.Count == 1) return new Vector2(215, 0);
            int side = index % 2 == 0 ? 1 : -1;
            int rows = (_actors.Count + (side == 1 ? 1 : 0)) / 2;
            return new Vector2(side * 373, (index / 2 - (rows - 1) * .5f) * 145);
        }

        private Pose PortalPose(int index, int tick)
        {
            int grab = Grab(index, _actors.Count);
            float reach = Reach(tick, grab);
            float pull = Pull(tick, grab);
            Vector2 seat = Seat(index);
            int side = Math.Sign(seat.X);
            Vector2 root = Portal + new Vector2(12 * side, seat.Y * .22f);
            float t = tick / 60f + index;
            Vector2 target = seat + new Vector2(MathF.Sin(t * 3) * 6, MathF.Cos(t * 4) * 12);
            Vector2 body = Vector2.Lerp(target, root, pull);
            body.Y -= 26 * MathF.Sin(pull * MathF.PI);
            return new Pose(root, Vector2.Lerp(root, body, reach), body,
                side * (.2f * Ease(tick, grab, grab + 8) + pull * .78f), reach, pull);
        }

        private Vector2 HeavenPose(int i)
        {
            int cols = Math.Min(_actors.Count, 4);
            int count = Math.Min(cols, _actors.Count - i / cols * cols);
            float spread = Math.Min(345, 1040f / cols);
            float altitude = Altitude(_tick);
            float row = _actors.Count > cols ? (i / cols - .5f) * 155 : 0;
            return new Vector2((i % cols - (count - 1) * .5f) * spread + 10 * MathF.Sin(Time * 3 + i) * altitude,
                283 - 500 * altitude + row + 6 * MathF.Sin(Time * 5 + i) * altitude);
        }

        private void Burst(Vector2 point, Color color, float radius, float aspect = 1f, int count = 24)
        {
            _rings.Add((_tick, point, color, radius, aspect));
            for (int i = 0; i < count; i++)
                _sparks.Add((_tick, point, Main.rand.NextVector2CircularEdge(1, 1) * Main.rand.NextFloat(100, 470),
                    Main.rand.Next(20, 54), i % 2 == 0 ? color : Color.White));
        }

        public override void PostUpdateEverything()
        {
            if (!IsPlaying) return;
            // Allow delayed section packets to arrive before opening the eyelids. Always
            // release controls if the server cancels the transfer or the player leaves.
            if (!Heavenly && !_preview && _tick == Wake - 1 && !Main.gameMenu && Main.LocalPlayer.active)
            {
                var local = Main.LocalPlayer.GetModPlayer<GraveboundPlayer>();
                if (!local.inHellPrison)
                {
                    if (!local.isGhost || ++_waiting >= 180) Stop();
                    return;
                }
            }
            if (Main.gameMenu || !Main.LocalPlayer.active || ++_tick >= EndTick)
            {
                Stop();
                return;
            }
            _rings.RemoveAll(r => _tick - r.Born >= 48);
            _sparks.RemoveAll(p => _tick - p.Born >= p.Life);
            if (Heavenly)
            {
                if (_tick == Transform || _tick == Land)
                {
                    bool landing = _tick == Land;
                    for (int i = 0; i < _actors.Count; i++)
                        Burst(HeavenPose(i) + new Vector2(0, landing ? 44 : 0), new Color(255, 235, 153),
                            landing ? 175 : 285, landing ? .3f : 1f);
                    if (!landing) _lastHit = _tick;
                    SoundEngine.PlaySound(landing ? SoundID.Item29 with { Volume = .5f } : SoundID.Item4 with { Volume = .75f });
                }
            }
            else
            {
                if (CurrentMode == CutsceneMode.PortalDrag)
                {
                    if (_tick == 21) Burst(Portal, Color.OrangeRed, 280);
                    for (int i = 0; i < _actors.Count; i++)
                    {
                        if (_tick != Grab(i, _actors.Count)) continue;
                        Burst(PortalPose(i, _tick).Body, new Color(255, 190, 91), 166);
                        if (_tick - _lastHit >= 8)
                        {
                            _lastHit = _tick;
                            SoundEngine.PlaySound(SoundID.NPCHit4 with { Volume = .65f, Pitch = -.55f });
                        }
                    }
                }
                else if (_tick == Beam)
                {
                    _lastHit = _tick;
                    Burst(Seal, Color.Gold, 350, .38f, 52);
                    SoundEngine.PlaySound(SoundID.Item122 with { Volume = .7f, Pitch = -.35f });
                }
                if (_tick == Blackout - 6) SoundEngine.PlaySound(SoundID.Item14 with { Volume = .72f, Pitch = -.5f });
                if (_tick == Transfer) SoundEngine.PlaySound(SoundID.Item35 with { Volume = .8f, Pitch = -.78f });
                if (_tick == Wake) SoundEngine.PlaySound(SoundID.Item103 with { Volume = .48f, Pitch = -.35f });
            }
            if (_tick < (Heavenly ? Land : Blackout))
            {
                Vector2 source = CurrentMode == CutsceneMode.PortalDrag ? Portal : Seal;
                source += new Vector2(Main.rand.NextFloat(-250f, 250f), Main.rand.NextFloat(-20f, 55f));
                _sparks.Add((_tick, source, new Vector2(Main.rand.NextFloat(-60f, 60f), -Main.rand.NextFloat(120f, 390f)),
                    Main.rand.Next(30, 92), Heavenly ? Color.LightCyan : Color.Orange));
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (!IsPlaying) return;
            layers.Add(new LegacyGameInterfaceLayer("Gravebound: Cinematic", DrawScene, InterfaceScaleType.UI));
        }

        private static void BeginStage(SpriteBatch sb, Matrix stage) =>
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, stage);

        private bool DrawScene()
        {
            if (!IsPlaying) return true;
            SpriteBatch sb = Main.spriteBatch;
            Viewport viewport = sb.GraphicsDevice.Viewport;
            float scale = Math.Min(viewport.Width / 1280f, viewport.Height / 1080f);
            if (scale <= 0) return true;
            Vector2 center = new(viewport.Width * .5f, viewport.Height * .5f);
            Matrix stage = Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(center.X, center.Y, 0);
            int w = (int)Math.Ceiling(center.X / scale), h = (int)Math.Ceiling(center.Y / scale);
            var screen = new Rectangle(-w, -h, w * 2, h * 2);
            sb.End();
            BeginStage(sb, stage);
            try
            {
                if (!Heavenly && _tick >= Blackout)
                {
                    DrawWakeup(sb, screen);
                    return true;
                }

                float fade = Ease(_tick, 0, 28) * (1 - Ease(_tick, EndTick - 50, EndTick));
                Texture2D vista = Art(Heavenly ? "Sanctuary" : "GaolVista");
                float fit = Math.Max(screen.Width / (float)vista.Width, screen.Height / (float)vista.Height);
                sb.Draw(vista, Vector2.Zero, null, Color.White * fade, 0, vista.Size() / 2, fit, SpriteEffects.None, 0);
                sb.Draw(Pixel, screen, new Color(6, 6, 18) * (fade * (Heavenly ? .31f : .48f)));

                if (Heavenly) DrawHeaven(sb, stage, scale, fade);
                else if (CurrentMode == CutsceneMode.PentagramBeam) DrawSeal(sb, stage, scale, h);
                else DrawPortal(sb, stage, scale);

                DrawParticles(sb, fade);
                float flash = 1 - Ease(_tick - _lastHit, 0, 25);
                sb.Draw(Pixel, screen, (Heavenly ? Color.LightYellow : Color.Orange) * (flash * (Heavenly ? .78f : .24f)));
                if (!Heavenly) sb.Draw(Pixel, screen, Color.OrangeRed * (.68f * Ease(_tick, Blackout - 14, Blackout)));

                int bar = (int)(58 * fade);
                sb.Draw(Pixel, new Rectangle(-w, -h, 2 * w, bar), Color.Black);
                sb.Draw(Pixel, new Rectangle(-w, h - bar, 2 * w, bar), Color.Black);
                string title = CurrentMode switch {
                    CutsceneMode.Resurrection => _tick < Transform ? "BEYOND THE VEIL" : "SOUL RESTORED",
                    CutsceneMode.PentagramBeam => "SEALED BY THE PENTAGRAM",
                    _ => _total > 1 ? $"THE ABYSS CLAIMS {_total} SOULS" : "SEIZED BY THE ASHEN GAOL"
                };
                float titleAlpha = fade * Ease(_tick, 18, 48);
                if (Heavenly) titleAlpha *= Math.Abs(2 * Ease(_tick, Transform - 15, Transform + 15) - 1);
                Banner(sb, title, -h + 92, titleAlpha, .68f);
            }
            finally
            {
                sb.End();
                BeginStage(sb, Main.UIScaleMatrix);
            }
            return true;
        }

        private void DrawPortal(SpriteBatch sb, Matrix stage, float scale)
        {
            float open = Ease(_tick, 0, 48) * (1 - Ease(_tick, 204, Blackout));
            Sprite(sb, "PortalGlow", Portal, new Vector2(3.6f * open), Color.White);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    Chain(sb, Portal + new Vector2(x * 116, y * 148) * open,
                        Portal + new Vector2(x * 451, y * 331) * open, Ease(_tick, 22, 58));
            Sprite(sb, "HellPortal", Portal, new Vector2(1.33f * open), Color.White);
            // Each hand reaches an independently hovering actor. Only move the actor after contact.
            for (int i = 0; i < _actors.Count; i++)
            {
                Pose p = PortalPose(i, _tick);
                if (p.Reach <= 0 || p.Pull >= 1) continue;
                Vector2 delta = p.Hand - p.Root;
                float len = delta.Length();
                if (len <= 50) continue;
                Texture2D arm = Art("DemonArmSegment");
                int pieces = (int)Math.Ceiling((len - 50) / 62);
                float step = (len - 50) / pieces;
                for (int j = 0; j < pieces; j++)
                    sb.Draw(arm, p.Root + delta / len * ((j + .5f) * step), null, Color.White, delta.ToRotation(),
                        arm.Size() * .5f, new Vector2((step + 3) / arm.Width, .60f - .12f * j / pieces), SpriteEffects.None, 0);
            }
            DrawPlayers(sb, stage, scale);
            for (int i = 0; i < _actors.Count; i++)
            {
                var p = PortalPose(i, _tick);
                if (p.Pull >= 1) continue;
                if (p.Reach > 0)
                {
                    Texture2D claw = Art(_tick >= Grab(i, _actors.Count) ? "DemonHandGrab" : "DemonHandOpen");
                    bool left = Seat(i).X < 0;
                    float angle = (p.Hand - p.Root).ToRotation() + (left ? MathF.PI : 0f);
                    float size = .58f * Math.Min(1, p.Reach * 4) * (1 - .58f * p.Pull);
                    sb.Draw(claw, p.Hand, null, Color.White * (1 - Ease(p.Pull, 0, 1)), angle,
                        new Vector2(claw.Width * (left ? .30f : .70f), claw.Height * .41f),
                        size, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
                if (p.Pull < .35f) Label(sb, _actors[i].Name, p.Body - new Vector2(0, 83), 1 - p.Pull / .35f);
            }
        }

        private void DrawSeal(SpriteBatch sb, Matrix stage, float scale, int height)
        {
            float open = Ease(_tick, 0, 48) * (1 - Ease(_tick, 195, Blackout));
            for (int side = -1; side <= 1; side += 2)
                Chain(sb, Seal + new Vector2(side * 150, -17), Seal + new Vector2(side * 522, -213), Ease(_tick, 28, 63) * open);
            float width = 135 * Ease(_tick, Beam, Beam + 18) * open;
            for (int i = 0; i < 12 && width > 0; i++)
            {
                int half = (int)(width * (1 - i * .078f));
                Color color = Color.Lerp(Color.OrangeRed, Color.LightYellow, i / 11f);
                sb.Draw(Pixel, new Rectangle(-half, -height, half * 2, height + (int)Seal.Y), color * .19f);
            }
            Sprite(sb, "PortalGlow", Seal, new Vector2(3.3f, 1.4f) * open, Color.White);
            // Rotate in the rune plane, then project that plane onto the floor.
            sb.End();
            BeginStage(sb, Matrix.CreateScale(1f, .36f, 1f) * Matrix.CreateTranslation(Seal.X, Seal.Y, 0) * stage);
            try
            {
                Sprite(sb, "HellPentagram", Vector2.Zero, new Vector2(1.52f * open), Color.White, Time * .85f);
                Sprite(sb, "HellPentagram", Vector2.Zero, new Vector2(.96f * open), Color.Gold * .8f, -Time * 1.45f);
            }
            finally
            {
                sb.End();
                BeginStage(sb, stage);
            }
            DrawPlayers(sb, stage, scale);
            for (int i = 0; i < 36 && width > 0; i++)
            {
                float u = (i / 36f + Time * .52f) % 1;
                float a = u * MathF.Tau * 3 + Time * 7;
                var point = new Vector2(MathF.Sin(a) * width, MathHelper.Lerp(-height, Seal.Y, u));
                Sprite(sb, "PortalGlow", point, new Vector2(.22f, .10f), Color.White * (.62f + .38f * MathF.Cos(a)));
            }
        }

        private void DrawHeaven(SpriteBatch sb, Matrix stage, float scale, float fade)
        {
            float spread = Ease(_tick, 0, 86) * (1 - Ease(_tick, 200, 330));
            Texture2D wing = Art("CelestialWings");
            int half = wing.Width / 2;
            for (int i = 0; i < _actors.Count; i++)
            {
                Vector2 pos = HeavenPose(i);
                Sprite(sb, "HeavenGlow", pos, new Vector2(1.45f + 1.5f * spread), Color.White * (.82f * fade));
                float size = (_actors.Count > 4 ? .54f : Math.Min(1f, 2.65f / _actors.Count)) * (.38f + .64f * spread);
                float angle = .95f * (1 - spread) + MathF.Sin(Time * 6 + i) * .17f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Rectangle source = new(side < 0 ? 0 : half, 0, half, wing.Height);
                    Vector2 hinge = new(side < 0 ? half : 0, wing.Height * .62f);
                    sb.Draw(wing, pos - new Vector2(0, 8), source, Color.White * fade,
                        angle * side, hinge, size, SpriteEffects.None, 0);
                }
            }
            DrawPlayers(sb, stage, scale);
        }

        private void DrawPlayers(SpriteBatch sb, Matrix stage, float scale)
        {
            Matrix inverse = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
            float zoom = Math.Max(.1f, Vector2.TransformNormal(Vector2.UnitX, Main.GameViewMatrix.TransformationMatrix).Length());
            float size = 2.1f * scale / zoom;
            // Player layers use the game's sprite batch and apply dyes immediately.
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                for (int i = 0; i < _actors.Count; i++)
                {
                    Actor actor = _actors[i];
                    Player player = Main.player[actor.Id];
                    if (!player.active || player.name != actor.Name) continue;
                    Vector2 body;
                    float tilt = 0, opacity = Ease(_tick, 0, 18);
                    if (Heavenly)
                    {
                        body = HeavenPose(i);
                        opacity *= 1 - Ease(_tick, Land + 8, RevivalEnd);
                    }
                    else if (CurrentMode == CutsceneMode.PortalDrag)
                    {
                        Pose p = PortalPose(i, _tick);
                        body = p.Body;
                        tilt = p.Tilt;
                        opacity *= 1 - Ease(p.Pull * 100, 72, 100);
                    }
                    else
                    {
                        float pull = Progress(_tick, 75, 193);
                        Vector2 start = new((i - (_actors.Count - 1) * .5f) * 118 + MathF.Sin(Time * 7 + i) * 14, -240);
                        body = Vector2.Lerp(start, Seal, pull * pull);
                        tilt = .15f * MathF.Sin(Time * 6) + pull * 1.45f;
                        opacity *= 1 - Ease(_tick, 169, 193);
                    }
                    if (opacity <= .001f) continue;
                    Vector2 screen = Vector2.Transform(body, stage);
                    Vector2 origin = new(player.width * .5f, player.height * .5f);
                    Vector2 pos = Main.screenPosition + Vector2.Transform(screen, inverse) - origin;
                    var mp = player.GetModPlayer<GraveboundPlayer>();
                    // A render override never changes authoritative ghost status, even on an exception.
                    bool previousDisplay = player.isDisplayDollOrInanimate;
                    player.isDisplayDollOrInanimate = true;
                    mp.CinematicGhost = !Heavenly || _tick < Transform;
                    mp.CinematicOpacity = opacity;
                    try
                    {
                        Main.PlayerRenderer.DrawPlayer(Main.Camera, player, pos, tilt, origin, 0f, size);
                    }
                    finally
                    {
                        player.isDisplayDollOrInanimate = previousDisplay;
                        mp.CinematicGhost = null;
                        mp.CinematicOpacity = 1f;
                    }
                }
            }
            finally
            {
                sb.End();
                BeginStage(sb, stage);
            }
        }

        private void DrawWakeup(SpriteBatch sb, Rectangle screen)
        {
            if (_tick < Wake)
            {
                sb.Draw(Pixel, screen, Color.Lerp(Color.OrangeRed, Color.Black, Ease(_tick, Blackout, Transfer + 11)));
                return;
            }
            float eyes = .42f * Ease(_tick, Wake, 304) - .38f * Ease(_tick, 304, 326) + .96f * Ease(_tick, 326, PortalEnd);
            int lid = (int)Math.Ceiling(screen.Height * .5f * (1 - eyes));
            sb.Draw(Pixel, new Rectangle(screen.X, screen.Y, screen.Width, lid), Color.Black);
            sb.Draw(Pixel, new Rectangle(screen.X, screen.Bottom - lid, screen.Width, lid), Color.Black);
            sb.Draw(Pixel, screen, new Color(28, 10, 18) * ((1 - eyes) * .45f));
            float alpha = Ease(_tick, Wake, 292) * (1 - Ease(_tick, 365, PortalEnd));
            Banner(sb, "THE ASHEN GAOL", -345, alpha, .82f);
            Label(sb, "Find the Black Chapel to escape.", new Vector2(0, -276), alpha, 1.24f);
        }

        private void DrawParticles(SpriteBatch sb, float fade)
        {
            foreach (var ring in _rings)
            {
                float t = (_tick - ring.Born) / 48f;
                float size = ring.Radius * (1 - (1 - t) * (1 - t)) / 128;
                Sprite(sb, "SoulShockwave", ring.Origin, new Vector2(size, size * ring.Aspect),
                    ring.Tint * ((1 - t) * fade), ring.Aspect == 1 ? t * 1.4f : 0);
            }
            foreach (var spark in _sparks)
            {
                float t = (_tick - spark.Born) / (float)spark.Life;
                Vector2 pos = spark.Origin + spark.Velocity * (spark.Life / 60f * t * (1 - .36f * t));
                sb.Draw(Pixel, pos, null, spark.Tint * ((1 - t) * fade), MathF.PI * .25f,
                    Vector2.Zero, 5f * (1 - .5f * t), SpriteEffects.None, 0);
            }
        }

        private void Chain(SpriteBatch sb, Vector2 start, Vector2 end, float reach)
        {
            Texture2D chain = Art("HellChains");
            Vector2 delta = end - start;
            float distance = delta.Length() * reach;
            float angle = delta.ToRotation();
            for (float x = 0; x < distance; x += chain.Width * .72f)
            {
                int width = Math.Min(chain.Width, (int)((distance - x) / .72f));
                if (width < 1) break;
                sb.Draw(chain, start + angle.ToRotationVector2() * x, new Rectangle(0, 0, width, chain.Height),
                    Color.White, angle, new Vector2(0, chain.Height / 2f), .72f, SpriteEffects.None, 0);
            }
        }

        private void Sprite(SpriteBatch sb, string key, Vector2 point, Vector2 size, Color color, float angle = 0)
        {
            Texture2D texture = Art(key);
            sb.Draw(texture, point, null, color, angle, texture.Size() / 2, size, SpriteEffects.None, 0);
        }

        private static void Label(SpriteBatch sb, string text, Vector2 pos, float alpha, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            var font = FontAssets.MouseText.Value;
            var size = font.MeasureString(text);
            scale = Math.Min(scale, 860f / Math.Max(1f, size.X));
            Utils.DrawBorderStringFourWay(sb, font, text, pos.X, pos.Y, Color.LightCyan * alpha,
                Color.Black * alpha, size / 2, scale);
        }

        private static void Banner(SpriteBatch sb, string text, float y, float alpha, float scale)
        {
            var font = FontAssets.DeathText.Value;
            var size = font.MeasureString(text);
            scale = Math.Min(scale, 1100f / Math.Max(1f, size.X));
            Utils.DrawBorderStringFourWay(sb, font, text, 0, y, new Color(255, 220, 154) * alpha,
                Color.Black * alpha, size / 2, scale);
        }
    }
}
