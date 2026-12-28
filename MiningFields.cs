// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace CGSM;

// Five harvestable space POIs whose main products no POI of the game has: oxylite, lime, phosphorite,
// diamond and fertilizer.
internal static class MiningFields {
    internal class Field {
        internal POIType type;
        // also the name of the kanim (without "_kanim") and of its only animation and symbol
        internal string anim;
        // the first copy on a starmap stays within these rings, the others may be farther out
        internal int minRing;
        internal int maxRing;
        // lime and diamond are worth more than their mass suggests, so there is one field less of them
        internal bool rare;
        internal float capacityMin;
        internal float capacityMax;
        internal float rechargeMin;
        internal float rechargeMax;
        // shares of the mined mass; the drillcone spends 5% of that mass in diamond
        internal Dictionary<SimHashes, float> elements;
        // floats around the POI from the start, like at the POIs of the game
        internal Dictionary<SimHashes, float> loose;

        internal string Id => type.ToString();
    }

    private const float Cycle = 600f;

    // Keep in step with the README.
    internal static readonly Field[] Fields = {
        new() { type = POIType.CGSMFertilizerField, anim = "cgsm_fertilizer_field", minRing = 4, maxRing = 8,
            capacityMin = 15000f, capacityMax = 25000f, rechargeMin = 50 * Cycle, rechargeMax = 100 * Cycle,
            elements = new() {
                { SimHashes.Fertilizer, 4.5f }, { SimHashes.Dirt, 2f }, { SimHashes.DirtyWater, 1.5f },
                { SimHashes.SlimeMold, 1f }, { SimHashes.Methane, 0.5f }, { SimHashes.Algae, 0.5f } },
            loose = new() { { SimHashes.Dirt, 8000f }, { SimHashes.SlimeMold, 3000f } } },
        new() { type = POIType.CGSMPhosphoriteField, anim = "cgsm_phosphorite_field", minRing = 4, maxRing = 8,
            capacityMin = 15000f, capacityMax = 25000f, rechargeMin = 50 * Cycle, rechargeMax = 100 * Cycle,
            elements = new() {
                { SimHashes.Phosphorite, 5f }, { SimHashes.Dirt, 2f }, { SimHashes.Regolith, 1f },
                { SimHashes.DirtyWater, 1f }, { SimHashes.LiquidPhosphorus, 0.5f },
                { SimHashes.ContaminatedOxygen, 0.5f } },
            loose = new() { { SimHashes.Dirt, 8000f }, { SimHashes.Regolith, 3000f } } },
        new() { type = POIType.CGSMOxyliteField, anim = "cgsm_oxylite_field", minRing = 7, maxRing = 12,
            capacityMin = 15000f, capacityMax = 25000f, rechargeMin = 50 * Cycle, rechargeMax = 100 * Cycle,
            elements = new() {
                { SimHashes.OxyRock, 5f }, { SimHashes.Ice, 2f }, { SimHashes.SolidCarbonDioxide, 1f },
                { SimHashes.Oxygen, 1f }, { SimHashes.LiquidOxygen, 1f } },
            loose = new() { { SimHashes.Ice, 9000f }, { SimHashes.SolidCarbonDioxide, 4000f } } },
        new() { type = POIType.CGSMLimeField, anim = "cgsm_lime_field", minRing = 7, maxRing = 12, rare = true,
            capacityMin = 5000f, capacityMax = 10000f, rechargeMin = 50 * Cycle, rechargeMax = 100 * Cycle,
            elements = new() {
                { SimHashes.Lime, 1f }, { SimHashes.SedimentaryRock, 4f }, { SimHashes.Fossil, 2f },
                { SimHashes.Sand, 1.5f }, { SimHashes.SaltWater, 1f }, { SimHashes.CarbonDioxide, 0.5f } },
            loose = new() { { SimHashes.SedimentaryRock, 12000f }, { SimHashes.Sand, 4000f } } },
        // 10% diamond is twice what the drillcone spends to get it.
        new() { type = POIType.CGSMDiamondField, anim = "cgsm_diamond_field", minRing = 11, maxRing = 15, rare = true,
            capacityMin = 5000f, capacityMax = 10000f, rechargeMin = 100 * Cycle, rechargeMax = 150 * Cycle,
            elements = new() {
                { SimHashes.Diamond, 1f }, { SimHashes.Carbon, 4f }, { SimHashes.RefinedCarbon, 2.5f },
                { SimHashes.Graphite, 1f }, { SimHashes.Methane, 1f }, { SimHashes.CrudeOil, 0.5f } },
            loose = new() { { SimHashes.Carbon, 12000f }, { SimHashes.RefinedCarbon, 4000f } } },
    };

    internal static bool IsField(POIType type) => Fields.Any(field => field.type == type);

    // Fields of each kind on a starmap of this size. One is right for the 17 rings that the POIs of
    // the game are balanced for.
    internal static int Count(Field field, int rings) {
        int count = System.Math.Max(1, (int) System.Math.Round((double) HexCount(rings) / HexCount(17)));
        return field.rare ? System.Math.Max(1, count - 1) : count;
    }

    private static int HexCount(int rings) => 1 + 3 * rings * (rings - 1);

    [HarmonyPatch(typeof(HarvestablePOIConfig), "GenerateConfigs")]
    internal static class HarvestablePOIConfig_GenerateConfigs_Patch {
        internal static void Postfix(List<HarvestablePOIConfig.HarvestablePOIParams> __result) {
            var categories = Db.Get().OrbitalTypeCategories;
            var orbit = new List<string> { categories.iceRock.Id, categories.frozenOre.Id, categories.rocky.Id };
            foreach (var field in Fields) {
                __result.Add(new HarvestablePOIConfig.HarvestablePOIParams(field.anim,
                    new HarvestablePOIConfigurator.HarvestablePOIType(field.Id, field.elements,
                        HarvestablePOIConfig.DEFAULT_INITIAL_DATABANK_COUNT, field.loose, field.capacityMin,
                        field.capacityMax, field.rechargeMin, field.rechargeMax, true, orbit, 20,
                        DlcManager.EXPANSION1)));
            }
        }
    }

    // The POIs of the game share one kanim; each of these has its own.
    [HarmonyPatch(typeof(HarvestablePOIClusterGridEntity), "AnimConfigs", MethodType.Getter)]
    internal static class HarvestablePOIClusterGridEntity_AnimConfigs_Patch {
        internal static void Postfix(HarvestablePOIClusterGridEntity __instance,
                                     ref List<ClusterGridEntity.AnimConfig> __result) {
            string anim = __instance.m_Anim;
            if (anim != null && anim.StartsWith("cgsm_") && Assets.TryGetAnim(anim + "_kanim", out var file)) {
                __result = new List<ClusterGridEntity.AnimConfig> {
                    new() { animFile = file, initialAnim = anim },
                };
            }
        }
    }
}
