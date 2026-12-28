using Gravebound.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace Gravebound.Common.UI
{
    /// <summary>
    /// Decision popup shown to a living player when a Wandering Spirit anchors to them.
    /// Offers two choices: "Save Them" (instructions + closest revival waypoint) or
    /// "Send to Hell" (condemns that ghost into The Ashen Gaol to escape on their own).
    /// </summary>
    public class AnchorDecisionUI : UIState
    {
        private UIPanel _panel;
        private UIText _messageText;
        private int _ghostWhoAmI = -1;
        private string _ghostName = string.Empty;

        private static readonly Color PanelBg = new(16, 20, 30, 240);
        private static readonly Color PanelBorder = new(88, 108, 138, 255);
        private static readonly Color GoldTitle = new(218, 174, 82);
        private static readonly Color SaveBg = new(26, 76, 104, 245);
        private static readonly Color SaveHoverBg = new(38, 106, 144, 250);
        private static readonly Color SaveBorder = new(96, 198, 240, 255);
        private static readonly Color HellBg = new(96, 32, 22, 245);
        private static readonly Color HellHoverBg = new(134, 44, 28, 250);
        private static readonly Color HellBorder = new(235, 102, 52, 255);

        public int TargetGhostWhoAmI => _ghostWhoAmI;

        public override void OnInitialize()
        {
            _panel = new UIPanel
            {
                Width = StyleDimension.FromPixels(420f),
                Height = StyleDimension.FromPixels(176f),
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(92f),
                BackgroundColor = PanelBg,
                BorderColor = PanelBorder
            };
            _panel.SetPadding(16f);

            var title = new UIText("SOUL TETHERED", 0.98f, false)
            {
                TextColor = GoldTitle,
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(0f)
            };
            _panel.Append(title);

            _messageText = new UIText("", 0.78f, false)
            {
                TextColor = new Color(224, 232, 244),
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(30f),
                Width = StyleDimension.FromPixels(388f),
                Height = StyleDimension.FromPixels(68f),
                IsWrapped = true
            };
            _panel.Append(_messageText);

            var saveBtn = CreateActionButton("Save Them", SaveBg, SaveHoverBg, SaveBorder, 0f, () => SendDecision(sendToHell: false));
            saveBtn.HAlign = 0f;
            saveBtn.Top = StyleDimension.FromPixels(102f);
            _panel.Append(saveBtn);

            var hellBtn = CreateActionButton("Send to Hell", HellBg, HellHoverBg, HellBorder, 0f, () => SendDecision(sendToHell: true));
            hellBtn.HAlign = 1f;
            hellBtn.Top = StyleDimension.FromPixels(102f);
            _panel.Append(hellBtn);

            Append(_panel);
        }

        private static UIPanel CreateActionButton(string label, Color bg, Color hoverBg, Color border, float left, System.Action onClick)
        {
            var btn = new UIPanel
            {
                Width = StyleDimension.FromPixels(184f),
                Height = StyleDimension.FromPixels(40f),
                Left = StyleDimension.FromPixels(left),
                BackgroundColor = bg,
                BorderColor = border
            };
            btn.SetPadding(0f);

            var txt = new UIText(label, 0.86f, false)
            {
                TextColor = Color.White,
                HAlign = 0.5f,
                VAlign = 0.5f
            };
            btn.Append(txt);

            btn.OnMouseOver += (_, _) => btn.BackgroundColor = hoverBg;
            btn.OnMouseOut += (_, _) => btn.BackgroundColor = bg;
            btn.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                onClick?.Invoke();
            };

            return btn;
        }

        public void SetPrompt(int ghostWhoAmI, string ghostName)
        {
            _ghostWhoAmI = ghostWhoAmI;
            _ghostName = string.IsNullOrWhiteSpace(ghostName) ? "A fallen ally" : ghostName;
            _messageText?.SetText(
                $"{_ghostName} is a ghost asking for your help. Save Them (starts quest) or Send to Hell (craft banishment spell). Right-click the ghost anytime to reopen.");
        }

        public void ClearPrompt()
        {
            _ghostWhoAmI = -1;
            _ghostName = string.Empty;
        }

        public bool IsStillValid()
        {
            if (_ghostWhoAmI < 0 || _ghostWhoAmI >= Main.maxPlayers)
                return false;
            Player g = Main.player[_ghostWhoAmI];
            return g.active && g.name == _ghostName && g.GetModPlayer<GraveboundPlayer>().isGhost;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (_panel != null && _panel.ContainsPoint(Main.MouseScreen))
            {
                Main.LocalPlayer.mouseInterface = true;
            }
        }

        private void SendDecision(bool sendToHell)
        {
            int ghostId = _ghostWhoAmI;
            ClearPrompt();

            if (ghostId < 0) return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = Gravebound.Instance.GetPacket();
                packet.Write((byte)PacketType.AnchorDecisionResponse);
                packet.Write((byte)ghostId);
                packet.Write(sendToHell);
                packet.Send();
            }
            else if (Main.netMode == NetmodeID.SinglePlayer)
            {
                Common.Systems.GraveboundSystem.Instance?.ServerHandleAnchorDecision(Main.myPlayer, ghostId, sendToHell);
            }
        }
    }
}
