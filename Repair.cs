using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using MelonLoader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace ThermalFlaskMod
{
    // Vanilla flask prefabs have no Repairable component, so the inspect screen
    // never offers a Repair option for them. We add one at runtime, the first
    // time a given flask is selected in the inventory.
    internal static class FlaskRepair
    {
        private const string ScrapMetalPrefab = "GEAR_ScrapMetal";
        private const string SimpleToolsPrefab = "GEAR_SimpleTools";
        private const string QualityToolsPrefab = "GEAR_HighQualityTools";
        private const string RepairAudio = "Play_RepairingMetal";

        private const float ConditionCapPercent = 100f;

        private static GearItem _scrapMetal;
        private static ToolsItem _simpleTools;
        private static ToolsItem _qualityTools;
        private static bool _prefabsUnavailable;

        internal static void Sync(GearItem gearItem)
        {
            FlaskSettings settings = Settings.Instance;

            if (!settings.repairEnabled)
            {
                // Keep the component so re-enabling the setting restores it;
                // the game only looks at GearItem.m_Repairable.
                if (gearItem.m_Repairable != null)
                    gearItem.m_Repairable = null;
                return;
            }

            Repairable repairable = gearItem.m_Repairable;
            if (repairable == null)
            {
                repairable = gearItem.GetComponent<Repairable>();
                if (repairable == null)
                {
                    if (_prefabsUnavailable || !LoadPrefabs())
                    {
                        _prefabsUnavailable = true;
                        return;
                    }

                    repairable = gearItem.gameObject.AddComponent<Repairable>();
                    Configure(repairable, gearItem);
                }

                gearItem.m_Repairable = repairable;
#if DEBUG
                MelonLogger.Msg($"[ThermalFlaskMod][Debug] Repair ready on {gearItem.name}, condition {gearItem.GetNormalizedCondition():P0}.");
#endif
            }

            // Re-applied on every call so slider changes reach flasks that
            // already have the component.
            repairable.m_RequiredGearUnits[0] = settings.repairScrapMetal;
            repairable.m_ConditionIncrease = settings.repairConditionPercent;
            repairable.m_DurationMinutes = Mathf.RoundToInt(settings.repairMinutes);
        }

        private static void Configure(Repairable repairable, GearItem gearItem)
        {
            repairable.m_GearItem = gearItem;
            repairable.m_RequiredGear = new[] { _scrapMetal };
            repairable.m_RequiredGearUnits = new int[1];
            repairable.m_RepairToolChoices = new[] { _simpleTools, _qualityTools };
            repairable.m_RequiresToolToRepair = true;
            repairable.m_RepairConditionCap = ConditionCapPercent;
            repairable.m_RepairAudio = RepairAudio;
            repairable.InitializeRepairToolChoices();
        }

        private static bool LoadPrefabs()
        {
            if (_scrapMetal == null)
                _scrapMetal = LoadComponent<GearItem>(ScrapMetalPrefab);
            if (_simpleTools == null)
                _simpleTools = LoadComponent<ToolsItem>(SimpleToolsPrefab);
            if (_qualityTools == null)
                _qualityTools = LoadComponent<ToolsItem>(QualityToolsPrefab);

            return _scrapMetal != null && _simpleTools != null && _qualityTools != null;
        }

        private static T LoadComponent<T>(string prefabName) where T : Component
        {
            GameObject prefab = Addressables.LoadAssetAsync<GameObject>(prefabName).WaitForCompletion();
            T component = prefab != null ? prefab.GetComponent<T>() : null;
            if (component == null)
                MelonLogger.Warning($"[ThermalFlaskMod] Could not load {typeof(T).Name} from '{prefabName}' - flask repair is unavailable.");
            return component;
        }
    }

    // CanExamine decides whether the inventory shows the Actions button, and it
    // requires GearItem.m_Repairable, so the component has to be in place before
    // the original runs. The inspect panel also reads the field after this.
    [HarmonyPatch(typeof(ItemDescriptionPage), nameof(ItemDescriptionPage.CanExamine))]
    internal static class Patch_ItemDescriptionPage_CanExamine
    {
        private static void Prefix(GearItem __0)
        {
            if (__0 != null && InsulatedFlask.IsFlask(__0))
                FlaskRepair.Sync(__0);
        }
    }

    // GearItem.ManualUpdate multiplies time-based decay by this per-item scale
    // (1 by default). It isn't saved, so it's set again on every update. Decay
    // applied while loading a flask left elsewhere runs before this and stays
    // at the vanilla rate.
    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.ManualUpdate))]
    internal static class Patch_Flask_ManualUpdate
    {
        private static void Prefix(InsulatedFlask __instance)
        {
            GearItem gearItem = __instance.m_GearItem;
            if (gearItem != null)
                gearItem.SetDecayScale(Settings.Instance.wearSpeed);
        }
    }
}
