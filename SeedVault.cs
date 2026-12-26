// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections.Generic;
using Delaunay.Geo;
using HarmonyLib;
using Klei;
using KSerialization;
using ProcGen;
using ProcGenGame;
using TemplateClasses;
using UnityEngine;

namespace CGSM;

// Gravis, the home of Gravitas: what the planetoid and its seed vault need that building templates can't express.
internal static class SeedVault {
    internal const string WorldPath = "worlds/CGSM.GravitasHome";

    // Entries of a template building's other_values; the seed's prefab ID follows the prefix.
    internal const string MutantsPrefix = "CGSM_mutants_";
    internal const string ShowPrefix = "CGSM_show_";
    internal const string LockKey = "CGSM_vaultLock";

    // While a locker is being filled, new mutations are recorded without a message for each of them.
    internal static readonly HashSet<MutantPlant> Quiet = new();

    internal static void ApplySettings(GameObject building, TemplateAmountValue[] values) {
        foreach (var setting in values) {
            if (setting.id.StartsWith(MutantsPrefix)) {
                building.AddOrGet<SeedVaultLocker>().Configure(setting.id.Substring(MutantsPrefix.Length), setting.value);
            } else if (setting.id.StartsWith(ShowPrefix)) {
                building.AddOrGet<SeedVaultPedestal>().Configure(setting.id.Substring(ShowPrefix.Length));
            } else if (setting.id == LockKey) {
                building.AddOrGet<SeedVaultLock>().Configure();
            }
        }
    }

    // Everything above the city and the inside of the crater is open to space. Zones that are added
    // later win. Keep the numbers in step with tools/gravitas_gezegeni/sehir.py.
    internal static void AddSpaceZones(WorldDetailSave detail, Vector2 size) {
        const float SurfaceY = 111.5f;
        byte biome = detail.overworldCells.Count > 0 ? detail.overworldCells[0].biomeIdx : (byte)0;
        void Add(Polygon poly) => detail.overworldCells.Add(new WorldDetailSave.OverworldCell {
            poly = poly,
            tags = new TagSet(),
            zoneType = SubWorld.ZoneType.Space,
            biomeIdx = biome,
        });
        Add(new Polygon(new Rect(-0.5f, SurfaceY, size.x, size.y - SurfaceY - 0.5f)));
        Add(new Polygon(CraterOutline(SurfaceY)));
    }

    internal static List<Vector2> CraterOutline(float surfaceY) {
        const float CenterX = 86f, CenterY = 119f, RadiusX = 26.3f, RadiusY = 40f;
        const int Steps = 24;
        float start = Mathf.Asin((surfaceY - CenterY) / RadiusY);
        var outline = new List<Vector2>();
        for (int i = 0; i <= Steps; i++) {
            float angle = Mathf.Lerp(-Mathf.PI - start, start, i / (float)Steps);
            outline.Add(new Vector2(CenterX + RadiusX * Mathf.Cos(angle), CenterY + RadiusY * Mathf.Sin(angle)));
        }
        return outline;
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
                    AddSpaceZones(loadedWorlds[i].worldDetail, new Vector2(world.WorldSize.x, world.WorldSize.y));
                }
            }
        }
    }

    internal static IEnumerable<Klei.AI.PlantMutation> MutationsOf(string plantId) {
        foreach (var mutation in Db.Get().PlantMutations.resources) {
            if (!mutation.originalMutation && !mutation.restrictedPrefabIDs.Contains(plantId)
                && (mutation.requiredPrefabIDs.Count == 0 || mutation.requiredPrefabIDs.Contains(plantId))) {
                yield return mutation;
            }
        }
    }

    // The components are part of the prefabs, because the game only loads saved components that are.
    [HarmonyPatch(typeof(StorageLockerSmartConfig), nameof(StorageLockerSmartConfig.DoPostConfigureComplete))]
    public static class StorageLockerSmartConfig_Patch {
        public static void Postfix(GameObject go) => go.AddOrGet<SeedVaultLocker>();
    }

    [HarmonyPatch(typeof(ItemPedestalConfig), nameof(ItemPedestalConfig.DoPostConfigureComplete))]
    public static class ItemPedestalConfig_Patch {
        public static void Postfix(GameObject go) => go.AddOrGet<SeedVaultPedestal>();
    }

    [HarmonyPatch(typeof(BunkerDoorConfig), nameof(BunkerDoorConfig.DoPostConfigureComplete))]
    public static class BunkerDoorConfig_Patch {
        public static void Postfix(GameObject go) => go.AddOrGet<SeedVaultLock>();
    }

    [HarmonyPatch(typeof(POIDoorInternalConfig), nameof(POIDoorInternalConfig.DoPostConfigureComplete))]
    public static class POIDoorInternalConfig_Patch {
        public static void Postfix(GameObject go) => go.AddOrGet<SeedVaultLock>();
    }

    [HarmonyPatch(typeof(TemplateLoader), nameof(TemplateLoader.PlaceBuilding))]
    public static class TemplateLoader_PlaceBuilding_Patch {
        public static void Postfix(Prefab prefab, GameObject __result) {
            if (__result != null && prefab?.other_values != null) {
                ApplySettings(__result, prefab.other_values);
            }
        }
    }

    [HarmonyPatch(typeof(PlantSubSpeciesCatalog), nameof(PlantSubSpeciesCatalog.DiscoverSubSpecies))]
    public static class PlantSubSpeciesCatalog_DiscoverSubSpecies_Patch {
        public static bool Prefix(PlantSubSpeciesCatalog.SubSpeciesInfo newSubSpeciesInfo, MutantPlant source,
                Dictionary<Tag, List<PlantSubSpeciesCatalog.SubSpeciesInfo>> ___discoveredSubspeciesBySpecies,
                HashSet<Tag> ___identifiedSubSpecies) {
            if (!Quiet.Remove(source)) {
                return true;
            }
            if (___discoveredSubspeciesBySpecies.TryGetValue(newSubSpeciesInfo.speciesID, out var known)
                && !known.Contains(newSubSpeciesInfo)) {
                known.Add(newSubSpeciesInfo);
            }
            // Gravitas labeled its own collection
            ___identifiedSubSpecies.Add(newSubSpeciesInfo.ID);
            source.UpdateNameAndTags();
            return false;
        }
    }

    // A locked vault door only listens to its automation port.
    [HarmonyPatch(typeof(Door), nameof(Door.QueueStateChange))]
    public static class Door_QueueStateChange_Patch {
        public static bool Prefix(Door __instance) =>
            !__instance.TryGetComponent<SeedVaultLock>(out var vaultLock) || !vaultLock.IsLocked;
    }
}

// Fills the locker once the vault is seen for the first time, so that nothing about its content
// shows up in the game before that.
[SerializationConfig(MemberSerialization.OptIn)]
public class SeedVaultLocker : KMonoBehaviour, ISim1000ms {
    [Serialize]
    private string seedId;
    [Serialize]
    private float unitsEach;

    internal void Configure(string seed, float units) {
        seedId = seed;
        unitsEach = units;
    }

    public void Sim1000ms(float dt) {
        if (string.IsNullOrEmpty(seedId) || !Grid.IsVisible(Grid.PosToCell(this))) {
            return;
        }
        string id = seedId;
        seedId = null;
        var prefab = Assets.TryGetPrefab(id);
        if (prefab == null || !prefab.TryGetComponent<MutantPlant>(out var species)
            || !TryGetComponent<Storage>(out var storage)) {
            return;
        }
        DiscoveredResources.Instance.Discover(id);
        if (TryGetComponent<TreeFilterable>(out var filter)) {
            filter.UpdateFilters(new HashSet<Tag> { id });
        }
        float total = 0f;
        foreach (var mutation in SeedVault.MutationsOf(species.SpeciesID.Name)) {
            var seeds = global::Util.KInstantiate(prefab, transform.position);
            var mutant = seeds.GetComponent<MutantPlant>();
            mutant.SetSubSpecies(new List<string> { mutation.Id });
            mutant.Analyze();
            SeedVault.Quiet.Add(mutant);
            seeds.SetActive(true);
            var element = seeds.GetComponent<PrimaryElement>();
            element.Units = unitsEach;
            element.Temperature = GetComponent<PrimaryElement>().Temperature;
            total += element.Mass;
            storage.Store(seeds, hide_popups: true);
        }
        // full, so that nobody carries more seeds in
        if (TryGetComponent<StorageLocker>(out var locker)) {
            locker.UserMaxCapacity = total;
        }
    }
}

// Shows an ordinary seed on the pedestal, to tell which plant the locker next to it is for.
[SerializationConfig(MemberSerialization.OptIn)]
public class SeedVaultPedestal : KMonoBehaviour, ISim1000ms {
    [Serialize]
    private string seedId;

    internal void Configure(string seed) => seedId = seed;

    public void Sim1000ms(float dt) {
        if (string.IsNullOrEmpty(seedId)) {
            return;
        }
        var prefab = Assets.TryGetPrefab(seedId);
        seedId = null;
        if (prefab == null || !TryGetComponent<Storage>(out var storage)
            || !TryGetComponent<SingleEntityReceptacle>(out var receptacle) || receptacle.Occupant != null) {
            return;
        }
        var seed = global::Util.KInstantiate(prefab, transform.position);
        seed.SetActive(true);
        storage.Store(seed, hide_popups: true);
        receptacle.ForceDeposit(seed);
    }
}

// Keeps a door shut and in one piece until its automation port gets a green signal.
[SerializationConfig(MemberSerialization.OptIn)]
public class SeedVaultLock : KMonoBehaviour, ISim1000ms {
    private static readonly AccessTools.FieldRef<Door, Door.ControlState> RequestedState =
        AccessTools.FieldRefAccess<Door, Door.ControlState>("requestedState");
    private static readonly System.Action<Door> ApplyRequestedState =
        AccessTools.MethodDelegate<System.Action<Door>>(AccessTools.Method(typeof(Door), "ApplyRequestedControlState"));

    [Serialize]
    private bool locked;

    internal bool IsLocked => locked;

    internal void Configure() {
        locked = true;
        Apply();
    }

    protected override void OnSpawn() {
        base.OnSpawn();
        if (locked) {
            Apply();
        }
    }

    private void Apply() {
        if (TryGetComponent<Deconstructable>(out var deconstructable)) {
            deconstructable.allowDeconstruction = false;
        }
    }

    public void Sim1000ms(float dt) {
        if (!locked || !TryGetComponent<Door>(out var door)) {
            return;
        }
        if (TryGetComponent<LogicPorts>(out var ports) && ports.GetInputValue(Door.OPEN_CLOSE_PORT_ID) > 0) {
            locked = false;
            if (TryGetComponent<Deconstructable>(out var deconstructable)) {
                deconstructable.allowDeconstruction = true;
            }
        } else if (door.CurrentState != Door.ControlState.Locked) {
            RequestedState(door) = Door.ControlState.Locked;
            ApplyRequestedState(door);
        }
    }
}
