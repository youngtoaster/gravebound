using System.Collections.Generic;
using Gravebound.Common.Players;
using Gravebound.Common.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace Gravebound.Common.Systems
{
    [Autoload(Side = ModSide.Client)]
    public class GhostUISystem : ModSystem
    {
        public static GhostUISystem Instance { get; private set; }

        private UserInterface _anchorSwapInterface;
        private AnchorSwapUI _anchorSwapUI;

        private UserInterface _decisionInterface;
        private AnchorDecisionUI _decisionUI;

        private GameTime _lastUpdateGameTime;

        public override void Load()
        {
            Instance = this;

            _anchorSwapUI = new AnchorSwapUI();
            _anchorSwapUI.Activate();
            _anchorSwapInterface = new UserInterface();

            _decisionUI = new AnchorDecisionUI();
            _decisionUI.Activate();
            _decisionInterface = new UserInterface();
        }

        public override void Unload()
        {
            _anchorSwapInterface = null;
            _anchorSwapUI = null;
            _decisionInterface = null;
            _decisionUI = null;
            Instance = null;
        }

        public void ShowAnchorDecision(int ghostWhoAmI, string ghostName)
        {
            if (_decisionUI == null || _decisionInterface == null)
                return;

            // Living players only
            if (Main.LocalPlayer == null || Main.LocalPlayer.GetModPlayer<GraveboundPlayer>().isGhost)
                return;

            _decisionUI.SetPrompt(ghostWhoAmI, ghostName);
            _decisionInterface.SetState(_decisionUI);
        }

        public override void ClearWorld()
        {
            _decisionUI?.ClearPrompt();
            _decisionInterface?.SetState(null);
            _anchorSwapInterface?.SetState(null);
            _lastUpdateGameTime = null;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (FieldGuide.Visible || PortalCutsceneSystem.Instance?.IsPlaying == true) return;
            _lastUpdateGameTime = gameTime;

            bool showSwap = Main.LocalPlayer != null
                && Main.LocalPlayer.active
                && Main.LocalPlayer.GetModPlayer<GraveboundPlayer>().isGhost
                && GraveboundSystem.GetLivingPlayerCount() > 0;

            if (showSwap)
            {
                if (_anchorSwapInterface.CurrentState == null)
                    _anchorSwapInterface.SetState(_anchorSwapUI);

                _anchorSwapUI.RefreshIfNeeded();
                _anchorSwapInterface.Update(gameTime);
            }
            else if (_anchorSwapInterface.CurrentState != null)
            {
                _anchorSwapInterface.SetState(null);
            }

            // Living anchor decision popup ("Save Them" / "Send to Hell")
            if (_decisionInterface.CurrentState != null)
            {
                bool localGhost = Main.LocalPlayer == null || !Main.LocalPlayer.active || Main.LocalPlayer.GetModPlayer<GraveboundPlayer>().isGhost;
                if (localGhost || !_decisionUI.IsStillValid())
                {
                    _decisionUI.ClearPrompt();
                    _decisionInterface.SetState(null);
                }
                else
                {
                    _decisionInterface.Update(gameTime);
                }
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (FieldGuide.Visible || PortalCutsceneSystem.Instance?.IsPlaying == true) return;
            int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
            if (inventoryIndex != -1)
            {
                layers.Insert(inventoryIndex, new LegacyGameInterfaceLayer(
                    "Gravebound: AnchorSwapUI",
                    delegate
                    {
                        if (_lastUpdateGameTime != null && _anchorSwapInterface?.CurrentState != null)
                        {
                            _anchorSwapInterface.Draw(Main.spriteBatch, _lastUpdateGameTime);
                        }
                        if (_lastUpdateGameTime != null && _decisionInterface?.CurrentState != null)
                        {
                            _decisionInterface.Draw(Main.spriteBatch, _lastUpdateGameTime);
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }
}
