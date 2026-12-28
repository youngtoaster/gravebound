using System;
using System.Collections.Generic;
using Gravebound.Common.Players;
using Gravebound.Common.Configs;
using Gravebound.Common.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace Gravebound.Common.UI
{
    public class AnchorSwapUI : UIState
    {
        private UIPanel _panel;
        private UIList _playerList;
        private UIText _footerHint;
        private int _lastSignature = int.MinValue;
        private UIText _subtitle;
        private readonly List<LivingAnchorRow> _rows = new();

        private static readonly Color PanelBg = new(16, 21, 31, 232);
        private static readonly Color PanelBorder = new(74, 92, 118, 255);
        private static readonly Color GoldTitle = new(218, 174, 82);
        private static readonly Color SpectralCyan = new(96, 198, 240);

        public override void OnInitialize()
        {
            _panel = new UIPanel
            {
                Width = StyleDimension.FromPixels(268f),
                Height = StyleDimension.FromPixels(296f),
                Left = StyleDimension.FromPixels(-24f),
                HAlign = 1f,
                Top = StyleDimension.FromPixels(120f),
                BackgroundColor = PanelBg,
                BorderColor = PanelBorder
            };
            _panel.SetPadding(12f);

            var title = new UIText("SPIRIT ANCHOR", 0.92f, false)
            {
                TextColor = GoldTitle,
                Top = StyleDimension.FromPixels(0f),
                HAlign = 0.5f
            };
            _panel.Append(title);

            _subtitle = new UIText("", 0.70f, false)
            {
                TextColor = new Color(176, 192, 214),
                Top = StyleDimension.FromPixels(20f),
                HAlign = 0.5f
            };
            _panel.Append(_subtitle);

            _playerList = new UIList
            {
                Top = StyleDimension.FromPixels(44f),
                Width = StyleDimension.FromPixelsAndPercent(-22f, 1f),
                Height = StyleDimension.FromPixels(200f),
                ListPadding = 6f
            };
            _panel.Append(_playerList);
            var scroll = new UIScrollbar
            {
                Top = StyleDimension.FromPixels(44f),
                Height = StyleDimension.FromPixels(200f),
                HAlign = 1f
            };
            _panel.Append(scroll);
            _playerList.SetScrollbar(scroll);

            _footerHint = new UIText("Right-Click / G: Drop Ghost Lantern", 0.68f, false)
            {
                TextColor = SpectralCyan,
                Top = StyleDimension.FromPixels(252f),
                HAlign = 0.5f
            };
            _panel.Append(_footerHint);

            Append(_panel);
        }

        public void RefreshIfNeeded()
        {
            var living = GraveboundSystem.GetLivingPlayers();
            float top = MathHelper.Clamp(Main.screenHeight / Main.UIScale - 312f, 8, 120);
            if (_panel.Top.Pixels != top)
            {
                _panel.Top.Set(top, 0);
                _panel.Recalculate();
            }
            string subtitle = $"Tether range  {ModContent.GetInstance<GraveboundConfig>().GhostTetherRadius / 16f:0.#} blocks";
            if (_subtitle.Text != subtitle) _subtitle.SetText(subtitle);
            int localAnchor = Main.LocalPlayer.GetModPlayer<GraveboundPlayer>().anchorWhoAmI;

            // Compact signature prevents unnecessary element rebuilds every frame
            int sig = localAnchor * 397;
            foreach (Player p in living)
            {
                sig = HashCode.Combine(sig, p.whoAmI, p.name);
            }

            if (sig != _lastSignature)
            {
                _lastSignature = sig;
                _playerList.Clear();
                _rows.Clear();

                foreach (Player target in living)
                {
                    bool isCurrent = target.whoAmI == localAnchor;
                    var row = new LivingAnchorRow(target.whoAmI, target.name, isCurrent, RequestSwapToPlayer);
                    _rows.Add(row);
                    _playerList.Add(row);
                }
            }

            // Update live distance & HP values without rebuilding controls
            foreach (var row in _rows)
            {
                row.RefreshLiveMetrics();
            }

            if (_panel.ContainsPoint(Main.MouseScreen))
            {
                Main.LocalPlayer.mouseInterface = true;
            }
        }

        private static void RequestSwapToPlayer(int targetWhoAmI)
        {
            SoundEngine.PlaySound(SoundID.MenuTick);
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Gravebound.Instance.GetPacket();
                packet.Write((byte)PacketType.RequestSwapAnchor);
                packet.Write((byte)targetWhoAmI);
                packet.Send();
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                GraveboundSystem.Instance?.ServerHandleAnchorSwap(Main.myPlayer, targetWhoAmI);
            }
        }
    }

    internal class LivingAnchorRow : UIPanel
    {
        private readonly int _targetWhoAmI;
        private readonly bool _isCurrent;
        private readonly Action<int> _onSelect;
        private readonly UIText _nameLabel;
        private readonly UIText _metaLabel;
        private float _hpRatio = 1f;

        private static readonly Color IdleBg = new(28, 36, 52, 225);
        private static readonly Color HoverBg = new(42, 60, 88, 240);
        private static readonly Color ActiveBg = new(24, 58, 82, 240);
        private static readonly Color IdleBorder = new(64, 78, 100, 255);
        private static readonly Color ActiveBorder = new(96, 198, 240, 255);

        public LivingAnchorRow(int targetWhoAmI, string name, bool isCurrent, Action<int> onSelect)
        {
            _targetWhoAmI = targetWhoAmI;
            _isCurrent = isCurrent;
            _onSelect = onSelect;

            Width = StyleDimension.FromPixelsAndPercent(0f, 1f);
            Height = StyleDimension.FromPixels(44f);
            SetPadding(6f);

            BackgroundColor = isCurrent ? ActiveBg : IdleBg;
            BorderColor = isCurrent ? ActiveBorder : IdleBorder;

            _nameLabel = new UIText(isCurrent ? $"[Anchor] {name}" : name, 0.78f, false)
            {
                TextColor = isCurrent ? new Color(185, 242, 255) : Color.White,
                Left = StyleDimension.FromPixels(4f),
                Top = StyleDimension.FromPixels(0f)
            };
            Append(_nameLabel);

            _metaLabel = new UIText("", 0.66f, false)
            {
                TextColor = new Color(182, 200, 220),
                Left = StyleDimension.FromPixels(4f),
                Top = StyleDimension.FromPixels(16f)
            };
            Append(_metaLabel);
        }

        public void RefreshLiveMetrics()
        {
            if (_targetWhoAmI < 0 || _targetWhoAmI >= Main.maxPlayers) return;
            Player target = Main.player[_targetWhoAmI];
            if (!target.active) return;

            _hpRatio = target.statLifeMax2 > 0 ? MathHelper.Clamp(target.statLife / (float)target.statLifeMax2, 0f, 1f) : 0f;
            int feet = (int)(Vector2.Distance(Main.LocalPlayer.Center, target.Center) / 8f);
            string metrics = $"{target.statLife}/{target.statLifeMax2} HP  |  {feet} ft";
            if (_metaLabel.Text != metrics) _metaLabel.SetText(metrics);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            BackgroundColor = _isCurrent ? ActiveBg : HoverBg;
            BorderColor = ActiveBorder;
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
            BackgroundColor = _isCurrent ? ActiveBg : IdleBg;
            BorderColor = _isCurrent ? ActiveBorder : IdleBorder;
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            _onSelect?.Invoke(_targetWhoAmI);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dims = GetDimensions();
            Texture2D px = TextureAssets.MagicPixel.Value;

            // Clean bottom HP bar spanning inside row padding
            int barX = (int)dims.X + 8;
            int barY = (int)dims.Y + (int)dims.Height - 7;
            int barW = (int)dims.Width - 16;

            spriteBatch.Draw(px, new Rectangle(barX, barY, barW, 4), new Color(12, 16, 24, 220));
            Color fill = _hpRatio > 0.5f ? new Color(82, 206, 148) : (_hpRatio > 0.25f ? new Color(235, 184, 72) : new Color(224, 78, 72));
            spriteBatch.Draw(px, new Rectangle(barX, barY, (int)(barW * _hpRatio), 4), fill);
        }
    }
}
