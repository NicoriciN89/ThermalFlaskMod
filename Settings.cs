#nullable disable
using ModSettings;

namespace ThermalFlaskMod
{
    internal class FlaskSettings : JsonModSettings
    {
        [Section("TF.SEC_INDOOR", Localize = true)]

        [Name("TF.INDOOR_SPEED", Localize = true)]
        [Description("TF.DESC_INDOOR_SPEED", Localize = true)]
        [Slider(0.1f, 5f, 490, NumberFormat = "{0:0.00}x")]
        public float coolingSpeedIndoors = 1f;

        [Section("TF.SEC_OUTDOOR", Localize = true)]

        [Name("TF.OUTDOOR_SPEED", Localize = true)]
        [Description("TF.DESC_OUTDOOR_SPEED", Localize = true)]
        [Slider(0.1f, 5f, 490, NumberFormat = "{0:0.00}x")]
        public float coolingSpeedOutdoors = 1f;

        [Section("TF.SEC_HEATING", Localize = true)]

        [Name("TF.FIRE_HEATING", Localize = true)]
        [Description("TF.DESC_FIRE_HEATING", Localize = true)]
        public bool fireHeatingEnabled = true;

        [Name("TF.FIRE_MINUTES", Localize = true)]
        [Description("TF.DESC_FIRE_MINUTES", Localize = true)]
        [Slider(10f, 180f, 18, NumberFormat = "{0:0}")]
        public float fireHeatingMinutes = 60f;

        [Name("TF.SHOW_HEAT", Localize = true)]
        [Description("TF.DESC_SHOW_HEAT", Localize = true)]
        public bool showHeatPercent = true;

        [Section("TF.SEC_DRINKING", Localize = true)]

        [Name("TF.RADIAL", Localize = true)]
        [Description("TF.DESC_RADIAL", Localize = true)]
        public bool radialDrinking = true;

        [Name("TF.PREFERENCE", Localize = true)]
        [Description("TF.DESC_PREFERENCE", Localize = true)]
        [Choice("TF.PREF_HIGHEST", "TF.PREF_LOWEST", Localize = true)]
        public int drinkPreference = 0;

        [Section("TF.SEC_CONTENTS", Localize = true)]

        [Name("TF.CAPACITY", Localize = true)]
        [Description("TF.DESC_CAPACITY", Localize = true)]
        [Slider(0.8f, 3f, 23, NumberFormat = "{0:0.0}")]
        public float capacityLiters = 0.8f;

        [Name("TF.ALLOW_STEWS", Localize = true)]
        [Description("TF.DESC_ALLOW_STEWS", Localize = true)]
        public bool stewsAllowed = true;

        [Name("TF.ALLOW_WATER", Localize = true)]
        [Description("TF.DESC_ALLOW_WATER", Localize = true)]
        public bool waterAllowed = true;

        [Section("TF.SEC_REPAIR", Localize = true)]

        [Name("TF.REPAIR_ENABLED", Localize = true)]
        [Description("TF.DESC_REPAIR_ENABLED", Localize = true)]
        public bool repairEnabled = true;

        [Name("TF.REPAIR_SCRAP", Localize = true)]
        [Description("TF.DESC_REPAIR_SCRAP", Localize = true)]
        [Slider(1, 5)]
        public int repairScrapMetal = 1;

        [Name("TF.REPAIR_CONDITION", Localize = true)]
        [Description("TF.DESC_REPAIR_CONDITION", Localize = true)]
        [Slider(5f, 100f, 20, NumberFormat = "{0:0}%")]
        public float repairConditionPercent = 25f;

        [Name("TF.REPAIR_MINUTES", Localize = true)]
        [Description("TF.DESC_REPAIR_MINUTES", Localize = true)]
        [Slider(10f, 240f, 24, NumberFormat = "{0:0}")]
        public float repairMinutes = 60f;

        [Name("TF.WEAR_SPEED", Localize = true)]
        [Description("TF.DESC_WEAR_SPEED", Localize = true)]
        [Slider(0f, 5f, 51, NumberFormat = "{0:0.0}x")]
        public float wearSpeed = 1f;
    }

    internal static class Settings
    {
        internal static FlaskSettings Instance;

        internal static void Initialize()
        {
            Instance = new FlaskSettings();
            Instance.AddToModSettings("Thermal Flask");
        }
    }
}
