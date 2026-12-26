// Copyright © 2026 metsi24; see LICENSE at the root of this package

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using KSerialization;
using UnityEngine;

namespace CGSM;

// Builds one ship of the derelict fleet in space, step by step, and fills it. On every other rocket
// this component does nothing.
[SerializationConfig(MemberSerialization.OptIn)]
public class DerelictShip : KMonoBehaviour, ISim1000ms {
    private enum Stage { None, Modules, Interior, Contents, Done }

    private static readonly Tag[] InSpace = { GameTags.RocketInSpace, GameTags.RocketNotOnGround, GameTags.EntityInSpace };
    private static readonly Action<CraftModuleInterface> ConnectModules =
        AccessTools.MethodDelegate<Action<CraftModuleInterface>>(AccessTools.Method(typeof(CraftModuleInterface), "ForceAttachmentNetwork"));

    private const float RoomTemperature = 293.15f;
    private const float StorageChunk = 5000f;

    [Serialize]
    private string shipId;
    [Serialize]
    private int fuelHexes;
    [Serialize]
    private int stage;
    [Serialize]
    private bool boarded;

    internal static bool UnderConstruction =>
        Components.Clustercrafts.Items.Any(craft => craft.TryGetComponent<DerelictShip>(out var ship)
            && ship.stage != (int)Stage.None && ship.stage != (int)Stage.Done);

    internal string ShipId => shipId;

    internal static void Create(string id, AxialI location, int fuelHexes) {
        var go = global::Util.KInstantiate(Assets.GetPrefab(ClustercraftConfig.ID));
        go.SetActive(true);
        var ship = go.GetComponent<DerelictShip>();
        ship.shipId = id;
        ship.fuelHexes = fuelHexes;
        ship.stage = (int)Stage.Modules;
        var craft = go.GetComponent<Clustercraft>();
        craft.SetCraftStatus(Clustercraft.CraftStatus.InFlight);
        craft.Init(location, null);
        craft.SetRocketName(DerelictFleet.Find(id).name);
    }

    protected override void OnSpawn() {
        base.OnSpawn();
        UpdateControls();
    }

    // Nobody answers the radio. The ship only takes orders after somebody was on board.
    private void UpdateControls() {
        if (!string.IsNullOrEmpty(shipId)) {
            GetComponent<RocketClusterDestinationSelector>().assignable = boarded;
        }
    }

    public void Sim1000ms(float dt) {
        if (string.IsNullOrEmpty(shipId) || (stage == (int)Stage.Done && boarded)) {
            return;
        }
        try {
            Advance();
        } catch (Exception e) {
            Debug.LogException(e);
            stage = (int)Stage.Done;
        }
    }

    // One step each second. The game needs the time in between to spawn what the last step made.
    private void Advance() {
        var modules = GetComponent<CraftModuleInterface>();
        switch ((Stage)stage) {
            case Stage.Modules:
                stage = (int)Stage.Interior;
                foreach (string id in DerelictFleet.Find(shipId).modules) {
                    AddModule(modules, id);
                }
                break;
            case Stage.Interior:
                if (InteriorDoor(modules) != null) {
                    ConnectModules(modules);
                    stage = (int)Stage.Contents;
                }
                break;
            case Stage.Contents:
                // before anything is made, so that nothing is made twice
                stage = (int)Stage.Done;
                AddFuel(modules);
                AddContents(modules);
                GetComponent<Clustercraft>().UpdateStatusItem();
                GetComponent<Notifier>().Add(new Notification(
                    string.Format(Strings.UI.CGSM_FLEET.FOUND, GetComponent<Clustercraft>().Name), NotificationType.Neutral,
                    (_, _) => Strings.UI.CGSM_FLEET.FOUND_TOOLTIP));
                break;
            case Stage.Done:
                if (TryGetComponent<WorldContainer>(out var world)
                    && Components.LiveMinionIdentities.GetWorldItems(world.id).Count > 0) {
                    boarded = true;
                    UpdateControls();
                }
                break;
        }
    }

    private static ClustercraftInteriorDoor InteriorDoor(CraftModuleInterface modules) {
        var cabin = modules.GetPassengerModule();
        return cabin == null ? null : cabin.GetComponent<ClustercraftExteriorDoor>().GetInteriorDoor();
    }

    // Makes a module the way the game loads one of a rocket in flight: tagged, and outside of the grid.
    private void AddModule(CraftModuleInterface modules, string id) {
        var def = Assets.GetBuildingDef(id);
        if (def == null) {
            Util.Log("Derelict ship {0}: there is no module {1}", shipId, id);
            return;
        }
        var go = GameUtil.KInstantiate(def.BuildingComplete, new Vector3(-1f, -1f, 0f), def.SceneLayer);
        go.name = def.BuildingComplete.name;
        var materials = def.MaterialCategory.Select(PickMaterial).ToList();
        var element = go.GetComponent<PrimaryElement>();
        if (materials.Count > 0 && ElementLoader.GetElement(materials[0]) is Element material) {
            element.ElementID = material.id;
        }
        element.Temperature = RoomTemperature;
        foreach (var tag in InSpace) {
            go.AddTag(tag);
        }
        if (go.TryGetComponent<ClustercraftExteriorDoor>(out var door)) {
            door.interiorTemplateName = DerelictFleet.TemplatePrefix + shipId;
        }
        go.SetActive(true);
        if (go.TryGetComponent<Deconstructable>(out var deconstructable)) {
            deconstructable.constructionElements = materials.ToArray();
        }
        go.GetComponent<BuildingComplete>().SetCreationTime(GameClock.Instance.GetTime());
        modules.AddModule(go.GetComponent<RocketModuleCluster>());
    }

    // The first valid material can be a rare one, which nobody should get for scrapping a ship.
    private static Tag PickMaterial(string category) {
        var valid = MaterialSelector.GetValidMaterials(category, omitDisabledElements: true);
        foreach (var plain in new[] { SimHashes.Steel, SimHashes.Cuprite, SimHashes.Glass }) {
            if (valid.Contains(plain.CreateTag())) {
                return plain.CreateTag();
            }
        }
        return valid.FirstOrDefault();
    }

    private void AddFuel(CraftModuleInterface modules) {
        var ship = DerelictFleet.Find(shipId);
        float amount = modules.FuelPerHex * fuelHexes;
        foreach (var reference in modules.ClusterModules) {
            var module = reference.Get();
            if (module.TryGetComponent<HEPFuelTank>(out var particles)) {
                particles.hepStorage.Store(Mathf.Min(amount, particles.hepStorage.RemainingCapacity()));
            } else if (module.TryGetComponent<FuelTank>(out var fuel)) {
                AddElement(fuel.storage, ship.fuel, Mathf.Min(amount, fuel.physicalFuelCapacity));
            } else if (module.TryGetComponent<OxidizerTank>(out var oxidizer) && ship.oxidizer != SimHashes.Vacuum) {
                float power = Clustercraft.dlc1OxidizerEfficiencies[ship.oxidizer.CreateTag()];
                if (module.TryGetComponent<FlatTagFilterable>(out var filter)
                    && !filter.selectedTags.Contains(ship.oxidizer.CreateTag())) {
                    filter.selectedTags.Add(ship.oxidizer.CreateTag());
                }
                AddElement(oxidizer.storage, ship.oxidizer, Mathf.Min(amount / power, oxidizer.maxFillMass));
            }
        }
        if (modules.RangeInTiles < fuelHexes) {
            Util.Log("Derelict ship {0} only has a range of {1} hexes, not {2}", shipId, modules.RangeInTiles, fuelHexes);
        }
    }

    private static void AddElement(Storage storage, SimHashes id, float mass, float? temperature = null) {
        var element = ElementLoader.FindElementByHash(id);
        float heat = temperature ?? element.defaultValues.temperature;
        if (element.IsLiquid) {
            storage.AddLiquid(id, mass, heat, byte.MaxValue, 0);
        } else if (element.IsGas) {
            storage.AddGasChunk(id, mass, heat, byte.MaxValue, 0, keep_zero_mass: false);
        } else {
            for (float left = mass; left > 0f; left -= StorageChunk) {
                var chunk = element.substance.SpawnResource(storage.transform.position, Mathf.Min(left, StorageChunk),
                    heat, byte.MaxValue, 0, prevent_merge: true);
                storage.Store(chunk, hide_popups: true);
            }
        }
    }

    private void AddContents(CraftModuleInterface modules) {
        var door = InteriorDoor(modules);
        int worldId = door.GetMyWorldId();
        // the bottom left corner of the hull; the door is the one at (0, 1) in filo2.py
        int origin = Grid.CellBelow(Grid.PosToCell(door));
        var cargo = GetComponent<Clustercraft>().GetCargoBaysOfType(CargoBay.CargoType.Solids);
        List<GameObject> Find(string id) => Components.BuildingCompletes.Items
            .Where(building => building.PrefabID() == id && building.GetMyWorldId() == worldId)
            .Select(building => building.gameObject).OrderBy(building => building.transform.position.x).ToList();

        switch (shipId) {
            case "vigil":
                foreach (var locker in Find(StorageLockerSmartConfig.ID)) {
                    FillLocker(locker, ("OrbitalResearchDatabank", 200f));
                }
                break;
            case "semina":
                var boxes = Find(StorageLockerSmartConfig.ID);
                var special = new[] { "ColdWheatSeed", "BeanPlantSeed" };
                for (int i = 0; i < boxes.Count && i < special.Length; i++) {
                    FillLocker(boxes[i], (special[i], 50f));
                }
                var seeds = Assets.GetPrefabsWithTag(GameTags.Seed).Select(prefab => prefab.PrefabID().Name).Distinct()
                    .Select(id => (id, 5f)).ToArray();
                foreach (var locker in Find("StorageLocker")) {
                    FillLocker(locker, seeds);
                }
                // the last living plant of the greenhouse
                var farm = Find("HydroponicFarm").FirstOrDefault(tile => Grid.PosToCell(tile) == Grid.OffsetCell(origin, 5, 5));
                if (farm != null && Spawn("PrickleFlowerSeed", Grid.OffsetCell(origin, 5, 6)) is GameObject seed) {
                    farm.GetComponent<PlantablePlot>().ForceDeposit(seed);
                }
                break;
            case "sanitas":
                foreach (var station in Find(AdvancedDoctorStationConfig.ID)) {
                    StoreItem(station.GetComponent<Storage>(), "AdvancedCure", 1f);
                }
                foreach (var locker in Find("StorageLocker")) {
                    FillLocker(locker, ("GeneShufflerRecharge", 1f));
                }
                foreach (var bay in cargo) {
                    AddElement(bay.storage, SimHashes.BleachStone, Mathf.Min(27000f, bay.storage.RemainingCapacity()), RoomTemperature);
                }
                break;
            case "fossor":
                foreach (var locker in Find("StorageLocker")) {
                    AddElement(locker.GetComponent<Storage>(), SimHashes.Diamond, 2000f, RoomTemperature);
                    SetFilter(locker, SimHashes.Diamond.CreateTag());
                }
                foreach (var locker in Find(SuitLockerConfig.ID)) {
                    if (Spawn("Atmo_Suit", Grid.PosToCell(locker)) is GameObject suit) {
                        if (suit.TryGetComponent<SuitTank>(out var tank)) {
                            tank.storage.AddGasChunk(SimHashes.Oxygen, tank.capacity - tank.GetTankAmount(), RoomTemperature,
                                byte.MaxValue, 0, keep_zero_mass: false);
                        }
                        locker.GetComponent<Storage>().Store(suit, hide_popups: true);
                    }
                }
                break;
            case "nidus":
                foreach (var bay in cargo) {
                    float half = bay.storage.RemainingCapacity() / 2f;
                    AddElement(bay.storage, SimHashes.Katairite, half, RoomTemperature);
                    AddElement(bay.storage, SimHashes.Diamond, half, RoomTemperature);
                }
                AddAnimals(origin);
                AddAmberEggs(origin);
                break;
        }
    }

    // One of each kind, just after it laid the egg next to it. That is as many as the room takes without
    // anyone being crowded or cramped, and each egg hatches in time to replace its parent.
    private static void AddAnimals(int origin) {
        void Pair(string id, float age, int x, int y, int eggX) {
            if (Spawn(id, Grid.OffsetCell(origin, x, y), Grid.SceneLayer.Creatures) is GameObject animal) {
                Db.Get().Amounts.Age.Lookup(animal)?.SetValue(age);
                Db.Get().Amounts.Fertility.Lookup(animal)?.SetValue(0f);
            }
            Spawn(id + "Egg", Grid.OffsetCell(origin, eggX, 6));
        }
        Pair("Hatch", 65f, 8, 6, 2);
        Pair("Squirrel", 65f, 4, 6, 6);
        Pair("LightBug", 20f, 5, 8, 4);
    }

    // An egg inside of a solid tile neither incubates nor goes bad, and does not count for the room.
    private static void AddAmberEggs(int origin) {
        var kinds = new[] {
            FirstAvailable("GlassDeerEgg", "HatchMetalEgg"),
            FirstAvailable("GoldBellyEgg", "DreckoPlasticEgg"),
            "LightBugCrystalEgg",
        };
        for (int i = 0; i < kinds.Length; i++) {
            for (int y = 1; y <= 2; y++) {
                for (int n = 0; n < 5; n++) {
                    Spawn(kinds[i], Grid.OffsetCell(origin, 5 + i, y));
                }
            }
        }
    }

    private static string FirstAvailable(params string[] ids) => ids.FirstOrDefault(id => Assets.TryGetPrefab(id) != null);

    private static GameObject Spawn(string id, int cell, Grid.SceneLayer layer = Grid.SceneLayer.Ore) {
        var prefab = id == null ? null : Assets.TryGetPrefab(id);
        if (prefab == null) {
            return null;
        }
        var go = GameUtil.KInstantiate(prefab, Grid.CellToPosCBC(cell, layer), layer);
        go.SetActive(true);
        return go;
    }

    private static void StoreItem(Storage storage, string id, float units) {
        if (Spawn(id, Grid.PosToCell(storage)) is GameObject item) {
            var element = item.GetComponent<PrimaryElement>();
            element.Units = units;
            element.Temperature = RoomTemperature;
            storage.Store(item, hide_popups: true);
        }
    }

    private static void FillLocker(GameObject locker, params (string id, float units)[] items) {
        var storage = locker.GetComponent<Storage>();
        foreach (var (id, units) in items) {
            StoreItem(storage, id, units);
        }
        SetFilter(locker, items.Select(item => new Tag(item.id)).ToArray());
    }

    // Full, and only for what is already inside.
    private static void SetFilter(GameObject locker, params Tag[] tags) {
        if (locker.TryGetComponent<TreeFilterable>(out var filter)) {
            filter.UpdateFilters(new HashSet<Tag>(tags));
        }
        if (locker.TryGetComponent<StorageLocker>(out var control)) {
            control.UserMaxCapacity = locker.GetComponent<Storage>().MassStored();
        }
    }
}
