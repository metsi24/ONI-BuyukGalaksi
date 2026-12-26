// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections.Generic;
using HarmonyLib;

namespace CGSM;

// The volcano of the iridium planetoid. The game has molten iridium, but nothing that erupts it.
internal static class IridiumVolcano {
    internal const string VolcanoType = "molten_iridium";

    // Erupts as rarely and as violently as the game's niobium volcano, with half of its output.
    internal static GeyserGenericConfig.GeyserPrefabParams Create() =>
        // not a generic geyser: those can replace any random geyser on any planetoid
        new GeyserGenericConfig.GeyserPrefabParams("geyser_molten_niobium_kanim", 3, 3,
            new GeyserConfigurator.GeyserType(VolcanoType, SimHashes.MoltenIridium,
                GeyserConfigurator.GeyserShape.Molten, 3500f, 400f, 800f, 150f,
                DlcManager.EXPANSION1, null, 6000f, 12000f, 0.005f, 0.01f), isGenericGeyser: false);

    [HarmonyPatch(typeof(GeyserGenericConfig), "GenerateConfigs")]
    public static class GeyserGenericConfig_GenerateConfigs_Patch {
        public static void Postfix(List<GeyserGenericConfig.GeyserPrefabParams> __result) {
            __result.Add(Create());
            GeoTunerConfig.geotunerGeyserSettings[VolcanoType] =
                GeoTunerConfig.CategorySettings[GeoTunerConfig.Category.METALS_CATEGORY];
        }
    }
}
