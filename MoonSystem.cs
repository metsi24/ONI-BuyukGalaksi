// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace CGSM;

// A planetoid with two moons on opposite sides of a ring around it. MoonOrbit moves them.
internal static class MoonSystem {
    internal const string CenterWorldPath = "worlds/CGSM.OldHome";
    internal static readonly string[] MoonWorldPaths = {
        "worlds/CGSM.LimeMoon", "worlds/CGSM.RimeMoon"
    };

    internal static bool Contains(PlanetoidType type) => type == PlanetoidType.OldHome || IsMoon(type);

    internal static bool IsPartOfSystem(string worldPath) =>
        PlanetoidInfos.TryLookupTypeByWorldPath(worldPath, out var type) && Contains(type);

    internal static bool IsCenter(string worldPath) =>
        PlanetoidInfos.TryLookupTypeByWorldPath(worldPath, out var type) && type == PlanetoidType.OldHome;

    internal static bool IsMoon(string worldPath) =>
        PlanetoidInfos.TryLookupTypeByWorldPath(worldPath, out var type) && IsMoon(type);

    private static bool IsMoon(PlanetoidType type) =>
        type == PlanetoidType.LimeMoon || type == PlanetoidType.RimeMoon;
}

// Puts the moons on the ring around their planetoid and clears it of everything else.
internal static class MoonPlacement {
    // `worlds` and `pois` are changed in place. Worlds that must not be moved are in `pinned`.
    // Returns the ring to put the moons on, or null if there is no way to keep it clear.
    internal static List<AxialI> ClearRing(int numRings, AxialI center, IList<AxialI> worlds,
                                           ICollection<int> pinned, Dictionary<AxialI, string> pois) {
        var map = AxialUtil.GetAllPointsWithinRadius(AxialI.ZERO, numRings - 1);
        var valid = new HashSet<AxialI>(map);
        var ring = AxialUtil.GetRing(center, OrbitMath.Radius);
        // the hexes next to the moons are needed as well
        if (AxialUtil.GetRing(center, OrbitMath.Radius + 1).Any(hex => !valid.Contains(hex))) {
            return null;
        }

        // The game ignores the buffers once it runs out of room.
        for (int i = 0; i < worlds.Count; i++) {
            if (AxialUtil.GetDistance(worlds[i], center) >= OrbitMath.MinWorldDistance) {
                continue;
            }
            if (pinned.Contains(i)) {
                return null;
            }
            int self = i;
            if (!TryFindNearest(map, worlds[i], hex =>
                    AxialUtil.GetDistance(hex, center) >= OrbitMath.MinWorldDistance
                    && !pois.ContainsKey(hex)
                    && !worlds.Where((w, j) => j != self && AxialUtil.GetDistance(w, hex) < 3).Any(),
                    out var spot)) {
                return null;
            }
            worlds[i] = spot;
        }

        foreach (var poi in pois.Where(p => AxialUtil.GetDistance(p.Key, center) <= OrbitMath.Radius).ToList()) {
            bool IsClear(AxialI hex, int worldDistance) =>
                AxialUtil.GetDistance(hex, center) > OrbitMath.Radius && !pois.ContainsKey(hex)
                && worlds.All(w => AxialUtil.GetDistance(w, hex) >= worldDistance);
            if (!TryFindNearest(map, poi.Key, hex => IsClear(hex, 3), out var spot)
                && !TryFindNearest(map, poi.Key, hex => IsClear(hex, 1), out spot)) {
                return null;
            }
            pois.Remove(poi.Key);
            pois.Add(spot, poi.Value);
        }
        return ring;
    }

    private static bool TryFindNearest(List<AxialI> map, AxialI from, Func<AxialI, bool> accept,
                                       out AxialI nearest) {
        nearest = from;
        int best = int.MaxValue;
        foreach (var hex in map) {
            int distance = AxialUtil.GetDistance(from, hex);
            if (distance < best && accept(hex)) {
                best = distance;
                nearest = hex;
            }
        }
        return best != int.MaxValue;
    }

    [HarmonyPatch(typeof(ProcGenGame.Cluster), nameof(ProcGenGame.Cluster.AssignClusterLocations))]
    internal static class Cluster_AssignClusterLocations_Patch {
        // Leave the moons out of the game's own placement. They come last, so the other worlds
        // still line up with the cluster layout.
        internal static void Prefix(ProcGenGame.Cluster __instance, out List<ProcGenGame.WorldGen> __state) {
            __state = null;
            var worlds = __instance.worlds;
            if (!worlds.Any(w => MoonSystem.IsCenter(w.Settings.world.filePath))) {
                return;
            }
            __state = new List<ProcGenGame.WorldGen>();
            while (worlds.Count > 0
                   && MoonSystem.IsMoon(worlds[worlds.Count - 1].Settings.world.filePath)) {
                __state.Insert(0, worlds[worlds.Count - 1]);
                worlds.RemoveAt(worlds.Count - 1);
            }
        }

        internal static void Postfix(ProcGenGame.Cluster __instance, bool __result, int ___seed,
                                     List<ProcGenGame.WorldGen> __state) {
            if (!__result || __state == null || __state.Count == 0) {
                return;
            }

            var center = __instance.worlds.First(w => MoonSystem.IsCenter(w.Settings.world.filePath));
            var others = __instance.worlds.Where(w => w != center).ToList();
            var locations = others.Select(w => w.GetClusterLocation()).ToList();
            var pinned = new HashSet<int> { others.IndexOf(__instance.currentWorld) };
            var ring = ClearRing(__instance.numRings, center.GetClusterLocation(), locations, pinned,
                                 __instance.poiPlacements);
            if (ring != null) {
                for (int i = 0; i < others.Count; i++) {
                    others[i].SetClusterLocation(locations[i]);
                }
                int first = new KRandom(___seed).Next(ring.Count);
                for (int i = 0; i < __state.Count; i++) {
                    __state[i].SetClusterLocation(ring[(first + i * ring.Count / __state.Count) % ring.Count]);
                }
                return;
            }

            // Moons that aren't on the ring stay where they are for good.
            Util.Log("MoonPlacement: no room for the orbit around {0}", center.GetClusterLocation());
            var taken = new HashSet<AxialI>(__instance.worlds.Select(w => w.GetClusterLocation()));
            taken.UnionWith(__instance.poiPlacements.Keys);
            foreach (var moon in __state) {
                var spot = AxialUtil.GetAllPointsWithinRadius(AxialI.ZERO, __instance.numRings - 1)
                    .Where(hex => !taken.Contains(hex)
                                  && AxialUtil.GetDistance(hex, center.GetClusterLocation()) != OrbitMath.Radius)
                    .OrderByDescending(hex => taken.Min(t => AxialUtil.GetDistance(t, hex)))
                    .First();
                moon.SetClusterLocation(spot);
                taken.Add(spot);
            }
        }

        internal static void Finalizer(ProcGenGame.Cluster __instance, List<ProcGenGame.WorldGen> __state) {
            if (__state != null) {
                __instance.worlds.AddRange(__state);
            }
        }
    }
}
