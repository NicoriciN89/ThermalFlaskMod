using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;

namespace ThermalFlaskMod
{
    // Lets the player drink straight from a flask in the radial menu. The game
    // can only consume items that are in the inventory, so the portion is moved
    // there, used the normal way, and whatever is left goes back into the flask.
    internal static class FlaskDrinking
    {
        private const int PreferLowestCalories = 1;
        private const float MinCaloriesToKeep = 1f;

        // The portion being consumed right now, if it came out of a flask.
        private static InsulatedFlask _flask;
        private static GearItem _food;
        private static WaterSupply _waterSupply;
        private static ItemLiquidVolume _waterPortion;
        private static ItemLiquidVolume _supplyBefore;
        private static float _waterHeat;

        internal static bool HasDrinks(InsulatedFlask flask) => ChooseDrink(flask) != null;

        internal static GearItem ChooseDrink(InsulatedFlask flask)
        {
            var items = new Il2CppSystem.Collections.Generic.List<GearItem>();
            flask.GetAllItems(items);

            bool preferLowest = Settings.Instance.drinkPreference == PreferLowestCalories;
            GearItem best = null;
            float bestCalories = 0f;

            for (int i = 0; i < items.Count; i++)
            {
                GearItem item = items[i];
                if (item == null)
                    continue;

                if (FlaskWater.IsBottle(item))
                {
                    if (best == null && item.m_LiquidItem.m_Liquid > ItemLiquidVolume.Zero)
                        best = item;
                    continue;
                }

                if (item.m_FoodItem == null)
                    continue;

                float calories = item.m_FoodItem.m_CaloriesRemaining;
                if (best == null || (preferLowest ? calories < bestCalories : calories > bestCalories))
                {
                    best = item;
                    bestCalories = calories;
                }
            }
            return best;
        }

        internal static void Drink(Panel_ActionsRadial radial, InsulatedFlask flask)
        {
            GearItem drink = ChooseDrink(flask);
            if (drink == null)
                GameAudioManager.PlayGUIError();
            else if (FlaskWater.IsBottle(drink))
                DrinkWater(flask, drink);
            else
                DrinkFood(radial, flask, drink);
        }

        private static void DrinkFood(Panel_ActionsRadial radial, InsulatedFlask flask, GearItem food)
        {
            if (!flask.TryRemoveItem(food))
            {
                GameAudioManager.PlayGUIError();
                return;
            }

            // AddGear rather than AddItemToPlayerInventory, which would merge the
            // hot drink into a stack of cold ones.
            GameManager.GetInventoryComponent().AddGear(food, false);
            _flask = flask;
            _food = food;

            radial.UseItem(food);

            // Already finished (instant use) or being consumed right now.
            PlayerManager player = GameManager.GetPlayerManagerComponent();
            if (_food == null || IsSame(player.m_FoodItemEaten, food))
                return;

            // A tea that treats an affliction goes through the first aid screens,
            // which need the item to stay in the inventory.
            if (player.IsTreatingAffliction() || IsChoosingAffliction())
            {
                Clear();
                return;
            }

            // Not thirsty, too full and so on.
            ReturnFood();
        }

        internal static void OnEatingFinished()
        {
            // A fully consumed drink is already destroyed, so _food can be null
            // here. Water in progress is handled by OnDrinkingFinished.
            if (_flask != null && _waterSupply == null)
                ReturnFood();
        }

        private static void ReturnFood()
        {
            InsulatedFlask flask = _flask;
            GearItem food = _food;
            Clear();

            if (flask == null || food == null || food.m_FoodItem == null)
                return;

            Inventory inventory = GameManager.GetInventoryComponent();
            if (!inventory.GameObjectInInventory(food.gameObject) || food.m_FoodItem.m_CaloriesRemaining < MinCaloriesToKeep)
                return;

            if (flask.TryAddItem(food))
                inventory.RemoveGear(food.gameObject, true);
        }

        private static void DrinkWater(InsulatedFlask flask, GearItem bottle)
        {
            PlayerManager player = GameManager.GetPlayerManagerComponent();
            GearItem supplyItem = GameManager.GetInventoryComponent().GetPotableWaterSupply();
            if (supplyItem == null || supplyItem.m_WaterSupply == null)
            {
                GameAudioManager.PlayGUIError();
                return;
            }

            // Shows the "not thirsty" message by itself.
            ItemLiquidVolume portion = player.CalculateWaterVolumeToDrink(bottle.m_LiquidItem.m_Liquid);
            if (portion <= ItemLiquidVolume.Zero)
                return;

            WaterSupply supply = supplyItem.m_WaterSupply;
            _flask = flask;
            _waterSupply = supply;
            _waterPortion = portion;
            _waterHeat = flask.m_HeatPercent;

            bottle.m_LiquidItem.m_Liquid -= portion;
            flask.UpdateCachedValues();
            supply.m_VolumeInLiters += portion;
            _supplyBefore = supply.m_VolumeInLiters;

            if (!player.DrinkFromWaterSupply(supply, portion) && _waterSupply != null)
                OnDrinkingFinished();
        }

        internal static void OnDrinkingFinished()
        {
            if (_waterSupply == null)
                return;

            InsulatedFlask flask = _flask;
            WaterSupply supply = _waterSupply;
            ItemLiquidVolume drunk = _supplyBefore - supply.m_VolumeInLiters;
            ItemLiquidVolume left = _waterPortion - drunk;
            float heat = _waterHeat;
            Clear();

            if (flask != null)
            {
                GearItem bottle = FlaskWater.FindBottle(flask);
                if (bottle != null)
                {
                    if (left > ItemLiquidVolume.Zero)
                    {
                        supply.m_VolumeInLiters -= left;
                        FlaskWater.TopUp(flask, bottle, left, heat);
                    }
                    FlaskWater.RemoveIfEmpty(flask, bottle);
                }
            }

            if (drunk > ItemLiquidVolume.Zero)
                FlaskWater.ApplyWarmth(drunk, heat);
        }

        private static bool IsChoosingAffliction() =>
            InterfaceManager.TryGetPanel(out Panel_Affliction panel) && panel != null && panel.IsEnabled();

        private static bool IsSame(GearItem a, GearItem b) => a != null && b != null && a.Pointer == b.Pointer;

        private static void Clear()
        {
            _flask = null;
            _food = null;
            _waterSupply = null;
        }
    }

    [HarmonyPatch(typeof(Panel_ActionsRadial), nameof(Panel_ActionsRadial.GetDrinkItemsInInventory))]
    internal static class Patch_Radial_GetDrinkItems
    {
        private static void Postfix(Il2CppSystem.Collections.Generic.List<GearItem> __result)
        {
            if (__result == null || !Settings.Instance.radialDrinking)
                return;

            // The game puts the water supply first. Flasks come right after it so
            // that a long list of drinks can't push them off the menu.
            int index = __result.Count > 0 && __result[0] != null && __result[0].m_WaterSupply != null ? 1 : 0;

            var items = GameManager.GetInventoryComponent().m_Items;
            for (int i = 0; i < items.Count; i++)
            {
                GearItem gearItem = items[i];
                if (gearItem == null || !InsulatedFlask.IsFlask(gearItem))
                    continue;

                if (FlaskDrinking.HasDrinks(gearItem.InsulatedFlask))
                    __result.Insert(index++, gearItem);
            }
        }
    }

    [HarmonyPatch(typeof(Panel_ActionsRadial), nameof(Panel_ActionsRadial.UseItem))]
    internal static class Patch_Radial_UseItem
    {
        private static bool Prefix(Panel_ActionsRadial __instance, GearItem __0)
        {
            if (__0 == null || !Settings.Instance.radialDrinking || !InsulatedFlask.IsFlask(__0))
                return true;

            FlaskDrinking.Drink(__instance, __0.InsulatedFlask);
            return false;
        }
    }

    [HarmonyPatch(typeof(Panel_ActionsRadial), nameof(Panel_ActionsRadial.GetActionText))]
    internal static class Patch_Radial_GetActionText
    {
        private static void Postfix(RadialMenuArm __0, ref string __result)
        {
            GearItem gearItem = __0 != null ? __0.GetGearItem() : null;
            if (gearItem != null && Settings.Instance.radialDrinking && InsulatedFlask.IsFlask(gearItem))
                __result = "GAMEPLAY_Drink";
        }
    }

    // Says what's going to be drunk, since the icon only shows the flask.
    [HarmonyPatch(typeof(RadialMenuArm), nameof(RadialMenuArm.SetRadialInfoGear))]
    internal static class Patch_RadialArm_SetRadialInfoGear
    {
        private static void Postfix(RadialMenuArm __instance, GearItem __1)
        {
            if (__1 == null || !Settings.Instance.radialDrinking || !InsulatedFlask.IsFlask(__1))
                return;

            InsulatedFlask flask = __1.InsulatedFlask;
            GearItem drink = FlaskDrinking.ChooseDrink(flask);
            if (drink == null)
                return;

            string heat = Settings.Instance.showHeatPercent ? $", {FlaskHeating.FormatHeat(flask)}" : "";
            __instance.m_NameWhenHoveredOver = $"{__1.DisplayName} ({GetDrinkName(drink)}{heat})";
        }

        // The water's own item is called "Water Bottle", and there's no bottle here.
        private static string GetDrinkName(GearItem drink) =>
            FlaskWater.IsBottle(drink) ? drink.m_LiquidItem.m_LiquidType.LiquidName.Text() : drink.DisplayName;
    }

    [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.EatingComplete_Internal))]
    internal static class Patch_Player_EatingComplete
    {
        private static void Postfix() => FlaskDrinking.OnEatingFinished();
    }

    [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.OnDrinkWaterComplete))]
    internal static class Patch_Player_OnDrinkWaterComplete
    {
        private static void Postfix() => FlaskDrinking.OnDrinkingFinished();
    }
}
