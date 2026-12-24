// Copyright © 2026 Mike Brown; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Linq;
using Klei;
using ProcGen;

namespace CGSM;

internal static class MiniBaseWorldMixing
{
    private static Dictionary<PlanetoidType, WorldMixingSettings> variants = new();

    internal static void Configure(Options options, string contentPath)
    {
        var selected = new Dictionary<PlanetoidType, WorldMixingSettings>();
        if (options.useMiniBaseFEWorlds && Util.IsModEnabled(Planetoids.MiniBaseFEModId)) {
            var directory = FileSystem.CombineAndNormalize(contentPath, "worldgen",
                Planetoids.MiniBaseFEModId, WorldMixingSettings.directory);
            var files = new List<FileHandle>();
            FileSystem.GetFiles(directory, "*.yaml", files);
            foreach (var file in files) {
                var variant = YamlIO.LoadFile<WorldMixingSettings>(file);
                if (PlanetoidInfos.TryLookupTypeByWorldPath(variant?.world, out var type)) {
                    variant.isModded = true;
                    selected[Planetoids.NormalizeForMixing(type)] = variant;
                }
            }
        }
        variants = selected;
    }

    // Keep each standard setting's ID so existing Scramble selections still refer to it.
    // The cache supplies its name, description, icon and world to both the UI and worldgen.
    internal static void ReplaceSettings(List<string> referencedWorlds)
    {
        if (variants.Count == 0)
            return;

        var settings = SettingsCache.worldMixingSettings;
        foreach (var entry in settings.ToList()) {
            if (entry.Key.Contains("::") ||
                !System.IO.Path.GetFileName(entry.Key).StartsWith("CGSM.", StringComparison.OrdinalIgnoreCase))
                continue;

            if (TryGetVariant(entry.Value?.world, out var variant) && entry.Value != variant) {
                settings[entry.Key] = variant;
                if (!referencedWorlds.Contains(variant.world))
                    referencedWorlds.Add(variant.world);
            }
        }
    }

    internal static bool TryGetPlacementVariant(WorldPlacement placement, ClusterLayout cluster,
                                               out WorldMixingSettings variant)
    {
        return TryGetVariant(placement.world, out variant)
            && !string.Equals(placement.world, variant.world, StringComparison.OrdinalIgnoreCase)
            && !Planetoids.IsStartWorld(placement, cluster.GetStartWorld())
            && !Planetoids.IsWarpWorld(placement.world);
    }

    private static bool TryGetVariant(string worldPath, out WorldMixingSettings variant)
    {
        variant = null;
        return variants.Count > 0 && PlanetoidInfos.TryLookupTypeByWorldPath(worldPath, out var type)
            && variants.TryGetValue(Planetoids.NormalizeForMixing(type), out variant);
    }
}
