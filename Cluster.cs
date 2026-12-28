// Copyright © 2023,2026 Mike Brown; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Text;

namespace CGSM;

public class Cluster {
    public int radius { get; set; }
    public PlanetoidPlacement start { get; set; }
    public PlanetoidPlacement warp { get; set; }
    public List<PlanetoidPlacement> others { get; set; }
    public List<POIGroup> poiGroups { get; set; }
    public string name { get; set; }
    public bool storyTraits { get; set; }
    public int difficulty { get; set; }
    public enum PlacePriority {
        Start, Warp, FirstOther
    };
    public PlacePriority placePriority;

    public Cluster(string name, Options opts) {
        this.initCommon(name);
        this.radius = opts.starmapRadius;

        if (opts.warpPlanetoid == (WarpPlanetoidType) opts.startPlanetoid) {
            Util.Log("Warning: starting planetoid and warp planetoid are the same; this is untested");
        }

        if (opts.startPlanetoid == StartPlanetoidType.Marshy ||
            opts.startPlanetoid == StartPlanetoidType.Tundra) {
            this.storyTraits = false;
        }
        this.start = new PlanetoidPlacement(opts.startPlanetoid, 2);
        this.warp = new PlanetoidPlacement(opts.warpPlanetoid, 2, 4, 4);
        addOtherPlanets(opts);
        addPOIGroups(opts);

        Util.LogDbg("Created cluster {0}", this);
    }
    // empty cluster
    public Cluster(string nameIn, int radiusIn) {
        this.initCommon(nameIn);
        this.radius = radiusIn;
    }

    public bool hasOtherPlanetoid(PlanetoidType pType) {
        foreach (var placement in this.others) {
            if (placement.planetoid.Type() == pType) {
                return true;
            }
        }

        return false;
    }

    public bool hasAnyPlanetoid(PlanetoidType pType) {
        if (this.start.planetoid.Type() == pType) {
            return true;
        }
        if (this.warp.planetoid.Type() == pType) {
            return true;
        }

        return hasOtherPlanetoid(pType);
    }

    public void remove(PlanetoidType pType) {
        int idx = 0;
        bool found = false;

        foreach (var placement in this.others) {
            if (placement.planetoid.Type() == pType) {
                found = true;
                break;
            }
            idx++;
        }
        if (found) {
            this.others.RemoveAt(idx);
        }
    }

    private void initCommon(string nameIn) {
        this.poiGroups = new List<POIGroup>();
        this.others = new List<PlanetoidPlacement>();
        this.name = nameIn;
        this.storyTraits = true;
        this.difficulty = 5;
        this.placePriority = PlacePriority.Start;
    }

    // Other planets are effectively "mix-in placeholders": each one can be turned off or replaced
    // in the Scramble DLCs menu. Listed in the order they are added until numOtherPlanetoids is
    // reached.
    private static readonly PlanetoidType[] OtherPlanetoidOrder = {
        PlanetoidType.Tundra, // holds the temporal tear opener
        PlanetoidType.Marshy,
        PlanetoidType.Moo,
        PlanetoidType.Water,
        PlanetoidType.Superconductive,
        PlanetoidType.MiniRegolith,
        PlanetoidType.Desolands,
        PlanetoidType.Flipped,
        PlanetoidType.MetallicSwampy,
        PlanetoidType.CeresMixing,
        PlanetoidType.PrehistoricMixing,
        PlanetoidType.AquaticMixing,
        PlanetoidType.FrozenForest,
        PlanetoidType.RadioactiveOcean,
        PlanetoidType.IrradiatedForest,
        PlanetoidType.IrradiatedSwamp,
        PlanetoidType.IrradiatedMarsh,
        PlanetoidType.MiniShatteredGeo,
    };

    // The first of these that gets added is placed close to the start.
    private static readonly HashSet<PlanetoidType> InnerCandidates = new() {
        PlanetoidType.Desolands, PlanetoidType.Flipped, PlanetoidType.MetallicSwampy,
        PlanetoidType.FrozenForest, PlanetoidType.RadioactiveOcean,
    };

    // Rings used by the original 17 radius default. Anything that should stay reachable in the
    // early game keeps to these no matter how large the starmap is.
    private const int ReferenceRadius = 17;

    private void addOtherPlanets(Options opts) {
        int outerCount = 0;
        bool innerAdded = false;

        // Goes first so that it gets its spot before the starmap fills up. Its moons are placed by
        // MoonPlacement and take no room from the others.
        this.others.Add(new PlanetoidPlacement(PlanetoidType.OldHome, PlanetoidCategory.Other,
                                               OrbitMath.MinWorldDistance - 1,
                                               OrbitMath.MinWorldDistance,
                                               Math.Min(this.radius - 5, 11), false));
        // Meant for hydrogen rockets, so it stays far out.
        this.others.Add(new PlanetoidPlacement(PlanetoidType.DiamondStrait, PlanetoidCategory.Other,
                                               outerPlanetBuffer(opts), this.radius - 6,
                                               this.radius - 2, false));
        // As remote as the diamond factory: iridium takes a crew with the best digging skills.
        this.others.Add(new PlanetoidPlacement(PlanetoidType.IridiumMoonlet, PlanetoidCategory.Other,
                                               outerPlanetBuffer(opts), this.radius - 6,
                                               this.radius - 2, false));
        // Farther than the usual planetoids, but short of the rim: its seeds are worth a long trip.
        this.others.Add(new PlanetoidPlacement(PlanetoidType.GravitasHome, PlanetoidCategory.Other,
                                               outerPlanetBuffer(opts), Math.Max(5, this.radius - 10),
                                               this.radius - 4, false));
        int numWithoutMoons = opts.numOtherPlanetoids - MoonSystem.MoonWorldPaths.Length;

        foreach (var planetoidType in OtherPlanetoidOrder) {
            if (this.others.Count >= numWithoutMoons) {
                break;
            }
            if (!canAddOtherPlanet(planetoidType)) {
                continue;
            }

            if (!innerAdded && InnerCandidates.Contains(planetoidType)) {
                innerAdded = true;
                this.others.Add(new PlanetoidPlacement(planetoidType, PlanetoidCategory.Other, 2, 2,
                                                       Math.Min(this.radius, ReferenceRadius) - 5, true));
                continue;
            }

            // Every other outer planetoid may use the whole starmap, the rest stay nearer.
            int maxRing = this.radius - 2;
            if (outerCount % 2 == 0) {
                maxRing = Math.Min(maxRing, ReferenceRadius - 2);
            }
            outerCount++;
            this.others.Add(new PlanetoidPlacement(planetoidType, PlanetoidCategory.Other,
                                                   outerPlanetBuffer(opts), 5, maxRing, false));
        }

        foreach (var moon in new[] { PlanetoidType.LimeMoon, PlanetoidType.RimeMoon }) {
            this.others.Add(new PlanetoidPlacement(moon, PlanetoidCategory.Other, 2,
                                                   OrbitMath.MinWorldDistance - OrbitMath.Radius,
                                                   this.radius - 2, false));
        }
    }

    // Empty hexes to keep around outer planetoids. Small starmaps with many planetoids would run
    // out of room with the usual 4.
    private int outerPlanetBuffer(Options opts) {
        if (this.radius >= 20 || opts.numOtherPlanetoids <= 9) {
            return 4;
        }
        return this.radius >= 17 ? 3 : 2;
    }

    private bool canAddOtherPlanet(PlanetoidType planetoidType) {
        if (Planetoids.AreMixingEquivalent(planetoidType, this.start.planetoid.Type()) ||
            Planetoids.AreMixingEquivalent(planetoidType, this.warp.planetoid.Type())) {
            Util.LogDbg("Skipping other planetoid {0} since it is already the start or warp one",
                     planetoidType);
            return false;
        }

        var dlc = PlanetoidInfos.lookup(planetoidType).requiredDlcIdToken;
        if (dlc != null && !DlcManager.IsContentSubscribed(dlc)) {
            return false;
        }
        // Klei forbids its mixing asteroids in clusters that start on the same DLC's asteroid.
        return dlc == null || dlc != this.start.planetoid.RequiredDlcIdToken()
            || planetoidType == PlanetoidType.MiniShatteredGeo;
    }

    private void addPOIGroups(Options optsIn) {
        addTearPOIGroup(11, this.radius - 1);
        // artifacts go first so that the many harvestables of a large starmap can't crowd them out
        addArtifactPOIGroup(optsIn);
        if (optsIn.miningFields) {
            addMiningFieldGroups();
        }
        addHarvestPOIGroup(optsIn);
    }

    // Before the other harvestables: these keep to a few rings each, which would be full otherwise.
    private void addMiningFieldGroups() {
        foreach (var field in MiningFields.Fields) {
            for (int i = 0; i < MiningFields.Count(field, this.radius); i++) {
                var group = new POIGroup();
                group.minRadius = field.minRing;
                group.maxRadius = i == 0 ? Math.Min(field.maxRing, this.radius - 1) : this.radius - 1;
                group.Add(field.type);
                this.poiGroups.Add(group);
            }
        }
    }

    private void addHarvestPOIGroup(Options optsIn) {
        var harvestPoiGroup = new POIGroup();
        harvestPoiGroup.minRadius = 4;
        harvestPoiGroup.maxRadius = this.radius - 1;

        harvestPoiGroup.AddIfSet(optsIn.carbonAsteroid, HarvestablePOIs.CarbonAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.chlorineCloud, HarvestablePOIs.ChlorineCloud);
        harvestPoiGroup.AddIfSet(optsIn.forestyOreField, HarvestablePOIs.ForestyOreField);
        harvestPoiGroup.AddIfSet(optsIn.frozenOreField, HarvestablePOIs.FrozenOreField);
        harvestPoiGroup.AddIfSet(optsIn.gasGiantCloud, HarvestablePOIs.GasGiantCloud);
        harvestPoiGroup.AddIfSet(optsIn.gildedAsteroidField, HarvestablePOIs.GildedAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.glimmeringAsteroidField,
                                 HarvestablePOIs.GlimmeringAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.heliumCloud, HarvestablePOIs.HeliumCloud);
        harvestPoiGroup.AddIfSet(optsIn.iceAsteroidField, HarvestablePOIs.IceAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.interstellarIceField, HarvestablePOIs.InterstellarIceField);
        harvestPoiGroup.AddIfSet(optsIn.interstellarOcean, HarvestablePOIs.InterstellarOcean);
        harvestPoiGroup.AddIfSet(optsIn.metallicAsteroidField,
        HarvestablePOIs.MetallicAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.oilyAsteroidField, HarvestablePOIs.OilyAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.organicMassField, HarvestablePOIs.OrganicMassField);
        harvestPoiGroup.AddIfSet(optsIn.oxidizedAsteroidField,
                                 HarvestablePOIs.OxidizedAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.oxygenRichAsteroidField,
                                 HarvestablePOIs.OxygenRichAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.radioactiveAsteroidField,
                                 HarvestablePOIs.RadioactiveAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.radioactiveGasCloud, HarvestablePOIs.RadioactiveGasCloud);
        harvestPoiGroup.AddIfSet(optsIn.rockyAsteroidField, HarvestablePOIs.RockyAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.saltyAsteroidField, HarvestablePOIs.SaltyAsteroidField);
        harvestPoiGroup.AddIfSet(optsIn.sandyOreField, HarvestablePOIs.SandyOreField);
        harvestPoiGroup.AddIfSet(optsIn.satelliteField, HarvestablePOIs.SatelliteField);
        harvestPoiGroup.AddIfSet(optsIn.swampyOreField, HarvestablePOIs.SwampyOreField);
        // These POIs only exist when the corresponding DLC is active.
        if (DlcManager.IsContentSubscribed(DlcManager.DLC2_ID)) {
            harvestPoiGroup.AddIfSet(optsIn.dlc2CeresOreField, HarvestablePOIs.DLC2CeresOreField);
        }
        if (DlcManager.IsContentSubscribed(DlcManager.DLC4_ID)) {
            harvestPoiGroup.AddIfSet(optsIn.dlc4PrehistoricOreField, HarvestablePOIs.DLC4PrehistoricOreField);
        }
        if (DlcManager.IsContentSubscribed("DLC5_ID")) {
            harvestPoiGroup.AddIfSet(optsIn.dlc5AquaticOreField, HarvestablePOIs.DLC5AquaticOreField);
        }

        this.poiGroups.Add(harvestPoiGroup);
        if (optsIn.scalePOIsWithRadius) {
            addExtraHarvestPOIGroups(harvestPoiGroup);
        }
    }

    // One of each harvestable POI is right for the reference radius. Repeat them on larger
    // starmaps so the number per hex stays the same.
    private void addExtraHarvestPOIGroups(POIGroup original) {
        int extra = (int) Math.Round(original.poiList.Count *
                                     ((double) hexCount(this.radius) / hexCount(ReferenceRadius) - 1));
        while (extra > 0) {
            var group = new POIGroup();
            group.minRadius = original.minRadius;
            group.maxRadius = original.maxRadius;
            foreach (var poi in original.poiList) {
                group.Add(poi);
            }
            // without duplicates a group can't spawn more than it lists
            group.numToSpawn = Math.Min(extra, original.poiList.Count);
            extra -= group.numToSpawn;
            this.poiGroups.Add(group);
        }
    }

    private static int hexCount(int numRings) {
        return 1 + 3 * numRings * (numRings - 1);
    }

    private void addArtifactPOIGroup(Options optsIn) {
        var artifactPoiGroup = new POIGroup();
        artifactPoiGroup.minRadius = 4;
        artifactPoiGroup.maxRadius = this.radius - 1;

        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation1);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation2);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation3);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation4);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation5);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation6);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation7);
        artifactPoiGroup.Add(ArtifactPOIs.GravitasSpaceStation8);
        artifactPoiGroup.Add(ArtifactPOIs.RussellsTeapot);

        artifactPoiGroup.numToSpawn = optsIn.numArtifactPOIs;

        this.poiGroups.Add(artifactPoiGroup);
    }

    public void addTearPOIGroup(int minRadius, int maxRadius) {
        var tearPoiGroup = new POIGroup();
        tearPoiGroup.minRadius = minRadius;
        tearPoiGroup.maxRadius = maxRadius;
        tearPoiGroup.avoidClumping = false;
        tearPoiGroup.Add(POIType.TemporalTear);

        this.poiGroups.Add(tearPoiGroup);
    }

    public override string ToString() {
        var content = new StringBuilder();
        content.Append(string.Format("Cluster {0}:\n", this.name));
        content.Append(string.Format("  radius:{0}\n", this.radius));
        content.Append(string.Format("  storyTraitsEnabled:{0}\n", this.storyTraits));
        content.Append(string.Format("  difficulty:{0}\n", this.difficulty));
        content.Append(string.Format("  placePriority:{0}\n", this.placePriority));
        content.Append(string.Format("  start:{0}\n", this.start));
        content.Append(string.Format("  warp:{0}\n", this.warp));
        int count = 0;
        foreach (var placement in this.others) {
            content.Append(string.Format("  other[{0}]:{1}\n", count, placement));
            count++;
        }
        count = 0;
        foreach (var poiGroup in this.poiGroups) {
            content.Append(string.Format("  poiGroup[{0}]: {1}\n", count, poiGroup));
            count++;
        }

        return content.ToString();
    }
}
