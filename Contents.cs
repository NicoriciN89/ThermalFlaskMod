using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using MelonLoader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace ThermalFlaskMod
{
    // The flask only stores items that have a DrinkItem component and an allowed
    // liquid type. Tomato soup and the recipe soups already have both, but stews
    // and home-made soup don't, so we add a DrinkItem when one is offered to a
    // flask. The flask keeps the item itself, so it comes back out unchanged.
    internal static class FlaskContents
    {
        private const float LoadingCapacityLiters = 1000f;

        private static readonly string[] StewPrefixes = { "GEAR_CookedStew", "GEAR_HomeMadeSoup" };

        // Where to take a liquid for stews from, best match first. Broth comes
        // with the expansion, while tomato soup is in every copy of the game.
        private static readonly string[] StewLiquidPrefabs = { "GEAR_Broth", "GEAR_TomatoSoupCan" };

        private static LiquidType _stewLiquid;
        private static bool _stewLiquidUnavailable;

        // While a save loads, the game destroys any item the flask rejects, so
        // saved contents must be accepted whatever the current settings are.
        internal static bool Loading;

        internal static bool IsStew(GearItem gearItem)
        {
            if (gearItem.m_FoodItem == null)
                return false;

            string name = gearItem.name;
            foreach (string prefix in StewPrefixes)
            {
                if (name.StartsWith(prefix))
                    return true;
            }
            return false;
        }

        internal static bool StewsAccepted => Loading || Settings.Instance.stewsAllowed;

        internal static void EnsureDrinkItem(GearItem gearItem)
        {
            if (gearItem.GetComponent<DrinkItem>() != null)
                return;

            LiquidType liquid = GetStewLiquid();
            if (liquid == null)
                return;

            DrinkItem drink = gearItem.gameObject.AddComponent<DrinkItem>();
            drink.m_GearItem = gearItem;
            drink.m_FoodItem = gearItem.m_FoodItem;
            drink.m_LiquidType = liquid;
        }

        // All stews share one liquid, which the game would happily mix.
        // A flask should hold one dish, so a stew only joins the same stew.
        internal static bool MatchesContents(InsulatedFlask flask, GearItem gearItem)
        {
            var items = new Il2CppSystem.Collections.Generic.List<GearItem>();
            flask.GetAllItems(items);

            bool isStew = IsStew(gearItem);
            for (int i = 0; i < items.Count; i++)
            {
                GearItem existing = items[i];
                if (existing != null && existing.name != gearItem.name && (isStew || IsStew(existing)))
                    return false;
            }
            return true;
        }

        internal static void ApplyCapacity(InsulatedFlask flask)
        {
            flask.m_Capacity = ItemLiquidVolume.FromLiters(Loading ? LoadingCapacityLiters : Settings.Instance.capacityLiters);
        }

        // The label names the flask's liquid. Stews borrow theirs from another
        // dish, so show the stew's own name when the flask holds a single kind.
        internal static string FixLabel(InsulatedFlask flask, string label)
        {
            var items = new Il2CppSystem.Collections.Generic.List<GearItem>();
            flask.GetAllItems(items);
            if (items.Count == 0)
                return label;

            GearItem first = items[0];
            if (first == null || _stewLiquid == null || !IsStew(first))
                return label;

            for (int i = 1; i < items.Count; i++)
            {
                if (items[i] == null || items[i].name != first.name)
                    return label;
            }

            return label.Replace(_stewLiquid.LiquidName.Text(), first.DisplayName);
        }

        private static LiquidType GetStewLiquid()
        {
            if (_stewLiquid != null || _stewLiquidUnavailable)
                return _stewLiquid;

            foreach (string prefabName in StewLiquidPrefabs)
            {
                GameObject prefab = Addressables.LoadAssetAsync<GameObject>(prefabName).WaitForCompletion();
                DrinkItem dish = prefab != null ? prefab.GetComponent<DrinkItem>() : null;
                _stewLiquid = dish != null ? dish.m_LiquidType : null;
                if (_stewLiquid != null)
                    return _stewLiquid;
            }

            _stewLiquidUnavailable = true;
            MelonLogger.Warning("[ThermalFlaskMod] Could not find a liquid for stews - they can't be stored in the flask.");
            return null;
        }
    }

    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.IsItemCompatibleWithFlask),
        new[] { typeof(GearItem), typeof(ILiquidContainer) },
        new[] { ArgumentType.Normal, ArgumentType.Out })]
    internal static class Patch_Flask_IsItemCompatible
    {
#if DEBUG
        private static readonly HashSet<string> Logged = new HashSet<string>();
        private static readonly string[] LoggedPrefixes = { "GEAR_CookedStew", "GEAR_CookedSoup", "GEAR_HomeMadeSoup", "GEAR_Broth", "GEAR_TomatoSoupCan" };
#endif

        private static void Prefix(GearItem __0)
        {
            if (__0 != null && FlaskContents.StewsAccepted && FlaskContents.IsStew(__0))
                FlaskContents.EnsureDrinkItem(__0);
        }

        private static void Postfix(InsulatedFlask __instance, GearItem __0, ref bool __result)
        {
            if (__0 == null)
                return;

            // A stew that went through a flask earlier keeps its DrinkItem.
            if (__result && !FlaskContents.StewsAccepted && FlaskContents.IsStew(__0))
                __result = false;

            // Never while loading: a rejected item would be destroyed.
            if (__result && !FlaskContents.Loading && !FlaskContents.MatchesContents(__instance, __0))
                __result = false;

#if DEBUG
            foreach (string prefix in LoggedPrefixes)
            {
                if (__0.name.StartsWith(prefix) && Logged.Add(__0.name))
                    MelonLogger.Msg($"[ThermalFlaskMod][Debug] {__0.name}: accepted by flask = {__result}");
            }
#endif
        }
    }

    [HarmonyPatch(typeof(InsulatedFlaskLiquidTypeConstraint), nameof(InsulatedFlaskLiquidTypeConstraint.IsAllowed))]
    internal static class Patch_Constraint_IsAllowed
    {
        private static void Postfix(GearItem gearItem, ref bool __result)
        {
            if (__result || gearItem == null)
                return;

            __result = (FlaskContents.StewsAccepted && FlaskContents.IsStew(gearItem))
                || (FlaskWater.Accepted && FlaskWater.IsBottle(gearItem));
        }
    }

    // The game reads m_Capacity directly, so the field itself has to change.
    // TryAddItem is covered as well so that capacity is right before the first
    // ManualUpdate of a newly created flask.
    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.TryAddItem))]
    internal static class Patch_Flask_TryAddItem
    {
        private static void Prefix(InsulatedFlask __instance) => FlaskContents.ApplyCapacity(__instance);
    }

    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.ManualUpdate))]
    internal static class Patch_Flask_ManualUpdate_Capacity
    {
        private static void Prefix(InsulatedFlask __instance) => FlaskContents.ApplyCapacity(__instance);
    }

    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.Deserialize))]
    internal static class Patch_Flask_Deserialize
    {
        private static void Prefix() => FlaskContents.Loading = true;

        // A finalizer also runs when loading fails with an exception. Otherwise
        // flasks would go on accepting anything, without a capacity limit.
        private static void Finalizer() => FlaskContents.Loading = false;
    }

    // InsulatedFlask.Deserialize looks for a liquid container on each item it
    // restores and destroys the item if there is none, before TryAddItem or the
    // compatibility check ever run. A restored stew is a fresh instance without
    // our DrinkItem, so it has to get one right after it's created.
    //
    // Targets every overload by name instead of a fixed parameter list: game
    // updates (2.61) changed the signature, and a hard-coded one fails to patch.
    [HarmonyPatch]
    internal static class Patch_GearItem_InstantiateAndDeserialize
    {
        private const string MethodName = "InstantiateAndDeserializeGearItem";

        private static List<MethodInfo> FindTargets()
        {
            var targets = new List<MethodInfo>();
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(GearItem)))
            {
                if (method.Name == MethodName && typeof(GearItem).IsAssignableFrom(method.ReturnType))
                    targets.Add(method);
            }
            return targets;
        }

        private static bool Prepare()
        {
            if (FindTargets().Count > 0)
                return true;

            MelonLogger.Warning($"[ThermalFlaskMod] GearItem.{MethodName} not found - stews stored in flasks may not survive save/load on this game version.");
            return false;
        }

        private static IEnumerable<MethodBase> TargetMethods() => FindTargets();

        private static void Postfix(GearItem __result)
        {
            if (!FlaskContents.Loading || __result == null || !FlaskContents.IsStew(__result))
                return;

            FlaskContents.EnsureDrinkItem(__result);
#if DEBUG
            MelonLogger.Msg($"[ThermalFlaskMod][Debug] Restoring {__result.name} into a flask, has DrinkItem = {__result.GetComponent<DrinkItem>() != null}");
#endif
        }
    }

    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.GetFullnessLabelWithContents))]
    internal static class Patch_Flask_FullnessLabel
    {
        private static void Postfix(InsulatedFlask __instance, ref string __result)
        {
            if (!string.IsNullOrEmpty(__result))
                __result = FlaskHeating.AppendHeat(__instance, FlaskContents.FixLabel(__instance, __result));
        }
    }
}
