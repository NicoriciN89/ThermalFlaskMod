using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gear;
using UnityEngine;

namespace ThermalFlaskMod
{
    // In vanilla a flask standing next to a fire only stops cooling. This warms
    // it up instead. The game's own IsNearFire decides what counts: the flask
    // has to be out of the backpack and within its built-in range of a lit fire.
    internal static class FlaskHeating
    {
        internal const float MaxHeatPercent = 100f;

        internal static void Update(InsulatedFlask flask, float deltaHours)
        {
            FlaskSettings settings = Settings.Instance;
            if (!settings.fireHeatingEnabled || deltaHours <= 0f)
                return;

            if (flask.m_HeatPercent >= MaxHeatPercent || flask.GetItemCount() == 0 || !flask.IsNearFire())
                return;

            float percentPerHour = MaxHeatPercent / (settings.fireHeatingMinutes / 60f);
            flask.m_HeatPercent = Mathf.Min(MaxHeatPercent, flask.m_HeatPercent + percentPerHour * deltaHours);
        }

        internal static string AppendHeat(InsulatedFlask flask, string label)
        {
            if (!Settings.Instance.showHeatPercent || flask.GetItemCount() == 0)
                return label;

            return $"{label} ({FormatHeat(flask)})";
        }

        internal static string FormatHeat(InsulatedFlask flask) => $"{Mathf.RoundToInt(flask.m_HeatPercent)}%";
    }

    // A prefix, because ManualUpdate passes the flask's heat on to its contents.
    [HarmonyPatch(typeof(InsulatedFlask), nameof(InsulatedFlask.ManualUpdate))]
    internal static class Patch_Flask_ManualUpdate_Heating
    {
        private static void Prefix(InsulatedFlask __instance, float __0) => FlaskHeating.Update(__instance, __0);
    }
}
