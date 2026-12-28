using System;
using Gravebound.Common.Systems;
using Terraria;
using Terraria.ModLoader;

namespace Gravebound.Common.Commands
{
    public sealed class ScenePreviewCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gb_scene";
        public override string Usage => "/gb_scene portal|seal|revive|stop [1-8]";
        public override string Description => "Preview a cinematic locally without changing player or world state.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var scene = PortalCutsceneSystem.Instance;
            if (scene == null || scene.ShouldLockControls) return;
            if (args.Length == 0) { caller.Reply(Usage); return; }
            CutsceneMode mode;
            switch (args[0].ToLowerInvariant())
            {
                case "stop": scene.StopPreview(); return;
                case "portal": mode = CutsceneMode.PortalDrag; break;
                case "seal": mode = CutsceneMode.PentagramBeam; break;
                case "revive": mode = CutsceneMode.Resurrection; break;
                default: caller.Reply(Usage); return;
            }
            int count = 1;
            if (args.Length > 1 && (!int.TryParse(args[1], out count) || count < 1 || count > SceneTiming.MaxActors))
            {
                caller.Reply(Usage);
                return;
            }
            var actors = new System.Collections.Generic.List<(byte, string)>();
            for (int i = 0; i < count; i++) actors.Add(((byte)Main.myPlayer, Main.LocalPlayer.name));
            scene.StartCutscene(actors, mode, preview: true);
        }
    }
}
