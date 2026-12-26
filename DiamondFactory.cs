// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections;
using System.Collections.Generic;
using Delaunay.Geo;
using HarmonyLib;
using Klei;
using ProcGen;
using ProcGenGame;
using TemplateClasses;
using UnityEngine;

namespace CGSM;

// Elmas Boğaz: a volcano that erupts with molten carbon, and what the abandoned diamond factory
// on top of it needs that building templates can't express.
internal static class DiamondFactory {
    internal const string WorldPath = "worlds/CGSM.DiamondStrait";
    // Everything from this row up is open to space: above the lake in the crater, below the rim.
    // Keep it in step with tools/elmas_fabrikasi.py.
    internal const int SpaceStartsAtY = 104;

    internal const string VolcanoType = "molten_carbon";

    // Entries of a template building's other_values. The game skips the ones it doesn't know.
    internal const string BrokenKey = "CGSM_broken";
    internal const string RadboltThresholdKey = "CGSM_radboltThreshold";
    internal const string ActiveBelowKey = "CGSM_activeBelowKelvin";
    internal const string FilterCarbonKey = "CGSM_filterRefinedCarbon";
    internal const string FilterDiamondKey = "CGSM_filterDiamond";

    internal static GeyserGenericConfig.GeyserPrefabParams CarbonVolcano() =>
        // not a generic geyser: those can replace any random geyser on any planetoid
        new GeyserGenericConfig.GeyserPrefabParams("geyser_molten_tungsten_kanim", 3, 3,
            new GeyserConfigurator.GeyserType(VolcanoType, SimHashes.MoltenCarbon,
                GeyserConfigurator.GeyserShape.Molten, 4000f, 150f, 250f, 150f,
                DlcManager.EXPANSION1, null, 480f, 1080f, 1f / 60f, 0.1f), isGenericGeyser: false);

    internal static void ApplySettings(GameObject building, TemplateAmountValue[] values) {
        bool broken = false;
        foreach (var setting in values) {
            switch (setting.id) {
            case BrokenKey:
                broken = setting.value != 0f;
                break;
            case RadboltThresholdKey:
                if (building.TryGetComponent<HighEnergyParticleSpawner>(out var spawner)) {
                    spawner.particleThreshold = setting.value;
                }
                break;
            case ActiveBelowKey:
                if (building.TryGetComponent<LogicTemperatureSensor>(out var sensor)) {
                    sensor.Threshold = setting.value;
                    sensor.ActivateAboveThreshold = false;
                }
                break;
            }
        }
        if (building.TryGetComponent<BuildingHP>(out var hp)) {
            // The components only react to these once they have been spawned.
            hp.StartCoroutine(ApplyAfterSpawn(hp, broken, values));
        }
    }

    private static IEnumerator ApplyAfterSpawn(BuildingHP hp, bool broken, TemplateAmountValue[] values) {
        yield return null;
        yield return null;
        if (hp == null) {
            yield break;
        }
        foreach (var setting in values) {
            var element = setting.id switch {
                FilterCarbonKey => SimHashes.RefinedCarbon,
                FilterDiamondKey => SimHashes.Diamond,
                _ => SimHashes.Vacuum,
            };
            if (element != SimHashes.Vacuum && hp.TryGetComponent<TreeFilterable>(out var filter)) {
                filter.UpdateFilters(new HashSet<Tag> { element.CreateTag() });
            }
        }
        if (broken) {
            hp.DoDamage(hp.MaxHitPoints);
        }
    }

    // The zones that world generation draws have random edges, but this planetoid has a fixed shape.
    internal static void ReplaceZones(WorldDetailSave detail, Vector2 size) {
        byte biome = detail.overworldCells.Count > 0 ? detail.overworldCells[0].biomeIdx : (byte)0;
        WorldDetailSave.OverworldCell Zone(float fromY, float toY, SubWorld.ZoneType type) =>
            new WorldDetailSave.OverworldCell {
                // half a cell off, so that no cell is on an edge and none of a neighboring world is in it
                poly = new Polygon(new Rect(-0.5f, fromY - 0.5f, size.x, toY - fromY)),
                tags = new TagSet(),
                zoneType = type,
                biomeIdx = biome,
            };
        detail.overworldCells = new List<WorldDetailSave.OverworldCell> {
            Zone(0, SpaceStartsAtY, SubWorld.ZoneType.Barren),
            Zone(SpaceStartsAtY, size.y, SubWorld.ZoneType.Space),
        };
    }

    [HarmonyPatch(typeof(ProcGenGame.Cluster), nameof(ProcGenGame.Cluster.LoadClusterSim))]
    public static class Cluster_LoadClusterSim_Patch {
        public static void Postfix(ProcGenGame.Cluster __instance, List<SimSaveFileStructure> loadedWorlds) {
            if (loadedWorlds.Count != __instance.worlds.Count) {
                return; // the game reports this one itself
            }
            for (int i = 0; i < loadedWorlds.Count; i++) {
                var world = __instance.worlds[i];
                if (world.Settings?.world?.filePath == WorldPath) {
                    ReplaceZones(loadedWorlds[i].worldDetail, new Vector2(world.WorldSize.x, world.WorldSize.y));
                }
            }
        }
    }

    [HarmonyPatch(typeof(GeyserGenericConfig), "GenerateConfigs")]
    public static class GeyserGenericConfig_GenerateConfigs_Patch {
        public static void Postfix(List<GeyserGenericConfig.GeyserPrefabParams> __result) {
            __result.Add(CarbonVolcano());
            GeoTunerConfig.geotunerGeyserSettings[VolcanoType] =
                GeoTunerConfig.CategorySettings[GeoTunerConfig.Category.METALS_CATEGORY];
        }
    }

    [HarmonyPatch(typeof(TemplateLoader), nameof(TemplateLoader.PlaceBuilding))]
    public static class TemplateLoader_PlaceBuilding_Patch {
        public static void Postfix(Prefab prefab, GameObject __result) {
            if (__result != null && prefab?.other_values != null && prefab.other_values.Length > 0) {
                ApplySettings(__result, prefab.other_values);
            }
        }
    }
}
