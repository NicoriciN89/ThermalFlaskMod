using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using MelonLoader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace ThermalFlaskMod
{
    // The inventory keeps water as one shared supply, which a flask can't store.
    // Pouring water in creates the same bottle item the game uses for dropped
    // water and puts that in the flask. Taking it out needs no code: adding a
    // water bottle to the inventory merges it back into the supply.
    internal static class FlaskWater
    {
        private const string TeaPrefab = "GEAR_GreenTeaCup";
        private const float MinLiters = 0.01f;

        // A liter of fully hot water warms as much as a cup of tea.
        private const float LitersForFullWarmth = 1f;

        private static FreezingBuff _teaBuff;
        private static bool _teaBuffUnavailable;

        internal static bool Accepted => FlaskContents.Loading || Settings.Instance.waterAllowed;

        internal static bool IsBottle(GearItem gearItem)
        {
            LiquidItem liquid = gearItem.m_LiquidItem;
            return liquid != null && liquid.m_LiquidType != null && liquid.m_LiquidType == LiquidType.GetPotableWater();
        }

        internal static bool IsSupply(GearItem gearItem)
        {
            if (gearItem.m_WaterSupply == null)
                return false;

            GearItem supply = GameManager.GetInventoryComponent().GetPotableWaterSupply();
            return supply != null && supply.Pointer == gearItem.Pointer;
        }

        internal static GearItem FindBottle(InsulatedFlask flask)
        {
            var items = new Il2CppSystem.Collections.Generic.List<GearItem>();
            flask.GetAllItems(items);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && IsBottle(items[i]))
                    return items[i];
            }
            return null;
        }

        internal static bool CanPour(InsulatedFlask flask, GearItem supply)
        {
            if (flask == null || !Settings.Instance.waterAllowed || !IsSupply(supply))
                return false;

            if (flask.GetItemCount() > 0 && FindBottle(flask) == null)
                return false;

            return VolumeToPour(flask, supply.m_WaterSupply) >= ItemLiquidVolume.FromLiters(MinLiters);
        }

        internal static bool Pour(InsulatedFlask flask, GearItem supply)
        {
            if (!CanPour(flask, supply))
                return false;

            ItemLiquidVolume volume = VolumeToPour(flask, supply.m_WaterSupply);
            GearItem bottle = FindBottle(flask);
            if (bottle != null)
            {
                TopUp(flask, bottle, volume, 0f);
            }
            else
            {
                bottle = InterfaceManager.GetPanel<Panel_PickWater>().InstantiateWaterBottle(volume, LiquidType.GetPotableWater());
                if (bottle == null)
                {
                    MelonLogger.Warning("[ThermalFlaskMod] The game did not create a water bottle - water can't be poured into the flask.");
                    return false;
                }

                if (!flask.TryAddItem(bottle))
                {
                    GearManager.DestroyGearObject(bottle.gameObject);
                    return false;
                }
            }

            supply.m_WaterSupply.m_VolumeInLiters -= volume;
            return true;
        }

        // Adds water of the given temperature to a bottle that's in the flask.
        internal static void TopUp(InsulatedFlask flask, GearItem bottle, ItemLiquidVolume volume, float heatPercent)
        {
            ItemLiquidVolume before = flask.GetVolumeLitres();
            float addedShare = volume / (before + volume);
            float heat = Mathf.Lerp(flask.m_HeatPercent, heatPercent, addedShare);

            bottle.m_LiquidItem.m_Liquid += volume;
            flask.UpdateCachedValues();
            flask.m_HeatPercent = heat;
        }

        // The game rounds the amount drunk, so a finished bottle can still hold a
        // trace of water. Left inside, it would keep other drinks out.
        internal static void RemoveIfEmpty(InsulatedFlask flask, GearItem bottle)
        {
            if (bottle.m_LiquidItem.m_Liquid < ItemLiquidVolume.FromLiters(MinLiters) && flask.TryRemoveItem(bottle))
                GearManager.DestroyGearObject(bottle.gameObject);
        }

        internal static void ApplyWarmth(ItemLiquidVolume drunk, float heatPercent)
        {
            FreezingBuff tea = GetTeaBuff();
            if (tea == null)
                return;

            float share = drunk / ItemLiquidVolume.FromLiters(LitersForFullWarmth);
            float strength = Mathf.Clamp01(share) * Mathf.Clamp01(heatPercent / FlaskHeating.MaxHeatPercent);
            if (strength > 0f)
                tea.Apply(strength);
        }

        private static ItemLiquidVolume VolumeToPour(InsulatedFlask flask, WaterSupply supply)
        {
            FlaskContents.ApplyCapacity(flask);
            return ItemLiquidVolume.Min(flask.GetCapacityLitres() - flask.GetVolumeLitres(), supply.m_VolumeInLiters);
        }

        private static FreezingBuff GetTeaBuff()
        {
            if (_teaBuff != null || _teaBuffUnavailable)
                return _teaBuff;

            GameObject prefab = Addressables.LoadAssetAsync<GameObject>(TeaPrefab).WaitForCompletion();
            _teaBuff = prefab != null ? prefab.GetComponent<FreezingBuff>() : null;

            if (_teaBuff == null)
            {
                _teaBuffUnavailable = true;
                MelonLogger.Warning($"[ThermalFlaskMod] Could not load the warmth bonus from '{TeaPrefab}' - hot water won't warm you up.");
            }
            return _teaBuff;
        }
    }

    // Lists the water supply next to the drinks that can go into the flask.
    [HarmonyPatch(typeof(Panel_InsulatedFlask), nameof(Panel_InsulatedFlask.IsCompatibleDrink))]
    internal static class Patch_FlaskPanel_IsCompatibleDrink
    {
        private static void Postfix(Panel_InsulatedFlask __instance, GearItem __0, ref bool __result)
        {
            if (!__result && __0 != null && FlaskWater.CanPour(__instance.m_InsulatedFlask, __0))
                __result = true;
        }
    }

    // The original would move the whole supply item out of the inventory.
    [HarmonyPatch(typeof(Panel_InsulatedFlask), nameof(Panel_InsulatedFlask.OnInventoryToContainer))]
    internal static class Patch_FlaskPanel_OnInventoryToContainer
    {
        private static bool Prefix(Panel_InsulatedFlask __instance)
        {
            GearItem selected = __instance.GetCurrentlySelectedGearItem();
            if (selected == null || !FlaskWater.IsSupply(selected))
                return true;

            WaterPanel.PourAndRefresh(__instance, selected);
            return false;
        }
    }

    // "Move all" skips the supply, since it isn't a drink the flask can take.
    // When water is all there is to move, the button should still work.
    [HarmonyPatch(typeof(Panel_InsulatedFlask), nameof(Panel_InsulatedFlask.OnMoveAllToContainer))]
    internal static class Patch_FlaskPanel_OnMoveAllToContainer
    {
        private static bool Prefix(Panel_InsulatedFlask __instance)
        {
            var items = __instance.m_InventoryList;
            if (items == null || items.Count != 1 || items[0] == null || !FlaskWater.IsSupply(items[0]))
                return true;

            WaterPanel.PourAndRefresh(__instance, items[0]);
            return false;
        }
    }

    // The panel puts its hot/cold marker where liquids show their volume. Drinks
    // have no volume label, so only a water bottle gets both on top of each other.
    // The weight in the corner already tells how much water there is. A bottle
    // also has no temperature of its own and always counts as cold, so the marker
    // has to follow the flask's heat.
    [HarmonyPatch(typeof(InventoryGridItem), nameof(InventoryGridItem.Refresh))]
    internal static class Patch_GridItem_Refresh
    {
        private static void Postfix(InventoryGridItem __instance, GearItem __0)
        {
            if (__0 == null || __instance.m_LiquidLabel == null || !FlaskWater.IsBottle(__0))
                return;

            if (!IsShown(__instance.m_HotIndicator) && !IsShown(__instance.m_ColdIndicator))
                return;

            __instance.m_LiquidLabel.text = "";

            InsulatedFlask flask = InterfaceManager.GetPanel<Panel_InsulatedFlask>().m_InsulatedFlask;
            bool isHot = flask != null && flask.m_HeatPercent > 0f;
            Utils.SetActive(__instance.m_HotIndicator, isHot);
            Utils.SetActive(__instance.m_ColdIndicator, !isHot);
        }

        private static bool IsShown(GameObject indicator) => indicator != null && indicator.activeSelf;
    }

    internal static class WaterPanel
    {
        internal static void PourAndRefresh(Panel_InsulatedFlask panel, GearItem supply)
        {
            InsulatedFlask flask = panel.m_InsulatedFlask;
            if (!FlaskWater.Pour(flask, supply))
            {
                GameAudioManager.PlayGUIError();
                return;
            }

            flask.PlayItemAddedToFlaskAudio(GameManager.GetPlayerObject());
            panel.UpdateInventoryList();
            panel.UpdateInsulatedFlaskList();

            // Same as the original: an empty inventory side can't stay selected.
            if (panel.m_InventoryList.Count == 0)
            {
                GearItem bottle = FlaskWater.FindBottle(flask);
                if (bottle != null)
                    panel.ShiftFocusToContainerItem(bottle);
            }
            panel.RefreshTables();
        }
    }
}
