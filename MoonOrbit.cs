// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CGSM;

// Moves the moons of the moon system by one hex every few cycles, together with everything that
// lives by their location. OrbitPlanner makes the decisions, this applies them to the game.
//
// There is nothing to save: a moon's location is part of the save, and the next hex follows from it.
internal static class MoonOrbit {
    private const int CyclesPerHex = 10;

    private const int NewDayHash = 631075836;
    private const int FogOfWarRevealedHash = -1991583975;
    private const int DestinationChangedHash = (int) GameHashes.ClusterDestinationChanged;

    // The moons' hexes are at 3 or 2.65 hexes from the center. Drawing their icons in between makes
    // a true circle and never leaves the hex.
    private const float DrawnRadius = 2.8f;
    private const float HexDistance = 1.7320508f;

    // The grid is already up to date when the events are sent.
    private static bool gridUpToDate;
    // Rockets carried along by a moon didn't arrive anywhere. Without this a landed rocket would
    // "reach" the asteroid it is on, and take off again if it is on a round trip.
    private static bool notAnArrival;

    private static readonly AccessTools.FieldRef<ClusterGridEntity, AxialI> LocationRef =
        AccessTools.FieldRefAccess<ClusterGridEntity, AxialI>("m_location");
    private static readonly AccessTools.FieldRef<ClusterDestinationSelector, AxialI> DestinationRef =
        AccessTools.FieldRefAccess<ClusterDestinationSelector, AxialI>("m_destination");
    private static readonly AccessTools.FieldRef<RocketClusterDestinationSelector, AxialI> PreviousDestinationRef =
        AccessTools.FieldRefAccess<RocketClusterDestinationSelector, AxialI>("m_prevDestination");
    private static readonly AccessTools.FieldRef<ClusterTraveler, List<AxialI>> CachedPathRef =
        AccessTools.FieldRefAccess<ClusterTraveler, List<AxialI>>("m_cachedPath");
    private static readonly AccessTools.FieldRef<LogicClusterLocationSensor, List<AxialI>> SensorLocationsRef =
        AccessTools.FieldRefAccess<LogicClusterLocationSensor, List<AxialI>>("activeLocations");
    private static readonly FieldInfo MeteorSpeedField =
        AccessTools.Field(typeof(ClusterMapMeteorShower.Instance), "Speed");
    private static readonly MethodInfo CheckHarvestingEndedMethod =
        AccessTools.Method(typeof(RocketClusterDestinationSelector), "CheckAndReturnRocketIfHarvestingEnded");

    private class Traveler {
        public ClusterTraveler traveler;
        public ClusterGridEntity entity;
        public ClusterDestinationSelector selector;
        public Clustercraft craft;
        public Flyer before;
        public FlyerMove after;

        public bool Moved => after.location != before.location;
        public bool Changed => Moved || after.destination != before.destination;
    }

    private static void OnNewDay(object _) {
        if (GameClock.Instance.GetCycle() % CyclesPerHex != 0) {
            return;
        }
        try {
            Step();
        } catch (Exception e) {
            Debug.LogException(e);
        } finally {
            gridUpToDate = false;
            notAnArrival = false;
        }
    }

    private static void FindSystem(out ClusterGridEntity center, List<ClusterGridEntity> moons) {
        center = null;
        if (ClusterManager.Instance == null) {
            return;
        }
        foreach (var world in ClusterManager.Instance.WorldContainers) {
            if (world == null || world.IsModuleInterior) {
                continue;
            }
            if (MoonSystem.IsCenter(world.worldName)) {
                center = world.GetComponent<ClusterGridEntity>();
            } else if (MoonSystem.IsMoon(world.worldName)) {
                moons?.Add(world.GetComponent<ClusterGridEntity>());
            }
        }
    }

    private static void Step() {
        var grid = ClusterGrid.Instance;
        var moons = new List<ClusterGridEntity>();
        FindSystem(out var center, moons);
        if (grid == null || center == null) {
            return;
        }

        var steps = new List<MoonStep>();
        for (int i = moons.Count - 1; i >= 0; i--) {
            var from = moons[i].Location;
            if (!OrbitMath.TryNext(center.Location, from, out var to)) {
                moons.RemoveAt(i);
                continue;
            }
            if (!IsFree(to)) {
                Util.Log("MoonOrbit: {0} is in the way of a moon", to);
                return;
            }
            steps.Insert(0, new MoonStep { from = from, to = to, known = grid.IsCellVisible(from) });
        }
        if (steps.Count == 0) {
            return;
        }

        // Before the move, or else the game would announce the moon as a newly found world.
        var fog = SaveGame.Instance.GetSMI<ClusterFogOfWarManager.Instance>();
        foreach (var step in steps) {
            if (step.known) {
                fog.RevealLocation(step.to, 1);
            }
        }

        var travelers = new List<Traveler>();
        foreach (ClusterTraveler traveler in Components.ClusterTravelers) {
            var found = Describe(traveler);
            if (found != null) {
                travelers.Add(found);
            }
        }

        for (int i = 0; i < moons.Count; i++) {
            Relocate(moons[i], steps[i].to);
        }
        MoveTravelers(travelers, steps);
        UpdateBuildings(steps);
        // every path may lead through a hex that a moon left or entered
        foreach (var t in travelers) {
            CachedPathRef(t.traveler) = null;
            _ = t.traveler.CurrentPath;
            if (t.Changed) {
                KeepArrivalTime(t);
            }
        }

        gridUpToDate = true;
        notAnArrival = true;
        for (int i = 0; i < moons.Count; i++) {
            moons[i].positionDirty = true;
            moons[i].SendClusterLocationChangedEvent(steps[i].from, steps[i].to);
        }
        foreach (var t in travelers) {
            if (t.Changed) {
                Notify(t);
            }
        }
        gridUpToDate = false;
        notAnArrival = false;

        // An unknown moon that moved into view is found the usual way.
        foreach (var step in steps) {
            if (step.known || !grid.IsCellVisible(step.to)) {
                continue;
            }
            if (OrbitMath.Neighbors(step.to).Any(hex => grid.IsValidCell(hex) && !grid.IsCellVisible(hex))) {
                fog.RevealLocation(step.to, 1);
            } else {
                Game.Instance.BoxingTrigger(FogOfWarRevealedHash, step.to);
            }
        }
        Util.LogDbg("MoonOrbit: moved {0} moons and {1} of {2} travelers", moons.Count,
                    travelers.Count(t => t.Changed), travelers.Count);
    }

    private static bool IsFree(AxialI hex) {
        var grid = ClusterGrid.Instance;
        return grid.IsValidCell(hex) && grid.GetAsteroidAtCell(hex) == null;
    }

    private static bool IsPointOfInterest(AxialI hex) {
        var grid = ClusterGrid.Instance;
        return grid.IsValidCell(hex) && grid.GetEntityOfLayerAtCell(hex, EntityLayer.POI) != null
            || StarmapHexCellInventory.AllInventories.TryGetValue(hex, out var inventory)
               && inventory != null && inventory.ItemCount > 0;
    }

    private static Traveler Describe(ClusterTraveler traveler) {
        if (traveler == null || !traveler.TryGetComponent(out ClusterGridEntity entity)
            || !traveler.TryGetComponent(out ClusterDestinationSelector selector)
            || !ClusterGrid.Instance.IsValidCell(entity.Location)) {
            return null;
        }

        var craft = entity as Clustercraft;
        var flyer = new Flyer {
            location = entity.Location,
            destination = selector.GetDestination(),
            canMove = true,
            maxPath = int.MaxValue,
            pathLength = traveler.CurrentPath?.Count ?? -1
        };
        if (craft != null) {
            flyer.landed = craft.Status != Clustercraft.CraftStatus.InFlight;
            float range = craft.ModuleInterface.Range / ClusterGrid.NodeDistanceScale + 0.001f;
            flyer.canMove = range >= 1f;
            // the last hex, onto the asteroid, takes no fuel
            flyer.maxPath = Mathf.FloorToInt(Mathf.Min(range + traveler.GetMoveProgress(), 10000f))
                + (selector.HasAsteroidDestination() ? 1 : 0);
        }
        return new Traveler {
            traveler = traveler, entity = entity, selector = selector, craft = craft, before = flyer
        };
    }

    private static void MoveTravelers(List<Traveler> travelers, List<MoonStep> steps) {
        foreach (var t in travelers) {
            var planner = new OrbitPlanner(steps, IsFree, IsPointOfInterest, (from, to) =>
                ClusterGrid.Instance.GetPath(from, to, t.selector)?.Count ?? -1);
            t.after = planner.Plan(t.before);
            Relocate(t.entity, t.after.location);
            if (t.selector is EntityClusterDestinationSelector) {
                // follows its target by itself
                t.after.destination = t.selector.GetDestination();
                t.after.arrived = false;
            }
            DestinationRef(t.selector) = t.after.destination;
            if (t.selector is RocketClusterDestinationSelector rocketSelector) {
                PreviousDestinationRef(rocketSelector) =
                    planner.MapDestination(PreviousDestinationRef(rocketSelector));
            }
        }
    }

    // Moves an entity without telling anyone.
    private static void Relocate(ClusterGridEntity entity, AxialI location) {
        var old = entity.Location;
        if (old == location) {
            return;
        }
        ClusterGrid.Instance.cellContents[old].Remove(entity);
        ClusterGrid.Instance.cellContents[location].Add(entity);
        LocationRef(entity) = location;
    }

    private static void UpdateBuildings(List<MoonStep> steps) {
        var planner = new OrbitPlanner(steps, IsFree, IsPointOfInterest, (_, _) => -1);
        foreach (var selector in UnityEngine.Object.FindObjectsByType<ClusterDestinationSelector>(FindObjectsSortMode.None)) {
            if (selector.TryGetComponent(out ClusterTraveler _)) {
                continue;
            }
            var old = DestinationRef(selector);
            var mapped = planner.MapDestination(old);
            DestinationRef(selector) = mapped;
            // a launcher remembers its path, which also changes when it is on a moon itself
            if (mapped != old || selector.TryGetComponent(out RailGun _)) {
                selector.BoxingTrigger(DestinationChangedHash, mapped);
            }
        }

        foreach (var sensor in UnityEngine.Object.FindObjectsByType<LogicClusterLocationSensor>(FindObjectsSortMode.None)) {
            var locations = SensorLocationsRef(sensor);
            foreach (var step in steps) {
                if (locations != null && locations.Remove(step.from) && !locations.Contains(step.to)) {
                    locations.Add(step.to);
                }
            }
        }
    }

    // Meteor showers are announced with a time of impact.
    private static void KeepArrivalTime(Traveler t) {
        var shower = t.entity.GetSMI<ClusterMapMeteorShower.Instance>();
        if (shower == null || t.traveler.CurrentPath == null) {
            return;
        }
        float distance = (t.traveler.CurrentPath.Count - t.traveler.GetMoveProgress()) * ClusterGrid.NodeDistanceScale;
        float time = shower.ArrivalTime - GameUtil.GetCurrentTimeInCycles() * 600f;
        if (distance > 0f && time > 1f) {
            MeteorSpeedField.SetValue(shower, distance / time);
        }
    }

    private static void Notify(Traveler t) {
        if (t.Moved) {
            notAnArrival = !t.after.arrived;
            t.entity.SendClusterLocationChangedEvent(t.before.location, t.after.location);
            notAnArrival = true;
        }

        if (t.craft != null) {
            t.craft.ModuleInterface.TriggerEventOnCraftAndRocket(GameHashes.ClusterDestinationChanged, null);
            if (t.craft.Status == Clustercraft.CraftStatus.Grounded && ClusterMapScreen.Instance != null) {
                // the hidden icon would otherwise fly over from the old hex at the next launch
                var icon = ClusterMapScreen.Instance.GetEntityVisAnim(t.craft);
                if (icon != null) {
                    icon.transform.localPosition = ClusterGrid.Instance.GetPosition(t.craft);
                }
            }
            // a rocket on a round trip waits for a harvest that it may have been moved away from
            if (t.Moved && t.selector is RocketClusterDestinationSelector) {
                CheckHarvestingEndedMethod.Invoke(t.selector, null);
            }
        } else {
            t.selector.BoxingTrigger(DestinationChangedHash, t.after.destination);
        }
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    internal static class Game_OnSpawn_Patch {
        internal static void Postfix() {
            if (DlcManager.FeatureClusterSpaceEnabled()) {
                GameClock.Instance.Subscribe(NewDayHash, OnNewDay);
            }
        }
    }

    [HarmonyPatch(typeof(ClusterGrid), nameof(ClusterGrid.OnClusterLocationChanged))]
    internal static class ClusterGrid_OnClusterLocationChanged_Patch {
        internal static bool Prefix() => !gridUpToDate;
    }

    [HarmonyPatch(typeof(ClusterDestinationSelector), "OnClusterLocationChanged")]
    internal static class ClusterDestinationSelector_OnClusterLocationChanged_Patch {
        internal static bool Prefix() => !notAnArrival;
    }

    [HarmonyPatch(typeof(RocketClusterDestinationSelector), "OnClusterLocationChanged")]
    internal static class RocketClusterDestinationSelector_OnClusterLocationChanged_Patch {
        internal static bool Prefix() => !notAnArrival;
    }

    [HarmonyPatch(typeof(ClusterGrid), nameof(ClusterGrid.GetPosition))]
    internal static class ClusterGrid_GetPosition_Patch {
        internal static void Postfix(ClusterGridEntity entity, ref Vector3 __result) {
            if (entity is not AsteroidGridEntity || !entity.TryGetComponent(out WorldContainer world)
                || !MoonSystem.IsMoon(world.worldName)) {
                return;
            }
            FindSystem(out var center, null);
            if (center != null) {
                __result = OnCircle(center.Location, entity.Location, __result);
            }
        }
    }

    internal static Vector3 OnCircle(AxialI center, AxialI moon, Vector3 hexPosition) {
        if (AxialUtil.GetDistance(center, moon) != OrbitMath.Radius) {
            return hexPosition;
        }
        var origin = AxialUtil.AxialToWorld(center.R, center.Q);
        var offset = hexPosition - origin;
        return origin + offset * (DrawnRadius * HexDistance / offset.magnitude);
    }

    // Debris fields that appear during the game must not end up under a moon.
    [HarmonyPatch(typeof(LargeImpactorEvent), "IsSuitablePOISpawnLocation")]
    internal static class LargeImpactorEvent_IsSuitablePOISpawnLocation_Patch {
        internal static void Postfix(AxialI location, ref bool __result) {
            if (!__result) {
                return;
            }
            FindSystem(out var center, null);
            if (center != null && AxialUtil.GetDistance(center.Location, location) == OrbitMath.Radius) {
                __result = false;
            }
        }
    }
}
