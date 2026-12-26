// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System.Collections.Generic;
using HarmonyLib;

namespace CGSM;

// The game picks a random name for every planetoid. The ones made for this mod are unique places,
// so they keep their own.
internal static class PlanetNames {
    private static readonly Dictionary<string, LocString> Names = new() {
        { "worlds/CGSM.OldHome", Strings.WORLDS.CGSM.OLDHOME_NAME },
        { "worlds/CGSM.LimeMoon", Strings.WORLDS.CGSM.LIMEMOON_NAME },
        { "worlds/CGSM.RimeMoon", Strings.WORLDS.CGSM.RIMEMOON_NAME },
        { "worlds/CGSM.DiamondStrait", Strings.WORLDS.CGSM.DIAMONDSTRAIT_NAME },
        { "worlds/CGSM.IridiumMoonlet", Strings.WORLDS.CGSM.IRIDIUMMOONLET_NAME },
        { "worlds/CGSM.GravitasHome", Strings.WORLDS.CGSM.GRAVITASHOME_NAME },
    };

    internal static string For(string worldPath) =>
        worldPath != null && Names.TryGetValue(worldPath, out var name) ? name.text : null;

    [HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.GetRandomName))]
    public static class WorldContainer_GetRandomName_Patch {
        public static void Postfix(WorldContainer __instance, ref string __result) =>
            __result = For(__instance.worldName) ?? __result;
    }
}
