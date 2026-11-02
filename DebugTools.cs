#if DEBUG
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace ThermalFlaskMod
{
    // Debug builds only: F9 gives everything needed to test flask repair,
    // F10 gives dishes to test flask contents.
    internal static class DebugTools
    {
        private const float DamagedFlaskCondition = 0.5f;

        private static readonly string[] TestDishes =
        {
            "GEAR_CookedStewRabbit", "GEAR_CookedStewMeat", "GEAR_HomeMadeSoup",
            "GEAR_CookedSoupRabbit", "GEAR_Broth", "GEAR_TomatoSoupCan",
        };

        internal static void Update()
        {
            if (InputManager.GetKeyDown(InputManager.m_CurrentContext, KeyCode.F10))
            {
                GrantDishes();
                return;
            }

            if (!InputManager.GetKeyDown(InputManager.m_CurrentContext, KeyCode.F9))
                return;

            PlayerManager player = GameManager.GetPlayerManagerComponent();
            if (GameManager.IsMainMenuActive() || player == null)
            {
                MelonLogger.Msg("[ThermalFlaskMod][Debug] F9 ignored: not in a game.");
                return;
            }

            GearItem flask = player.AddItemCONSOLE("GEAR_InsulatedFlask_A", 1, DamagedFlaskCondition);
            player.AddItemCONSOLE("GEAR_ScrapMetal", 3);
            player.AddItemCONSOLE("GEAR_SimpleTools", 1);

            string condition = flask != null ? flask.GetNormalizedCondition().ToString("P0") : "null";
            MelonLogger.Msg($"[ThermalFlaskMod][Debug] Granted flask (condition {condition}), scrap metal x3, simple tools.");
        }

        private static void GrantDishes()
        {
            PlayerManager player = GameManager.GetPlayerManagerComponent();
            if (GameManager.IsMainMenuActive() || player == null)
            {
                MelonLogger.Msg("[ThermalFlaskMod][Debug] F10 ignored: not in a game.");
                return;
            }

            foreach (string dish in TestDishes)
            {
                GearItem item = player.AddItemCONSOLE(dish, 1);
                string weight = item != null ? item.GetItemWeightKG().ToString() : "not granted";
                MelonLogger.Msg($"[ThermalFlaskMod][Debug] {dish}: weight {weight}");
            }
        }
    }
}
#endif
