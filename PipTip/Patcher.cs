using System;
using System.Collections.Generic;
using HarmonyLib;
using Model;
using UI;
using UI.EngineRoster;
using UI.Tags;
using UI.Tooltips;
using UnityEngine.UI;

namespace PipTip
{
    internal static class Patcher
    {
        private static Harmony _harmony;

        public static void Patch(string id)
        {
            _harmony = new Harmony(id);
            try
            {
                _harmony.PatchAll(typeof(Patcher).Assembly);
                ModEntry.Log?.Info("PipTip: patched TrainBrakeDisplay, EngineRosterRow and TagController.");
            }
            catch (Exception ex)
            {
                // A game update renamed something: leave the game untouched.
                _harmony.UnpatchAll(id);
                _harmony = null;
                ModEntry.Log?.Error("PipTip: patching failed, mod inactive: " + ex.Message);
            }
        }

        public static void Unpatch()
        {
            _harmony?.UnpatchAll(_harmony.Id);
            _harmony = null;
        }
    }

    // The strip of car pips under the selected engine's name. Each pip is an Image made
    // by GetCarImage(index, ...) and stands for _displayCars[index].
    [HarmonyPatch(typeof(TrainBrakeDisplay), "GetCarImage")]
    internal static class GetCarImagePatch
    {
        private static void Postfix(TrainBrakeDisplay __instance, int index, Image __result)
        {
            PipHover hover = __result.GetComponent<PipHover>();
            if (hover == null)
                hover = __result.gameObject.AddComponent<PipHover>();
            hover.Bind(__instance, index);
        }
    }

    // The air-joint markers overlap the top of the pips; keep them from eating the hover.
    [HarmonyPatch(typeof(TrainBrakeDisplay), "GetAirImage")]
    internal static class GetAirImagePatch
    {
        private static void Postfix(Image __result)
        {
            __result.raycastTarget = false;
        }
    }

    // Engine roster rows: add the consist hover, and drop the row's own small tooltips
    // (model name, crew, status) since the consist tip carries that and they'd stack.
    [HarmonyPatch(typeof(EngineRosterRow), nameof(EngineRosterRow.Refresh))]
    internal static class RosterRowRefreshPatch
    {
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> NameTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("nameTooltip");
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> CrewTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("crewTooltip");
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> InfoTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("infoTooltip");

        private static void Postfix(EngineRosterRow __instance)
        {
            RosterHover hover = __instance.GetComponent<RosterHover>();
            if (hover == null)
                hover = __instance.gameObject.AddComponent<RosterHover>();
            hover.Bind(__instance);
            foreach (UITooltipProvider provider in new[] { NameTooltip(__instance), CrewTooltip(__instance), InfoTooltip(__instance) })
            {
                if (provider != null)
                    provider.TooltipInfo = TooltipInfo.Empty;
            }
        }
    }

    // The floating car tags (Tab): after the game writes its destination or train line,
    // add speed, condition, oil, load, crew, fuel and any trouble under it.
    [HarmonyPatch(typeof(TagController), "UpdateTag")]
    internal static class UpdateTagPatch
    {
        private static void Postfix(Car car, TagCallout tagCallout)
        {
            if (!Settings.Current.richTags || car == null || tagCallout == null)
                return;
            tagCallout.callout.Text = TagInfo.Text(car, tagCallout.callout.Text);
            tagCallout.callout.Layout();
        }
    }

    internal static class BrakeDisplayAccess
    {
        private static readonly AccessTools.FieldRef<TrainBrakeDisplay, List<Car>> DisplayCars =
            AccessTools.FieldRefAccess<TrainBrakeDisplay, List<Car>>("_displayCars");

        public static List<Car> Cars(TrainBrakeDisplay display) => display == null ? null : DisplayCars(display);
    }
}
