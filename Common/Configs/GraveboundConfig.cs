using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Gravebound.Common.Configs
{
    public class GraveboundConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;

        [Header("SpiritSystem")]
        [DefaultValue(240f)]
        [Range(160f, 1200f)]
        public float GhostTetherRadius { get; set; } = 240f;

        [DefaultValue(200f)]
        [Range(64f, 600f)]
        public float SpiritsHumRadius { get; set; } = 200f;

        [DefaultValue(45)]
        [Range(10, 180)]
        public int GhostLanternDurationSeconds { get; set; } = 45;

        [DefaultValue(6.5f)]
        [Range(3f, 16f)]
        public float GhostMoveSpeed { get; set; } = 6.5f;

        [Header("ReviveRitual")]
        [DefaultValue(10)]
        [Range(3, 30)]
        public int RitualDurationSeconds { get; set; } = 10;

        [DefaultValue(240f)]
        [Range(120f, 480f)]
        public float RitualCircleRadius { get; set; } = 240f;

        [DefaultValue(50)]
        [Range(0, 1000)]
        public int AltarTitheSilver { get; set; } = 50;

        [DefaultValue(true)]
        public bool AltarReviveServerWide { get; set; } = true;

        [DefaultValue(900f)]
        [Range(300f, 3600f)]
        public float AltarReviveLocalRange { get; set; } = 900f;

        [Header("AshenGaol")]
        [DefaultValue(15)]
        [Range(1, 200)]
        public int VaultBailHellScripCost { get; set; } = 15;

        [DefaultValue(true)]
        public bool AllowSubworldLibraryIfInstalled { get; set; } = true;

        [DefaultValue(true)]
        public bool ProtectPrisonZone { get; set; } = true;
    }
}
