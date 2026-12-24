// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace CGSM;

// The game stops zooming out at a fixed scale that suits its own 12-14 ring starmaps. Allow larger
// starmaps to be zoomed out in proportion to their size; smaller ones keep the stock limit.
internal static class StarmapZoom {
    private const float StockMinScale = 50f;
    private const float AbsoluteMinScale = 20f;
    private const int StockMaxRings = 14;

    internal static float MinScale() {
        var grid = ClusterGrid.Instance;
        return grid == null ? StockMinScale : MinScaleFor(grid.numRings);
    }

    internal static float MinScaleFor(int numRings) {
        if (numRings <= StockMaxRings) {
            return StockMinScale;
        }
        return Mathf.Max(AbsoluteMinScale, StockMinScale * StockMaxRings / numRings);
    }

    [HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.OnKeyDown))]
    internal static class ClusterMapScreen_OnKeyDown_Patch {
        // If another zoom mod already changed the limit there is nothing left to replace, and that
        // mod's limit stays in effect.
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            foreach (var code in instructions) {
                if (code.opcode == OpCodes.Ldc_R4 && code.operand is StockMinScale) {
                    code.opcode = OpCodes.Call;
                    code.operand = AccessTools.Method(typeof(StarmapZoom), nameof(MinScale));
                }
                yield return code;
            }
        }
    }

    // Below the stock limit this would turn negative, which its callers don't expect.
    [HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.CurrentZoomPercentage))]
    internal static class ClusterMapScreen_CurrentZoomPercentage_Patch {
        internal static void Postfix(ref float __result) => __result = Mathf.Max(0f, __result);
    }
}
