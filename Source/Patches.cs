
using System;
using HarmonyLib;

using Verse;

using System.Collections.Generic;

using System.Reflection;
using System.Reflection.Emit;

using UnityEngine;


namespace HeatMap
{
/// <summary>
/// Replacing OnGUI Hook for previous Harmony Mods
/// Hooks into the flow of the vanilla MonoBehavior.OnGUI()
/// This allows to take advantage of automatic UI scaling and prevents GUI updates during a loading screen.
/// </summary>
[HarmonyPatch(typeof(UIRoot))]
[HarmonyPatch("UIRootOnGUI")]
[HarmonyPatch(new Type[0])]
internal static class UIRoot_OnGUI_Patch {
    [HarmonyPostfix]
    private static void OnGUIHook() {
        HeatMap.Instance.OnGUI();
    }
}
/// <summary>
/// Replacing OnWorldLoaded Hook for previous Harmony Mods
/// </summary>
[HarmonyPatch(typeof (Game))]
[HarmonyPatch("FinalizeInit")]
[HarmonyPatch(new Type[0])]
public static class Game_FinalizeInit_Patch {
    [HarmonyPostfix]
    private static void WorldLoadedHook() {
        HeatMap.Instance.WorldLoaded();
    }
} 

// [HarmonyPatch(typeof(MapInterface), "MapInterfaceUpdate")]
// public static class MapInterface_MapInterfaceUpdate_Detour
// {
//     [HarmonyPostfix]
//     static void Postfix()
//     {
//         if (Find.CurrentMap == null || WorldRendererUtility.WorldRendered)
//         {
//             return;
//         }
//
//         HeatMap.Instance.UpdateHeatMap();
//     }
// }

// [HarmonyPatch(typeof(MapInterface), "Notify_SwitchedMap")]
// internal static class MapInterface_Notify_SwitchedMap_Detour
// {
//     [HarmonyPostfix]
//     static void Postfix()
//     {
//         Log.Message($"HeatMap: Notify_SwitchedMap Postfix");
//         HeatMap.Instance.ResetAll();
//     }
// }
//
// [HarmonyPatch(typeof(PlaySettings), "DoPlaySettingsGlobalControls")]
// public static class PlaySettings_Detour
// {
//     [HarmonyPostfix]
//     static void PostFix(WidgetRow row, bool worldView)
//     {
//         if (worldView)
//             return;
//
//         if (row == null || Resources.Icon == null)
//             return;
//
//         row.ToggleableIcon(ref HeatMap.Instance.ShowHeatMap, Resources.Icon,
//             "FALCHM.ShowHeatMap".Translate(), SoundDefOf.Mouseover_ButtonToggle);
//     }
// }

    [HarmonyPatch(typeof(MapTemperature), "GetColorForTemperature")]
    public static class MapTemperature_GetColorForTemperature_Patch
    {
        [HarmonyPrefix]
        static bool Prefix(ref Color __result, float temperature)
        {
            // use vanilla overlay
            if (!HeatMap.Instance.OverrideVanillaOverlay)
                return true; // execute original

            // use HeatMap's overlay
            __result = HeatMapHelper.GetColorForTemperature(temperature);
            return false; // skip the original
        }
    }

	[HarmonyPatch(typeof(MapTemperature), "get_Drawer")]
	public static class MapTemperature_get_Drawer_Patch
	{
		[HarmonyPostfix]
		static void Postfix(ref CellBoolDrawer __result)
		{
            // check if opacity changed
            var opacity = HeatMap.Instance.OverlayOpacity;
            if (__result?.opacity != opacity)
            {
                // set drawer opacity
                __result.opacity = opacity;

                // Material must be set to null to regenerate it, which applies the opacity
                __result.material = null;
            }
		}
	}

	[HarmonyPatch(typeof(MapTemperature), "GetCellBool")]
    public static class MapTemperature_GetCellBool_Patch
    {
        [HarmonyTranspiler]
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var output = new List<CodeInstruction>();
            foreach (var instruction in instructions)
            {
                // override everything past GetRooms
                if (instruction.opcode == OpCodes.Call 
                    && instruction.operand is MethodInfo methodInfo 
                    && methodInfo.Name == nameof(GridsUtility.GetRoom))
                    break;

                // keep everything before GetRooms
                output.Add(instruction);
            }

            // call static System.Boolean HeatMap.MapTemperature_GetCellBool_Patch::Check(Verse.IntVec3 intVec, Verse.Map map)
            output.Add(
                new CodeInstruction(OpCodes.Call, 
                typeof(MapTemperature_GetCellBool_Patch).GetMethod(nameof(CheckRoom), BindingFlags.Static | BindingFlags.NonPublic)));
            // ret NULL
            output.Add(new CodeInstruction(OpCodes.Ret));

            // output the changed IL code
            return output;
        }

        /// <summary>
        /// Checks if tile is valid and if it is outdoors, check if outdoors temperature should get an overlay
        /// </summary>
        /// <param name="intVec"></param>
        /// <param name="map"></param>
        /// <returns></returns>
        private static bool CheckRoom(IntVec3 intVec, Map map)
        {
            var room = intVec.GetRoom(map);
            return room != null && (!room.PsychologicallyOutdoors || !HeatMap.Instance.ShowIndoorsOnly);
        }
    }
    
}