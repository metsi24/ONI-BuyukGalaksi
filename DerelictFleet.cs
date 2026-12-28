// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace CGSM;

// Six rockets that left Gravis on the day of the meteor and whose crews died in space. They need the
// docking port of Rocketry Expanded, so they only exist while that mod is active.
internal static class DerelictFleet {
    internal const string DockingPortId = "RTB_SpaceStationDockingDoor_Indestructible";
    internal const string TemplatePrefix = "interiors/CGSM_";
    internal const string ScoutId = "vigil";
    internal const string MinerId = "fossor";

    internal class Ship {
        internal string id;
        internal string name;
        internal Func<string> log;   // looked up when it is read, so that it can be translated
        internal SimHashes fuel;     // Vacuum: the engine runs on radbolts
        internal SimHashes oxidizer; // Vacuum: none needed
        internal string[] modules;   // from the engine to the nose
    }

    // Keep in step with tools/gravis_filosu/filo_dis.py, which checks height, speed and range.
    internal static readonly Ship[] Ships = {
        new() { id = ScoutId, name = "Vigil", log = () => Strings.UI.CGSM_FLEET.VIGIL_LOG,
            fuel = SimHashes.Steam, oxidizer = SimHashes.Vacuum, modules = new[] {
            "SteamEngineCluster", "ScannerModule", "ResearchClusterModule", "BatteryModule", "SolarPanelModule",
            "HabitatModuleMedium", "NoseconeBasic" } },
        new() { id = "semina", name = "Semina", log = () => Strings.UI.CGSM_FLEET.SEMINA_LOG,
            fuel = SimHashes.Petroleum, oxidizer = SimHashes.OxyRock, modules = new[] {
            "KeroseneEngineClusterSmall", "SmallOxidizerTank", "SolidCargoBaySmall", "SpecialCargoBayCluster",
            "HabitatModuleMedium", "NoseconeBasic" } },
        new() { id = "sanitas", name = "Sanitas", log = () => Strings.UI.CGSM_FLEET.SANITAS_LOG,
            fuel = SimHashes.Petroleum, oxidizer = SimHashes.OxyRock, modules = new[] {
            "KeroseneEngineCluster", "LiquidFuelTankCluster", "OxidizerTankCluster", "CargoBayCluster",
            "HabitatModuleMedium", "NoseconeBasic" } },
        new() { id = MinerId, name = "Fossor", log = () => Strings.UI.CGSM_FLEET.FOSSOR_LOG,
            fuel = SimHashes.LiquidHydrogen, oxidizer = SimHashes.LiquidOxygen, modules = new[] {
            "HydrogenEngineCluster", "LiquidFuelTankCluster", "OxidizerTankLiquidCluster", "CargoBayCluster",
            "HabitatModuleMedium", "NoseconeHarvest" } },
        new() { id = "nidus", name = "Nidus", log = () => Strings.UI.CGSM_FLEET.NIDUS_LOG,
            fuel = SimHashes.RefinedLipid, oxidizer = SimHashes.OxyRock, modules = new[] {
            "BiodieselEngineCluster", "LiquidFuelTankCluster", "OxidizerTankCluster", "SolidCargoBaySmall",
            "SpecialCargoBayCluster", "SpecialCargoBayCluster", "HabitatModuleMedium", "NoseconeBasic" } },
        new() { id = "aurea", name = "Aurea", log = () => Strings.UI.CGSM_FLEET.AUREA_LOG,
            fuel = SimHashes.Vacuum, oxidizer = SimHashes.Vacuum, modules = new[] {
            "HEPEngine", "ArtifactCargoBay", "SolarPanelModule", "HabitatModuleMedium", "NoseconeBasic" } },
    };

    internal static Ship Find(string id) => Ships.FirstOrDefault(ship => ship.id == id);

    // GetPrefab and GetBuildingDef complain about unknown IDs, TryGetPrefab does not.
    internal static bool IsAvailable =>
        Mod.Instance.gameState.opts.derelictFleet && Assets.TryGetPrefab(DockingPortId) != null;

    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class SaveGame_OnPrefabInit_Patch {
        internal static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<DerelictFleetSpawner>();
    }

    // Part of the prefab, because the game only loads saved components that are.
    [HarmonyPatch(typeof(ClustercraftConfig), nameof(ClustercraftConfig.CreatePrefab))]
    internal static class ClustercraftConfig_CreatePrefab_Patch {
        internal static void Postfix(GameObject __result) => __result.AddOrGet<DerelictShip>();
    }

    // Each ship has a terminal with its last log entry. The one of the scout also knows where the others
    // went. The small seed locker would tell a part of an unrelated story.
    [HarmonyPatch(typeof(LoreBearer), "OnSpawn")]
    internal static class LoreBearer_OnSpawn_Patch {
        internal static void Postfix(LoreBearer __instance) {
            bool isTerminal = __instance.PrefabID() == "PropGravitasDeskPodium";
            if (!isTerminal && __instance.PrefabID() != "PropGravitasSmallSeedLocker") {
                return;
            }
            var world = __instance.GetMyWorld();
            if (world == null || !world.TryGetComponent<DerelictShip>(out var ship) || string.IsNullOrEmpty(ship.ShipId)) {
                return;
            }
            if (!isTerminal) {
                __instance.hideLore = true;
                return;
            }
            string id = ship.ShipId;
            __instance.Internal_SetContent(screen => {
                screen.AddPlainText(Find(id).log());
                if (id == ScoutId) {
                    SaveGame.Instance.GetComponent<DerelictFleetSpawner>().RevealAll();
                }
            });
        }
    }
}

// Where the ships go. Everything here works on plain data, so that it can be checked outside of the game.
internal static class DerelictPlacement {
    internal const int MinHexes = 3;
    internal const int MaxHexes = 6;
    internal const int SpareHexes = 3;
    private const int Spacing = 3;

    // Length of the shortest flight from each hex to one of the planetoids, around all the others.
    internal static Dictionary<AxialI, int> FlightLengths(ICollection<AxialI> map, IEnumerable<AxialI> targets,
                                                          ICollection<AxialI> asteroids) {
        var lengths = new Dictionary<AxialI, int>();
        var queue = new Queue<AxialI>();
        foreach (var target in targets) {
            if (!lengths.ContainsKey(target)) {
                lengths[target] = 0;
                queue.Enqueue(target);
            }
        }
        while (queue.Count > 0) {
            var hex = queue.Dequeue();
            foreach (var direction in AxialI.DIRECTIONS) {
                var next = hex + direction;
                if (map.Contains(next) && !asteroids.Contains(next) && !lengths.ContainsKey(next)) {
                    lengths[next] = lengths[hex] + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return lengths;
    }

    // The first spot is the one closest to `home`. Returns fewer spots if there is no room for more.
    internal static List<AxialI> Choose(int count, List<AxialI> candidates, AxialI home, System.Random random) {
        var chosen = new List<AxialI>();
        for (int spacing = Spacing; spacing > 0 && chosen.Count < count; spacing--) {
            var pool = candidates.OrderBy(_ => random.Next()).ToList();
            if (chosen.Count == 0) {
                pool = pool.OrderBy(hex => AxialUtil.GetDistance(hex, home)).ToList();
            }
            for (int i = 0; i < pool.Count && chosen.Count < count; i++) {
                var hex = pool[i];
                if (chosen.All(other => AxialUtil.GetDistance(hex, other) >= spacing)) {
                    chosen.Add(hex);
                    if (chosen.Count == 1) {
                        pool = pool.OrderBy(_ => random.Next()).ToList();
                        i = -1;
                    }
                }
            }
        }
        return chosen;
    }

    // Moves one of the chosen spots to a random one of `places` that is not too close to the others.
    // Leaves it where it is if there is none.
    internal static bool MoveTo(List<AxialI> chosen, int index, List<AxialI> places, System.Random random) {
        if (index < 0 || index >= chosen.Count) {
            return false;
        }
        for (int spacing = Spacing; spacing > 0; spacing--) {
            foreach (var hex in places.OrderBy(_ => random.Next())) {
                bool free = true;
                for (int i = 0; i < chosen.Count; i++) {
                    free &= i == index || AxialUtil.GetDistance(hex, chosen[i]) >= spacing;
                }
                if (free) {
                    chosen[index] = hex;
                    return true;
                }
            }
        }
        return false;
    }
}

// Knows where the ships are. A ship is only built once its hex is revealed, so nothing of it shows up
// in the game before that, and ships that nobody finds cost nothing.
[SerializationConfig(MemberSerialization.OptIn)]
public class DerelictFleetSpawner : KMonoBehaviour, ISim1000ms {
    private const float RetrySeconds = 60f;

    [Serialize]
    private bool placed;
    [Serialize]
    private List<string> waiting = new();
    [Serialize]
    private List<int> waitingR = new();
    [Serialize]
    private List<int> waitingQ = new();
    [Serialize]
    private List<int> waitingHexes = new();

    private float pause;

    public void Sim1000ms(float dt) {
        if (pause > 0f) {
            pause -= dt;
            return;
        }
        if ((placed && waiting.Count == 0) || !DerelictFleet.IsAvailable || ClusterGrid.Instance == null) {
            pause = RetrySeconds;
            return;
        }
        try {
            if (!placed) {
                Place();
                placed = true;
            }
            SpawnNext();
        } catch (Exception e) {
            Debug.LogException(e);
            pause = RetrySeconds;
        }
    }

    internal void RevealAll() {
        var fog = SaveGame.Instance.GetSMI<ClusterFogOfWarManager.Instance>();
        for (int i = 0; i < waiting.Count; i++) {
            fog.RevealLocation(LocationOf(i), 1);
        }
        pause = 0f;
    }

    private AxialI LocationOf(int i) => new(waitingR[i], waitingQ[i]);

    private void Place() {
        var layout = CustomGameSettings.Instance.GetCurrentQualitySetting(Klei.CustomSettings.CustomGameSettingConfigs.ClusterLayout);
        if (layout == null || !layout.id.Contains("CGSM")) {
            return;
        }
        var grid = ClusterGrid.Instance;
        var asteroids = new HashSet<AxialI>();
        var targets = new List<AxialI>();
        AxialI? moonCenter = null;
        foreach (var world in ClusterManager.Instance.WorldContainers) {
            if (world.IsModuleInterior) {
                continue;
            }
            var location = world.GetMyWorldLocation();
            asteroids.Add(location);
            // moons move away
            if (!MoonSystem.IsMoon(world.worldName)) {
                targets.Add(location);
            }
            if (MoonSystem.IsCenter(world.worldName)) {
                moonCenter = location;
            }
        }
        var lengths = DerelictPlacement.FlightLengths(grid.cellContents.Keys, targets, asteroids);
        var candidates = new List<AxialI>();
        foreach (var length in lengths) {
            if (length.Value >= DerelictPlacement.MinHexes && length.Value <= DerelictPlacement.MaxHexes
                && grid.cellContents[length.Key].Count == 0
                && (moonCenter == null || AxialUtil.GetDistance(length.Key, moonCenter.Value) > OrbitMath.Radius + 1)) {
                candidates.Add(length.Key);
            }
        }
        // in a colony that already knows most of its starmap, some have to be in plain sight
        var hidden = candidates.Where(hex => !grid.IsCellVisible(hex)).ToList();
        if (hidden.Count >= DerelictFleet.Ships.Length) {
            candidates = hidden;
        }
        var random = new System.Random();
        var spots = DerelictPlacement.Choose(DerelictFleet.Ships.Length, candidates,
            ClusterManager.Instance.GetStartWorld().GetMyWorldLocation(), random);
        // The mining ship was hit while it worked, so it is still on top of a mining site.
        var mines = new List<AxialI>();
        foreach (var length in lengths) {
            var contents = grid.cellContents[length.Key];
            if (length.Value >= DerelictPlacement.MinHexes && length.Value <= DerelictPlacement.MaxHexes
                && contents.Count == 1 && contents[0] is HarvestablePOIClusterGridEntity
                && (moonCenter == null || AxialUtil.GetDistance(length.Key, moonCenter.Value) > OrbitMath.Radius + 1)) {
                mines.Add(length.Key);
            }
        }
        var hiddenMines = mines.Where(hex => !grid.IsCellVisible(hex)).ToList();
        DerelictPlacement.MoveTo(spots, Array.FindIndex(DerelictFleet.Ships, ship => ship.id == DerelictFleet.MinerId),
            hiddenMines.Count > 0 ? hiddenMines : mines, random);
        for (int i = 0; i < spots.Count; i++) {
            waiting.Add(DerelictFleet.Ships[i].id);
            waitingR.Add(spots[i].r);
            waitingQ.Add(spots[i].q);
            waitingHexes.Add(lengths[spots[i]] + DerelictPlacement.SpareHexes);
        }
        Util.Log("Placed {0} derelict ships", spots.Count);
    }

    private void SpawnNext() {
        if (DerelictShip.UnderConstruction) {
            return;
        }
        for (int i = 0; i < waiting.Count; i++) {
            if (!ClusterGrid.Instance.IsCellVisible(LocationOf(i))) {
                continue;
            }
            // The game stops with an error if there is no room for the interior.
            var grid = BestFit.GetGridOffset(ClusterManager.Instance.WorldContainers,
                ClusterManager.Instance.PendingRocketInteriorDestructions, TUNING.ROCKETRY.ROCKET_INTERIOR_SIZE, out _);
            if (grid.x > Grid.WidthInCells || grid.y > Grid.HeightInCells) {
                Util.Log("No room for the interior of derelict ship {0}", waiting[i]);
                pause = RetrySeconds;
                return;
            }
            string id = waiting[i];
            var location = LocationOf(i);
            int hexes = waitingHexes[i];
            waiting.RemoveAt(i);
            waitingR.RemoveAt(i);
            waitingQ.RemoveAt(i);
            waitingHexes.RemoveAt(i);
            // these are not the player's rockets
            ClusterManager.MAX_ROCKET_INTERIOR_COUNT = Math.Max(ClusterManager.MAX_ROCKET_INTERIOR_COUNT,
                Math.Min(byte.MaxValue - 1, 16 + DerelictFleet.Ships.Length));
            DerelictShip.Create(id, location, hexes);
            return;
        }
    }
}
