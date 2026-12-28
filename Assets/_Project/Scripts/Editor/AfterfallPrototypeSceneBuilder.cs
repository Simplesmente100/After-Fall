using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
#if AFTERFALL_AI_NAV
using Unity.AI.Navigation;
#endif
using Afterfall.AI;
using Afterfall.Bootstrap;
using Afterfall.Building;
using Afterfall.Combat;
using Afterfall.Core;
using Afterfall.Crafting;
using Afterfall.Electricity;
using Afterfall.Events;
using Afterfall.Farming;
using Afterfall.Inventory;
using Afterfall.Medical;
using Afterfall.Persistence;
using Afterfall.Player;
using Afterfall.Radiation;
using Afterfall.Resources;
using Afterfall.Survival;
using Afterfall.UI;
using Afterfall.Vehicles;
using Afterfall.Weather;
using Afterfall.Audio;
using Afterfall.Economy;
using Afterfall.Multiplayer;
using Afterfall.World;

namespace Afterfall.Editor
{
    /// <summary>
    /// Generates all Stage 1 + Stage 2 + Stage 3 ScriptableObjects, URP-safe materials, and a complete playable
    /// 3D Android open-world survival prototype scene.
    /// Menu: Afterfall > 2. Generate Playable Prototype Scene & Assets
    /// </summary>
    public static class AfterfallPrototypeSceneBuilder
    {
        public const string PrototypeScenePath = "Assets/_Project/Scenes/Prototype_Sandbox.unity";
        private const string ItemsPath = "Assets/_Project/ScriptableObjects/Items";
        private const string RecipesPath = "Assets/_Project/ScriptableObjects/Recipes";
        private const string BuildingPath = "Assets/_Project/ScriptableObjects/Building";
        private const string FarmingPath = "Assets/_Project/ScriptableObjects/Farming";
        private const string CreaturesPath = "Assets/_Project/ScriptableObjects/Creatures";
        private const string VehiclesPath = "Assets/_Project/ScriptableObjects/Vehicles";
        private const string ConfigPath = "Assets/_Project/ScriptableObjects/Config";
        private const string MaterialsPath = "Assets/_Project/Materials";

        [MenuItem("Afterfall/2. Generate Playable Prototype Scene & Assets", priority = 20)]
        public static void BuildPrototypeSceneAndAssets()
        {
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder(ItemsPath);
            EnsureFolder(RecipesPath);
            EnsureFolder(BuildingPath);
            EnsureFolder(FarmingPath);
            EnsureFolder(CreaturesPath);
            EnsureFolder(VehiclesPath);
            EnsureFolder(ConfigPath);
            EnsureFolder(MaterialsPath);

            // 1. Survival Config & Items (Stages 1 + 2 + 3)
            var survivalConfig = CreateOrLoadAsset<SurvivalConfigSO>($"{ConfigPath}/DefaultSurvivalConfig.asset");

            var wood = CreateItem("wood", "Madeira", ItemCategory.Material, 30, 0.8f);
            var stone = CreateItem("stone", "Pedra", ItemCategory.Material, 30, 1.0f);
            var scrap = CreateItem("scrap", "Sucata Metálica", ItemCategory.Material, 25, 0.9f);
            var hide = CreateItem("hide", "Couro Animal", ItemCategory.Material, 20, 0.6f);
            var fuelCan = CreateItem("fuel_can", "Galão de Combustível", ItemCategory.Material, 5, 3.5f);
            var copperWire = CreateItem("copper_wire", "Fio de Cobre", ItemCategory.Electrical, 20, 0.3f);
            var electronicParts = CreateItem("electronic_parts", "Componentes Eletrônicos", ItemCategory.Electrical, 15, 0.4f);
            var batteryCell = CreateItem("battery_cell", "Célula de Bateria", ItemCategory.Electrical, 10, 1.2f);
            var berries = CreateItem("berries", "Frutas Silvestres", ItemCategory.Food, 15, 0.2f, consumable: true, hunger: 22f, thirst: 6f);
            var rawMeat = CreateItem("raw_meat", "Carne Crua", ItemCategory.Food, 10, 0.7f, consumable: true, hunger: 12f, radDelta: 3f);
            var cookedMeat = CreateItem("cooked_meat", "Carne Assada", ItemCategory.Food, 10, 0.6f, consumable: true, health: 12f, hunger: 45f);
            var rawFish = CreateItem("raw_fish", "Peixe Cru", ItemCategory.Food, 10, 0.6f, consumable: true, hunger: 10f);
            var cookedFish = CreateItem("cooked_fish", "Peixe Assado", ItemCategory.Food, 10, 0.5f, consumable: true, health: 10f, hunger: 38f, thirst: 4f);
            var cornSeed = CreateItem("corn_seed", "Semente de Milho", ItemCategory.Material, 20, 0.05f);
            var corn = CreateItem("corn", "Milho Colhido", ItemCategory.Food, 15, 0.35f, consumable: true, hunger: 28f, thirst: 8f);
            var herbSeed = CreateItem("herb_seed", "Semente Medicinal", ItemCategory.Material, 20, 0.05f);
            var medHerb = CreateItem("medicinal_herb", "Erva Medicinal", ItemCategory.Medical, 15, 0.1f, consumable: true, health: 15f, cures: MedicalCondition.Poisoned);
            var cleanWater = CreateItem("clean_water", "Água Limpa", ItemCategory.Water, 10, 0.6f, consumable: true, thirst: 40f);
            var dirtyWater = CreateItem("dirty_water", "Água Contaminada", ItemCategory.Water, 10, 0.6f, consumable: true, thirst: 30f, radDelta: 8f);
            var bandage = CreateItem("bandage", "Bandagem", ItemCategory.Medical, 10, 0.15f, consumable: true, health: 25f, cures: MedicalCondition.Bleeding);
            var splint = CreateItem("splint", "Tala Improvisada", ItemCategory.Medical, 5, 0.4f, consumable: true, health: 10f, cures: MedicalCondition.Fracture);
            var antibiotics = CreateItem("antibiotics", "Antibióticos", ItemCategory.Medical, 10, 0.1f, consumable: true, health: 20f, cures: MedicalCondition.Infected);
            var burnOintment = CreateItem("burn_ointment", "Pomada p/ Queimaduras", ItemCategory.Medical, 10, 0.15f, consumable: true, health: 18f, cures: MedicalCondition.Burn);
            var antiRad = CreateItem("antirad_pills", "Pílula Anti-Rad", ItemCategory.Medical, 10, 0.1f, consumable: true, radDelta: -35f, cures: MedicalCondition.RadiationSickness);
            var stoneAxe = CreateItem("stone_axe", "Machado de Pedra", ItemCategory.Tool, 1, 2.2f);
            var stoneSpear = CreateItem("stone_spear", "Lança de Pedra", ItemCategory.Weapon, 1, 2.0f);
            var fishingRod = CreateItem("fishing_rod", "Vara de Pesca", ItemCategory.Tool, 1, 1.4f);
            var campfireKit = CreateItem("campfire_kit", "Kit de Fogueira", ItemCategory.Building, 5, 3.0f);

            var itemDb = CreateOrLoadAsset<ItemDatabaseSO>($"{ConfigPath}/ItemDatabase.asset");
            itemDb.items = new List<ItemDefinitionSO>
            {
                wood, stone, scrap, hide, fuelCan, copperWire, electronicParts, batteryCell,
                berries, rawMeat, cookedMeat, rawFish, cookedFish,
                cornSeed, corn, herbSeed, medHerb, cleanWater, dirtyWater,
                bandage, splint, antibiotics, burnOintment, antiRad,
                stoneAxe, stoneSpear, fishingRod, campfireKit
            };
            EditorUtility.SetDirty(itemDb);

            // 2. Crafting Recipes (Tier 1-2 unlocked by default; Tier 3 gated by Electricity Tech)
            var allRecipes = new List<CraftingRecipeSO>
            {
                CreateRecipe("recipe_stone_axe", "Machado de Pedra", stoneAxe, 1, 1, (wood, 3), (stone, 2)),
                CreateRecipe("recipe_stone_spear", "Lança de Pedra", stoneSpear, 1, 1, (wood, 3), (stone, 2)),
                CreateRecipe("recipe_fishing_rod", "Vara de Pesca", fishingRod, 1, 1, (wood, 2), (scrap, 1)),
                CreateRecipe("recipe_campfire", "Kit de Fogueira", campfireKit, 1, 1, (wood, 4), (stone, 3)),
                CreateRecipe("recipe_bandage", "Bandagem Improvisada", bandage, 1, 1, (berries, 1), (wood, 1)),
                CreateRecipe("recipe_splint", "Tala Improvisada", splint, 1, 1, (wood, 2), (hide, 1)),
                CreateRecipe("recipe_antibiotics", "Antibióticos Naturais", antibiotics, 1, 2, (medHerb, 2), (cleanWater, 1)),
                CreateRecipe("recipe_burn_ointment", "Pomada p/ Queimaduras", burnOintment, 1, 1, (medHerb, 1), (berries, 1)),
                CreateRecipe("recipe_clean_water", "Purificar Água", cleanWater, 1, 1, (dirtyWater, 1), (wood, 1)),
                CreateRecipe("recipe_battery_cell", "Célula de Bateria (Nível 3)", batteryCell, 1, 3, (copperWire, 2), (electronicParts, 1), (scrap, 2))
            };

            // 3. Building Pieces & Database
            var buildingDb = CreateOrLoadAsset<BuildingDatabaseSO>($"{ConfigPath}/BuildingDatabase.asset");
            buildingDb.pieces = new List<BuildingPieceDefinitionSO>
            {
                CreateBuildingPiece("tent", "Barraca Improvisada", BuildingPieceType.Tent, new Vector3(2.4f, 1.5f, 2.4f), new Vector3(0f, 0.75f, 0f), 120f, new Color(0.42f, 0.46f, 0.30f), (wood, 3), (hide, 2)),
                CreateBuildingPiece("wood_foundation", "Fundação de Madeira", BuildingPieceType.WoodFoundation, new Vector3(2.5f, 0.3f, 2.5f), new Vector3(0f, 0.15f, 0f), 180f, new Color(0.45f, 0.30f, 0.16f), (wood, 4)),
                CreateBuildingPiece("wood_wall", "Parede de Madeira", BuildingPieceType.WoodWall, new Vector3(2.5f, 2.4f, 0.25f), new Vector3(0f, 1.2f, 0f), 160f, new Color(0.48f, 0.33f, 0.18f), (wood, 3)),
                CreateBuildingPiece("wood_doorway", "Entrada com Portal", BuildingPieceType.WoodDoorway, new Vector3(2.5f, 2.4f, 0.25f), new Vector3(0f, 1.2f, 0f), 140f, new Color(0.42f, 0.28f, 0.15f), (wood, 3)),
                CreateBuildingPiece("wood_roof", "Teto de Madeira", BuildingPieceType.WoodRoof, new Vector3(2.6f, 0.22f, 2.6f), new Vector3(0f, 2.45f, 0f), 140f, new Color(0.38f, 0.25f, 0.14f), (wood, 4)),
                CreateBuildingPiece("campfire", "Fogueira", BuildingPieceType.Campfire, new Vector3(1.1f, 0.35f, 1.1f), new Vector3(0f, 0.18f, 0f), 100f, new Color(0.65f, 0.30f, 0.12f), (wood, 3), (stone, 2)),
                CreateBuildingPiece("storage_crate", "Baú de Suprimentos", BuildingPieceType.StorageCrate, new Vector3(1.1f, 0.85f, 0.8f), new Vector3(0f, 0.42f, 0f), 150f, new Color(0.52f, 0.38f, 0.20f), (wood, 4), (scrap, 1)),
                CreateBuildingPiece("defensive_wall", "Muro Defensivo", BuildingPieceType.DefensiveWall, new Vector3(2.8f, 2.8f, 0.5f), new Vector3(0f, 1.4f, 0f), 320f, new Color(0.40f, 0.40f, 0.42f), (wood, 4), (stone, 3))
            };
            EditorUtility.SetDirty(buildingDb);

            // 4. Crops, Creatures & Vehicles
            var cropCorn = CreateCrop("corn", "Milho", cornSeed, corn, 2, 1, 150f, new Color(0.86f, 0.74f, 0.20f));
            var cropHerb = CreateCrop("medicinal_herb", "Erva Medicinal", herbSeed, medHerb, 2, 1, 120f, new Color(0.22f, 0.75f, 0.52f));
            var allCrops = new List<CropDefinitionSO> { cropCorn, cropHerb };

            var deerDef = CreateCreature("wild_deer", "Cervo Selvagem", 45f, 2.4f, 6.2f, 11f, 16f, 1.8f, 6f, false, true, MedicalCondition.None, 0f, new Color(0.62f, 0.44f, 0.28f), new Vector3(1.0f, 1.1f, 1.5f), (rawMeat, 2, 3, 1.0f), (hide, 1, 2, 0.9f));
            var infectedDef = CreateCreature("infected_stalker", "Infectado", 65f, 2.0f, 4.6f, 12f, 18f, 2.0f, 14f, true, false, MedicalCondition.Infected, 0.4f, new Color(0.35f, 0.45f, 0.30f), new Vector3(0.85f, 1.7f, 0.85f), (scrap, 1, 2, 0.7f), (bandage, 1, 1, 0.35f));
            var mutantDef = CreateCreature("irradiated_mutant", "Mutante Irradiado", 110f, 2.2f, 5.2f, 14f, 20f, 2.3f, 20f, true, false, MedicalCondition.Bleeding, 0.5f, new Color(0.55f, 0.65f, 0.20f), new Vector3(1.25f, 2.0f, 1.25f), (antiRad, 1, 2, 0.8f), (electronicParts, 1, 2, 0.85f));

            var pickupDef = CreateOrLoadAsset<VehicleDefinitionSO>($"{VehiclesPath}/Vehicle_Pickup.asset");
            pickupDef.vehicleId = "pickup_1";
            pickupDef.displayName = "Caminhonete Abandonada";
            pickupDef.initialDurability = 15f; // Needs 1 repair with 2 Scrap before driving
            pickupDef.initialFuel = 35f;
            EditorUtility.SetDirty(pickupDef);

            // 5. Materials
            var matGround = CreateMaterial("Mat_Ground", new Color(0.32f, 0.36f, 0.25f));
            var matTrunk = CreateMaterial("Mat_Trunk", new Color(0.36f, 0.24f, 0.15f));
            var matLeaves = CreateMaterial("Mat_Leaves", new Color(0.20f, 0.38f, 0.18f));
            var matRock = CreateMaterial("Mat_Rock", new Color(0.45f, 0.46f, 0.48f));
            var matWater = CreateMaterial("Mat_Water", new Color(0.18f, 0.42f, 0.56f));
            var matCrate = CreateMaterial("Mat_Crate", new Color(0.55f, 0.40f, 0.22f));
            var matBerry = CreateMaterial("Mat_BerryBush", new Color(0.48f, 0.16f, 0.22f));
            var matSoil = CreateMaterial("Mat_SoilPlot", new Color(0.28f, 0.20f, 0.13f));
            var matCrop = CreateMaterial("Mat_CropPlant", new Color(0.24f, 0.58f, 0.22f));
            var matRadZone = CreateMaterial("Mat_RadZone", new Color(0.58f, 0.72f, 0.18f));
            var matPlayer = CreateMaterial("Mat_Survivor", new Color(0.24f, 0.32f, 0.42f));
            var matPack = CreateMaterial("Mat_Backpack", new Color(0.42f, 0.30f, 0.18f));
            var matPower = CreateMaterial("Mat_PowerHardware", new Color(0.20f, 0.34f, 0.54f));
            var matVehicle = CreateMaterial("Mat_PickupTruck", new Color(0.54f, 0.28f, 0.20f));
            var matNpc = CreateMaterial("Mat_TraderNpc", new Color(0.28f, 0.52f, 0.44f));

            // 6. Create Scene & Core Systems
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGo = new GameObject("Directional Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, 170f, 0f);

            var systemsGo = new GameObject("Afterfall_Systems");
            var gameManager = systemsGo.AddComponent<GameManager>();
            var mpSession = systemsGo.AddComponent<MultiplayerSessionController>();
            systemsGo.AddComponent<ProceduralAudioService>();
            var cosmeticCatalog = systemsGo.AddComponent<CosmeticCatalogService>();
            var perfManager = systemsGo.AddComponent<MobilePerformanceManager>();
            var dayNight = systemsGo.AddComponent<DayNightCycle>();
            dayNight.SetSunLight(sun);
            var weather = systemsGo.AddComponent<DynamicWeatherManager>();
            var biomeGen = systemsGo.AddComponent<BiomeGenerator>();
            var chunkManager = systemsGo.AddComponent<WorldChunkManager>();
            var powerGrid = systemsGo.AddComponent<PowerGridManager>();
            powerGrid.Configure(dayNight, weather);
            var communityManager = systemsGo.AddComponent<CommunityManager>();
            var worldEventManager = systemsGo.AddComponent<WorldEventManager>();
            var saveManager = systemsGo.AddComponent<JsonSaveManager>();

            var worldRoot = new GameObject("World_Environment");
            var builtRoot = new GameObject("Built_Structures");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Main";
            ground.transform.SetParent(worldRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(24f, 1f, 24f); // 240x240m prototype sector
            ground.GetComponent<Renderer>().sharedMaterial = matGround;
#if AFTERFALL_AI_NAV
            var navSurface = ground.AddComponent<NavMeshSurface>();
#endif

            // Trees, Rocks, Berry Bushes, Supply Crates
            Vector3[] treePositions =
            {
                new Vector3(8, 0, 10), new Vector3(-10, 0, 12), new Vector3(15, 0, -6),
                new Vector3(-14, 0, -9), new Vector3(22, 0, 18), new Vector3(-22, 0, 16),
                new Vector3(4, 0, 20), new Vector3(-6, 0, -18), new Vector3(26, 0, -14), new Vector3(-25, 0, -22)
            };
            for (int i = 0; i < treePositions.Length; i++)
                SpawnTree(worldRoot.transform, $"Tree_{i + 1}", treePositions[i], wood, matTrunk, matLeaves);

            Vector3[] rockPositions =
            {
                new Vector3(6, 0, -5), new Vector3(-8, 0, -4), new Vector3(14, 0, 8),
                new Vector3(-16, 0, 6), new Vector3(18, 0, -16), new Vector3(-12, 0, 22)
            };
            for (int i = 0; i < rockPositions.Length; i++)
                SpawnRock(worldRoot.transform, $"Rock_{i + 1}", rockPositions[i], stone, matRock);

            Vector3[] bushPositions =
            {
                new Vector3(3, 0, 7), new Vector3(-5, 0, 9), new Vector3(11, 0, -11), new Vector3(-11, 0, -14)
            };
            for (int i = 0; i < bushPositions.Length; i++)
                SpawnBush(worldRoot.transform, $"BerryBush_{i + 1}", bushPositions[i], berries, matBerry);

            SpawnCrate(worldRoot.transform, "Crate_Scrap_1", new Vector3(12, 0.5f, 2), "Caixa de Sucata", scrap, 4, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Fuel_1", new Vector3(10, 0.5f, 5), "Galões de Combustível", fuelCan, 2, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Electronics_1", new Vector3(15, 0.5f, 4), "Caixa de Eletrônicos", electronicParts, 3, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Copper_1", new Vector3(14, 0.5f, 0), "Bobinas de Cobre", copperWire, 3, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Medical_1", new Vector3(-9, 0.5f, -1), "Kit Médico Abandonado", bandage, 2, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Water_1", new Vector3(4, 0.5f, -8), "Cantis Abandonados", dirtyWater, 2, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_Seeds_1", new Vector3(-3, 0.5f, -6), "Sementes de Milho", cornSeed, 3, matCrate);
            SpawnCrate(worldRoot.transform, "Crate_HerbSeeds_1", new Vector3(-6, 0.5f, -6), "Sementes Medicinais", herbSeed, 2, matCrate);

            // Water Source + Fishing Spot
            var lake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lake.name = "WaterSource_Lake";
            lake.transform.SetParent(worldRoot.transform);
            lake.transform.position = new Vector3(-18f, 0.05f, 0f);
            lake.transform.localScale = new Vector3(10f, 0.1f, 10f);
            lake.GetComponent<Renderer>().sharedMaterial = matWater;
            lake.GetComponent<Collider>().isTrigger = true;
            lake.AddComponent<WaterSource>().Configure("Lago Contaminado", 32f, 5f, false);

            var fishingGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fishingGo.name = "FishingSpot_Dock";
            fishingGo.transform.SetParent(worldRoot.transform);
            fishingGo.transform.position = new Vector3(-13.2f, 0.2f, 0f);
            fishingGo.transform.localScale = new Vector3(2.2f, 0.25f, 1.4f);
            fishingGo.GetComponent<Renderer>().sharedMaterial = matTrunk;
            fishingGo.GetComponent<Collider>().isTrigger = true;
            fishingGo.AddComponent<FishingSpot>().Configure("Deck do Lago", rawFish);

            // Crop Plots
            for (int i = 0; i < 3; i++)
                SpawnCropPlot(worldRoot.transform, $"plot_{i + 1}", new Vector3(-4f + i * 2.4f, 0.06f, -11f), allCrops, matSoil, matCrop, weather);

            // Stage 3 Power Grid Outpost (Solar Panel, Fuel Generator, Battery Bank, Powered Worklight)
            SpawnPowerNode(worldRoot.transform, "SolarPanel_1", new Vector3(-6f, 0.6f, 4f), new Vector3(1.8f, 0.2f, 1.2f), "Painel Solar", PowerNodeType.SolarPanel, 80f, 0f, 0f, 0f, 1, false, matPower, powerGrid);
            SpawnPowerNode(worldRoot.transform, "Generator_1", new Vector3(-8f, 0.6f, 4f), new Vector3(1.2f, 1.0f, 1.0f), "Gerador a Combustível", PowerNodeType.FuelGenerator, 150f, 0f, 0f, 35f, 1, false, matCrate, powerGrid);
            SpawnPowerNode(worldRoot.transform, "BatteryBank_1", new Vector3(-7f, 0.5f, 6f), new Vector3(1.0f, 0.9f, 0.8f), "Banco de Baterias", PowerNodeType.BatteryBank, 0f, 0f, 200f, 0f, 1, false, matPower, powerGrid);
            SpawnPowerNode(worldRoot.transform, "Worklight_1", new Vector3(-5f, 1.4f, 6f), new Vector3(0.35f, 2.6f, 0.35f), "Holofote da Base", PowerNodeType.Worklight, 0f, 40f, 0f, 0f, 3, true, matRock, powerGrid);

#if AFTERFALL_AI_NAV
            // Bake after the static scenery exists (and before things that move), then keep the data as an asset.
            navSurface.BuildNavMesh();
            if (navSurface.navMeshData != null)
            {
                AssetDatabase.CreateAsset(navSurface.navMeshData, "Assets/_Project/Scenes/Prototype_NavMesh.asset");
                EditorUtility.SetDirty(navSurface);
            }
#endif

            // Stage 3 Broken Pickup Truck (Repairable & Drivable)
            var truckGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            truckGo.name = "Vehicle_PickupTruck";
            truckGo.transform.SetParent(worldRoot.transform);
            truckGo.transform.position = new Vector3(9f, 0.75f, -2f);
            truckGo.transform.localScale = new Vector3(2.2f, 1.5f, 4.4f);
            truckGo.GetComponent<Renderer>().sharedMaterial = matVehicle;
            truckGo.AddComponent<DrivableVehicle>().Configure(pickupDef, "pickup_1");

            // Stage 3 Friendly Trader NPC
            var npcGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npcGo.name = "NPC_Trader_Elias";
            npcGo.transform.SetParent(worldRoot.transform);
            npcGo.transform.position = new Vector3(-2f, 1.0f, 5f);
            npcGo.GetComponent<Renderer>().sharedMaterial = matNpc;
            npcGo.AddComponent<SurvivorNpcAI>().Configure("Mercador Elias", "traders_guild", communityManager);

            // Radiation Zone + Rare Anti-Rad Crate
            var radZoneGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            radZoneGo.name = "RadiationZone_Industrial";
            radZoneGo.transform.SetParent(worldRoot.transform);
            radZoneGo.transform.position = new Vector3(24f, 0.1f, 6f);
            radZoneGo.transform.localScale = new Vector3(14f, 3f, 14f);
            radZoneGo.GetComponent<Renderer>().sharedMaterial = matRadZone;
            radZoneGo.GetComponent<Collider>().isTrigger = true;
            radZoneGo.AddComponent<RadiationZone>().Configure("Ruína Industrial", 4.0f);
            SpawnCrate(worldRoot.transform, "Crate_AntiRad_Rare", new Vector3(24f, 0.5f, 6f), "Caixa Militar Anti-Rad", antiRad, 2, matCrate);

            // Wildlife & Hostile Creatures
            SpawnCreature(worldRoot.transform, "WildDeer_1", new Vector3(-18f, 0.8f, 14f), deerDef);
            SpawnCreature(worldRoot.transform, "WildDeer_2", new Vector3(12f, 0.8f, 22f), deerDef);
            SpawnCreature(worldRoot.transform, "Infected_1", new Vector3(18f, 0.9f, -12f), infectedDef);
            SpawnCreature(worldRoot.transform, "Mutant_1", new Vector3(26f, 1.0f, 10f), mutantDef);

            // 7. Third-Person Survivor Rig
            var playerGo = new GameObject("Player_Survivor");
            playerGo.transform.position = new Vector3(0f, 1.2f, 0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.38f; cc.center = new Vector3(0f, 0.9f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyMesh";
            body.transform.SetParent(playerGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = matPlayer;

            var backpack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backpack.name = "BackpackMesh";
            backpack.transform.SetParent(playerGo.transform, false);
            backpack.transform.localPosition = new Vector3(0f, 1.1f, -0.38f);
            backpack.transform.localScale = new Vector3(0.45f, 0.55f, 0.25f);
            Object.DestroyImmediate(backpack.GetComponent<Collider>());
            backpack.GetComponent<Renderer>().sharedMaterial = matPack;
            cosmeticCatalog.Configure(body.GetComponent<Renderer>(), backpack.GetComponent<Renderer>());

            var mobileInput = playerGo.AddComponent<MobileInputState>();
            var survival = playerGo.AddComponent<SurvivalController>();
            survival.SetConfig(survivalConfig);
            var inventory = playerGo.AddComponent<InventoryController>();
            inventory.SetDatabase(itemDb);
            var techTree = playerGo.AddComponent<TechTreeController>();
            techTree.Configure(inventory);
            var crafting = playerGo.AddComponent<CraftingController>();
            crafting.Configure(inventory, allRecipes);
            var medical = playerGo.AddComponent<MedicalSystem>();
            medical.SetSurvivalController(survival);
            var interactor = playerGo.AddComponent<PlayerInteractor>();
            interactor.SetInputState(mobileInput);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            var tpCam = camGo.AddComponent<ThirdPersonCamera>();
            tpCam.SetTarget(playerGo.transform, mobileInput);

            var tpController = playerGo.AddComponent<ThirdPersonController>();
            tpController.SetReferences(mobileInput, survival, camGo.transform);

            var buildingController = playerGo.AddComponent<BuildingPlacementController>();
            buildingController.Configure(buildingDb, inventory, camGo.transform, builtRoot.transform);

            var combatController = playerGo.AddComponent<PlayerCombatController>();
            combatController.Configure(mobileInput, survival, inventory, buildingController);

            weather.Configure(dayNight, survival);
            worldEventManager.Configure(playerGo.transform);
            mpSession.Configure(playerGo.transform, survival);
            gameManager.ConfigureReferences(
                tpController, survival, inventory, buildingController,
                powerGrid, techTree, communityManager, worldEventManager, biomeGen,
                dayNight, weather, chunkManager, saveManager, mpSession, cosmeticCatalog);

            // 8. Android Landscape Mobile HUD Canvas + EventSystem
            BuildMobileCanvas(mobileInput, tpCam, survival, inventory, crafting, buildingController, techTree, communityManager, mpSession, cosmeticCatalog, perfManager, gameManager);
            BuildEventSystem();

            // 9. Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PrototypeScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Afterfall] Playable Stage 5 v1.0 Release Scene generated at {PrototypeScenePath}");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "AFTERFALL v1.0 — Cena Completa Gerada",
                "Cena jogável 3D completa (Etapas 1 + 2 + 3: Energia Elétrica, Árvore Tecnológica, Veículos, NPCs/Comércio, Eventos Mundiais e Biomas Procedurais) gerada com sucesso!\n\n" +
                "• Play no Editor: WASD + Mouse Direito + E (Interagir/Dirigir/Negociar) + F (Atacar)\n" +
                "• Build Android: execute 'Afterfall > 3. Build Android APK (Prototype)'.",
                "OK");
        }

        private static void BuildMobileCanvas(
            MobileInputState input,
            ThirdPersonCamera tpCam,
            SurvivalController survival,
            InventoryController inventory,
            CraftingController crafting,
            BuildingPlacementController building,
            TechTreeController techTree,
            CommunityManager community,
            MultiplayerSessionController mpSession,
            CosmeticCatalogService cosmeticCatalog,
            MobilePerformanceManager perfManager,
            GameManager gameManager)
        {
            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("Android_HUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var camPadGo = new GameObject("TouchCameraPad", typeof(RectTransform), typeof(Image), typeof(TouchCameraPad));
            camPadGo.transform.SetParent(canvasGo.transform, false);
            var camPadRt = camPadGo.GetComponent<RectTransform>();
            camPadRt.anchorMin = new Vector2(0.35f, 0f); camPadRt.anchorMax = Vector2.one;
            camPadRt.offsetMin = Vector2.zero; camPadRt.offsetMax = Vector2.zero;
            camPadGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            camPadGo.GetComponent<TouchCameraPad>().Configure(input);

            var vitalsPanel = CreatePanel(canvasGo.transform, "VitalsPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(360f, 185f), new Color(0.08f, 0.1f, 0.12f, 0.72f));
            vitalsPanel.pivot = new Vector2(0f, 1f);
            var healthBar = CreateVitalBar(vitalsPanel, "Saúde", 0, new Color(0.78f, 0.22f, 0.22f), font);
            var hungerBar = CreateVitalBar(vitalsPanel, "Fome", 1, new Color(0.82f, 0.54f, 0.18f), font);
            var thirstBar = CreateVitalBar(vitalsPanel, "Sede", 2, new Color(0.20f, 0.56f, 0.85f), font);
            var staminaBar = CreateVitalBar(vitalsPanel, "Energia", 3, new Color(0.25f, 0.72f, 0.36f), font);
            var radBar = CreateVitalBar(vitalsPanel, "Radiação", 4, new Color(0.76f, 0.82f, 0.18f), font);
            radBar.value = 0f;

            var statusHeader = CreateLabel(canvasGo.transform, "StatusHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(900f, 34f), font, 19, TextAnchor.MiddleCenter, Color.white);
            var conditionsLbl = CreateLabel(canvasGo.transform, "ConditionsText", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(820f, 28f), font, 17, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.35f));
            var radAlertLbl = CreateLabel(canvasGo.transform, "RadiationAlert", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(680f, 32f), font, 20, TextAnchor.MiddleCenter, new Color(0.95f, 0.95f, 0.25f));
            var toastLbl = CreateLabel(canvasGo.transform, "ToastNotification", new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(820f, 40f), font, 20, TextAnchor.MiddleCenter, new Color(0.9f, 1f, 0.85f));

            // Virtual Joystick
            var joyBg = new GameObject("VirtualJoystick", typeof(RectTransform), typeof(Image), typeof(VirtualJoystick));
            joyBg.transform.SetParent(canvasGo.transform, false);
            var joyBgRt = joyBg.GetComponent<RectTransform>();
            joyBgRt.anchorMin = Vector2.zero; joyBgRt.anchorMax = Vector2.zero;
            joyBgRt.pivot = new Vector2(0.5f, 0.5f);
            joyBgRt.anchoredPosition = new Vector2(180f, 175f);
            joyBgRt.sizeDelta = new Vector2(190f, 190f);
            joyBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

            var joyKnob = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            joyKnob.transform.SetParent(joyBg.transform, false);
            joyKnob.GetComponent<RectTransform>().sizeDelta = new Vector2(78f, 78f);
            joyKnob.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f);
            joyBg.GetComponent<VirtualJoystick>().Configure(joyBgRt, joyKnob.GetComponent<RectTransform>(), input);

            // Action Buttons (Bottom-Right)
            var attackBtn = CreateHudButton(canvasGo.transform, "BtnAttack", "ATACAR", new Vector2(1f, 0f), new Vector2(-120f, 125f), new Vector2(140f, 95f), new Color(0.72f, 0.20f, 0.20f, 0.90f), font);
            var jumpBtn = CreateHudButton(canvasGo.transform, "BtnJump", "PULAR", new Vector2(1f, 0f), new Vector2(-280f, 125f), new Vector2(130f, 88f), new Color(0.22f, 0.42f, 0.62f, 0.85f), font);
            var sprintBtn = CreateHudButton(canvasGo.transform, "BtnSprint", "CORRER", new Vector2(1f, 0f), new Vector2(-280f, 230f), new Vector2(130f, 76f), new Color(0.26f, 0.52f, 0.34f, 0.85f), font);
            var crouchBtn = CreateHudButton(canvasGo.transform, "BtnCrouch", "AGACHAR", new Vector2(1f, 0f), new Vector2(-120f, 235f), new Vector2(140f, 76f), new Color(0.45f, 0.38f, 0.24f, 0.85f), font);
            var interactBtn = CreateHudButton(canvasGo.transform, "BtnInteract", "INTERAGIR", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(440f, 74f), new Color(0.18f, 0.58f, 0.34f, 0.92f), font);

            // Utility Buttons (Top-Right)
            var invBtn = CreateHudButton(canvasGo.transform, "BtnInventory", "MOCHILA", new Vector2(1f, 1f), new Vector2(-95f, -52f), new Vector2(145f, 52f), new Color(0.2f, 0.24f, 0.3f, 0.88f), font);
            var craftBtn = CreateHudButton(canvasGo.transform, "BtnCraft", "CRAFT", new Vector2(1f, 1f), new Vector2(-250f, -52f), new Vector2(145f, 52f), new Color(0.2f, 0.24f, 0.3f, 0.88f), font);
            var buildBtn = CreateHudButton(canvasGo.transform, "BtnBuild", "CONSTRUIR", new Vector2(1f, 1f), new Vector2(-95f, -112f), new Vector2(145f, 52f), new Color(0.46f, 0.32f, 0.16f, 0.90f), font);
            var techBtn = CreateHudButton(canvasGo.transform, "BtnTech", "TECNOLOGIA", new Vector2(1f, 1f), new Vector2(-250f, -112f), new Vector2(145f, 52f), new Color(0.20f, 0.36f, 0.52f, 0.90f), font);
            var multiBtn = CreateHudButton(canvasGo.transform, "BtnMulti", "MULTI", new Vector2(1f, 1f), new Vector2(-405f, -112f), new Vector2(120f, 52f), new Color(0.32f, 0.24f, 0.52f, 0.90f), font);
            var menuBtn = CreateHudButton(canvasGo.transform, "BtnMenu", "MENU", new Vector2(1f, 1f), new Vector2(-405f, -52f), new Vector2(120f, 48f), new Color(0.24f, 0.26f, 0.30f, 0.90f), font);
            var fpsBadge = CreateLabel(canvasGo.transform, "FpsBadge", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -216f), new Vector2(300f, 26f), font, 14, TextAnchor.MiddleLeft, new Color(0.75f, 1f, 0.75f));
            perfManager.Configure(fpsBadge);
            var saveBtn = CreateHudButton(canvasGo.transform, "BtnSave", "SALVAR", new Vector2(1f, 1f), new Vector2(-95f, -172f), new Vector2(145f, 48f), new Color(0.2f, 0.42f, 0.32f, 0.88f), font);
            var gfxBtn = CreateHudButton(canvasGo.transform, "BtnGraphics", "GRÁFICOS", new Vector2(1f, 1f), new Vector2(-250f, -172f), new Vector2(145f, 48f), new Color(0.28f, 0.24f, 0.34f, 0.88f), font);
            var camBtn = CreateHudButton(canvasGo.transform, "BtnCam", "1ª/3ª PESSOA", new Vector2(1f, 1f), new Vector2(-172f, -228f), new Vector2(300f, 44f), new Color(0.22f, 0.22f, 0.26f, 0.85f), font);

            var hud = canvasGo.AddComponent<SurvivalHUD>();
            hud.Configure(healthBar, hungerBar, thirstBar, staminaBar, radBar, statusHeader, conditionsLbl, radAlertLbl, toastLbl, interactBtn.gameObject, interactBtn.GetComponentInChildren<Text>());

            // Panels: Inventory, Crafting, Building, TechTree, Trade, Graphics, Death
            var invPanel = CreateOverlayPanel(canvasGo.transform, "InventoryPanel", "INVENTÁRIO", font, out Text invHeader, out Transform invContent);
            var invUi = canvasGo.AddComponent<InventoryUI>();
            invUi.Configure(invPanel.gameObject, invHeader, invContent, inventory, survival);
            AddCloseButton(invPanel, font);
            invPanel.gameObject.SetActive(false);

            var craftPanel = CreateOverlayPanel(canvasGo.transform, "CraftingPanel", "FABRICAÇÃO (CRAFTING)", font, out _, out Transform craftContent);
            var craftUi = canvasGo.AddComponent<CraftingUI>();
            craftUi.Configure(craftPanel.gameObject, craftContent, crafting, inventory);
            AddCloseButton(craftPanel, font);
            craftPanel.gameObject.SetActive(false);

            var techPanel = CreateOverlayPanel(canvasGo.transform, "TechTreePanel", "ÁRVORE TECNOLÓGICA", font, out _, out Transform techContent);
            var techUi = canvasGo.AddComponent<TechTreeUI>();
            techUi.Configure(techPanel.gameObject, techContent, techTree, inventory);
            AddCloseButton(techPanel, font);
            techPanel.gameObject.SetActive(false);

            var tradePanel = CreateOverlayPanel(canvasGo.transform, "TradePanel", "COMÉRCIO COM SOBREVIVENTES", font, out Text tradeHeader, out Transform tradeContent);
            var tradeCloseBtn = CreateHudButton(tradePanel, "BtnCloseTrade", "FECHAR", new Vector2(1f, 1f), new Vector2(-72f, -32f), new Vector2(110f, 40f), new Color(0.58f, 0.22f, 0.22f, 0.95f), font);
            var multiPanel = CreateOverlayPanel(canvasGo.transform, "MultiplayerPanel", "MODOS DE JOGO & SERVIDORES (20 JOGADORES)", font, out Text multiStatus, out Transform multiServerList);
            var mpSoloBtn = CreateHudButton(multiPanel.transform, "BtnModeSolo", "SOLO", new Vector2(0f, 1f), new Vector2(85f, -108f), new Vector2(130f, 40f), new Color(0.25f, 0.45f, 0.30f), font);
            var mpCompBtn = CreateHudButton(multiPanel.transform, "BtnModeComp", "COMPETITIVO PvP", new Vector2(0f, 1f), new Vector2(245f, -108f), new Vector2(170f, 40f), new Color(0.62f, 0.24f, 0.22f), font);
            var mpCoopBtn = CreateHudButton(multiPanel.transform, "BtnModeCoop", "COOPERATIVO PvE", new Vector2(0f, 1f), new Vector2(430f, -108f), new Vector2(175f, 40f), new Color(0.22f, 0.42f, 0.62f), font);
            var mpRefreshBtn = CreateHudButton(multiPanel.transform, "BtnRefreshServers", "ATUALIZAR", new Vector2(1f, 1f), new Vector2(-340f, -108f), new Vector2(120f, 40f), new Color(0.30f, 0.32f, 0.36f), font);
            var mpAllianceBtn = CreateHudButton(multiPanel.transform, "BtnAlliance", "ALIANÇA", new Vector2(1f, 1f), new Vector2(-210f, -108f), new Vector2(115f, 40f), new Color(0.55f, 0.42f, 0.18f), font);
            var mpBackupBtn = CreateHudButton(multiPanel.transform, "BtnCloudBackup", "BACKUP NUVEM", new Vector2(1f, 1f), new Vector2(-80f, -108f), new Vector2(130f, 40f), new Color(0.22f, 0.46f, 0.46f), font);
            var multiUi = canvasGo.AddComponent<MultiplayerUI>();
            multiUi.Configure(multiPanel.gameObject, multiStatus, multiServerList, mpSoloBtn, mpCompBtn, mpCoopBtn, mpRefreshBtn, mpAllianceBtn, mpBackupBtn, mpSession, gameManager);
            AddCloseButton(multiPanel, font);
            multiPanel.gameObject.SetActive(false);

            var tradeUi = canvasGo.AddComponent<TradeUI>();
            tradeUi.Configure(tradePanel.gameObject, tradeHeader, tradeContent, tradeCloseBtn, community, inventory, input);
            tradePanel.gameObject.SetActive(false);

            var buildPanel = CreatePanel(canvasGo.transform, "BuildingPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(260f, 0f), new Vector2(480f, 470f), new Color(0.08f, 0.1f, 0.13f, 0.90f));
            var buildHeader = CreateLabel(buildPanel, "BuildHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(450f, 32f), font, 17, TextAnchor.MiddleCenter, Color.white);
            var buildListGo = new GameObject("BuildList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            buildListGo.transform.SetParent(buildPanel, false);
            var blRt = buildListGo.GetComponent<RectTransform>();
            blRt.anchorMin = Vector2.zero; blRt.anchorMax = Vector2.one;
            blRt.offsetMin = new Vector2(14f, 74f); blRt.offsetMax = new Vector2(-14f, -52f);
            var blVlg = buildListGo.GetComponent<VerticalLayoutGroup>();
            blVlg.spacing = 4f; blVlg.childControlWidth = true; blVlg.childControlHeight = false;
            blVlg.childForceExpandWidth = true; blVlg.childForceExpandHeight = false;

            var bRotBtn = CreateHudButton(buildPanel, "BtnRotate", "GIRAR", new Vector2(0.5f, 0f), new Vector2(-168f, 38f), new Vector2(104f, 48f), new Color(0.24f, 0.36f, 0.52f, 0.95f), font);
            var bSnapBtn = CreateHudButton(buildPanel, "BtnSnap", "GRADE", new Vector2(0.5f, 0f), new Vector2(-56f, 38f), new Vector2(104f, 48f), new Color(0.36f, 0.32f, 0.48f, 0.95f), font);
            var bPlaceBtn = CreateHudButton(buildPanel, "BtnPlace", "COLOCAR", new Vector2(0.5f, 0f), new Vector2(56f, 38f), new Vector2(104f, 48f), new Color(0.20f, 0.58f, 0.30f, 0.95f), font);
            var bCancelBtn = CreateHudButton(buildPanel, "BtnCancel", "SAIR", new Vector2(0.5f, 0f), new Vector2(168f, 38f), new Vector2(104f, 48f), new Color(0.58f, 0.22f, 0.22f, 0.95f), font);

            var buildUi = canvasGo.AddComponent<BuildingUI>();
            buildUi.Configure(buildPanel.gameObject, buildListGo.transform, buildHeader, bRotBtn, bSnapBtn, bPlaceBtn, bCancelBtn, building, inventory);
            buildPanel.gameObject.SetActive(false);

            var cosmPanel = CreateOverlayPanel(canvasGo.transform, "CosmeticStorePanel", "ARMÁRIO COSMÉTICO (ZERO PAY-TO-WIN)", font, out Text cosmHeader, out Transform cosmList);
            var cosmUi = canvasGo.AddComponent<CosmeticStoreUI>();
            cosmUi.Configure(cosmPanel.gameObject, cosmHeader, cosmList, cosmeticCatalog);
            AddCloseButton(cosmPanel, font);
            cosmPanel.gameObject.SetActive(false);

            var gfxPanel = CreatePanel(canvasGo.transform, "GraphicsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 380f), new Color(0.08f, 0.1f, 0.13f, 0.94f));
            var gfxTitle = CreateLabel(gfxPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(520f, 40f), font, 22, TextAnchor.MiddleCenter, Color.white);
            gfxTitle.text = "PERFIL GRÁFICO ANDROID";
            var gfxActiveLbl = CreateLabel(gfxPanel, "ActiveLabel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(520f, 34f), font, 18, TextAnchor.MiddleCenter, new Color(0.8f, 0.95f, 0.8f));
            var lowBtn = CreateHudButton(gfxPanel, "BtnLow", "BAIXO", new Vector2(0.5f, 0f), new Vector2(-170f, 65f), new Vector2(145f, 62f), new Color(0.28f, 0.42f, 0.3f, 0.95f), font);
            var medBtn = CreateHudButton(gfxPanel, "BtnMed", "MÉDIO", new Vector2(0.5f, 0f), new Vector2(0f, 65f), new Vector2(145f, 62f), new Color(0.24f, 0.46f, 0.62f, 0.95f), font);
            var highBtn = CreateHudButton(gfxPanel, "BtnHigh", "ALTO", new Vector2(0.5f, 0f), new Vector2(170f, 65f), new Vector2(145f, 62f), new Color(0.52f, 0.32f, 0.58f, 0.95f), font);
            var gfxUi = canvasGo.AddComponent<GraphicsSettingsUI>();
            var masterVolSlider = CreateVitalBar(gfxPanel, "Vol. Geral", 3, new Color(0.32f, 0.65f, 0.85f), font);
            masterVolSlider.interactable = true;
            var muteBtn = CreateHudButton(gfxPanel, "BtnMuteAudio", "ÁUDIO: ATIVO", new Vector2(0.5f, 0f), new Vector2(-190f, 140f), new Vector2(175f, 44f), new Color(0.26f, 0.36f, 0.44f, 0.95f), font);
            var adaptiveBtn = CreateHudButton(gfxPanel, "BtnAdaptivePerf", "ADAPTATIVO: ON", new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(180f, 44f), new Color(0.26f, 0.44f, 0.36f, 0.95f), font);
            var fpsToggleBtn = CreateHudButton(gfxPanel, "BtnFpsHud", "FPS HUD: OFF", new Vector2(0.5f, 0f), new Vector2(190f, 140f), new Vector2(175f, 44f), new Color(0.34f, 0.34f, 0.42f, 0.95f), font);
            gfxUi.Configure(gfxPanel.gameObject, gfxActiveLbl);
            gfxUi.ConfigureStage5Controls(masterVolSlider, muteBtn, adaptiveBtn, fpsToggleBtn);
            AddCloseButton(gfxPanel, font);
            gfxPanel.gameObject.SetActive(false);

            var deathPanel = CreatePanel(canvasGo.transform, "DeathScreenPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 400f), new Color(0.14f, 0.04f, 0.04f, 0.95f));
            var deathSummary = CreateLabel(deathPanel, "DeathSummary", new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(640f, 220f), font, 22, TextAnchor.MiddleCenter, Color.white);
            var respawnBtn = CreateHudButton(deathPanel, "BtnRespawn", "NOVA VIDA (PRESERVAR MUNDO)", new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(400f, 68f), new Color(0.68f, 0.22f, 0.22f, 1f), font);
            var deathUi = canvasGo.AddComponent<DeathScreenUI>();
            deathUi.Configure(deathPanel.gameObject, deathSummary, respawnBtn, gameManager);
            deathPanel.gameObject.SetActive(false);

            // Main Menu & Pause Menu Overlays (Stage 5)
            var mainMenuPanel = CreatePanel(canvasGo.transform, "MainMenuPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.06f, 0.08f, 0.96f));
            var mmTitle = CreateLabel(mainMenuPanel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(900f, 80f), font, 46, TextAnchor.MiddleCenter, new Color(0.95f, 0.72f, 0.36f));
            mmTitle.text = "AFTERFALL — SOBREVIVA AO FIM";
            var mmSub = CreateLabel(mainMenuPanel, "Subtitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(820f, 40f), font, 20, TextAnchor.MiddleCenter, new Color(0.82f, 0.85f, 0.88f));
            mmSub.text = "v1.0  |  Sobrevivência 3D Pós-Apocalíptica  |  Solo • Competitivo PvP • Cooperativo PvE";
            var mmContBtn = CreateHudButton(mainMenuPanel, "BtnMMContinue", "CONTINUAR", new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(360f, 56f), new Color(0.22f, 0.52f, 0.32f), font);
            var mmSoloBtn = CreateHudButton(mainMenuPanel, "BtnMMSolo", "NOVO JOGO — SOLO", new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(360f, 56f), new Color(0.24f, 0.42f, 0.56f), font);
            var mmMultiBtn = CreateHudButton(mainMenuPanel, "BtnMMMulti", "MULTIPLAYER (PvP / PvE)", new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(360f, 56f), new Color(0.46f, 0.28f, 0.52f), font);
            var mmCosmBtn = CreateHudButton(mainMenuPanel, "BtnMMCosm", "COSMÉTICOS", new Vector2(0.5f, 0.5f), new Vector2(-115f, -122f), new Vector2(170f, 48f), new Color(0.52f, 0.38f, 0.18f), font);
            var mmSetBtn = CreateHudButton(mainMenuPanel, "BtnMMSettings", "CONFIGURAÇÕES", new Vector2(0.5f, 0.5f), new Vector2(115f, -122f), new Vector2(170f, 48f), new Color(0.30f, 0.34f, 0.40f), font);
            var mmQuitBtn = CreateHudButton(mainMenuPanel, "BtnMMQuit", "SAIR", new Vector2(0.5f, 0.5f), new Vector2(0f, -188f), new Vector2(220f, 46f), new Color(0.56f, 0.20f, 0.20f), font);
            var mainMenuUi = canvasGo.AddComponent<MainMenuUI>();
            mainMenuUi.Configure(mainMenuPanel.gameObject, mmContBtn, mmSoloBtn, mmMultiBtn, mmCosmBtn, mmSetBtn, mmQuitBtn, input, survival, multiUi, cosmUi, gfxUi, gameManager);

            var pausePanel = CreatePanel(canvasGo.transform, "PauseMenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 420f), new Color(0.08f, 0.10f, 0.13f, 0.96f));
            var pmTitle = CreateLabel(pausePanel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(380f, 44f), font, 26, TextAnchor.MiddleCenter, Color.white);
            pmTitle.text = "JOGO PAUSADO";
            var pmResume = CreateHudButton(pausePanel, "BtnPMResume", "RETOMAR", new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(300f, 50f), new Color(0.22f, 0.52f, 0.32f), font);
            var pmSave = CreateHudButton(pausePanel, "BtnPMSave", "SALVAR AGORA", new Vector2(0.5f, 0.5f), new Vector2(0f, 32f), new Vector2(300f, 50f), new Color(0.24f, 0.44f, 0.56f), font);
            var pmCosm = CreateHudButton(pausePanel, "BtnPMCosm", "COSMÉTICOS", new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(300f, 50f), new Color(0.52f, 0.38f, 0.18f), font);
            var pmSet = CreateHudButton(pausePanel, "BtnPMSet", "GRÁFICOS & ÁUDIO", new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(300f, 50f), new Color(0.32f, 0.36f, 0.42f), font);
            var pmMain = CreateHudButton(pausePanel, "BtnPMMain", "MENU PRINCIPAL", new Vector2(0.5f, 0.5f), new Vector2(0f, -148f), new Vector2(300f, 50f), new Color(0.56f, 0.22f, 0.22f), font);
            var pauseUi = canvasGo.AddComponent<PauseMenuUI>();
            pauseUi.Configure(pausePanel.gameObject, pmResume, pmSave, pmCosm, pmSet, pmMain, input, survival, cosmUi, gfxUi, mainMenuUi, gameManager);
            pausePanel.gameObject.SetActive(false);

            var binder = canvasGo.AddComponent<MobileHudBinder>();
            binder.Configure(
                input, tpCam, invUi, craftUi, buildUi, techUi, tradeUi, multiUi, cosmUi, pauseUi, gfxUi, gameManager,
                sprintBtn, crouchBtn, jumpBtn, interactBtn, attackBtn,
                invBtn, craftBtn, buildBtn, techBtn, multiBtn, menuBtn, saveBtn, gfxBtn, camBtn,
                lowBtn, medBtn, highBtn);
        }

        private static void SpawnPowerNode(
            Transform parent, string id, Vector3 pos, Vector3 scale, string label, PowerNodeType type,
            float genW, float consW, float maxWh, float startFuel, int prio, bool addLight, Material mat, PowerGridManager manager)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Power_{id}";
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            Light light = null;
            if (addLight)
            {
                var lGo = new GameObject("WorklightLamp");
                lGo.transform.SetParent(go.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                light = lGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 12f;
                light.intensity = 2.6f;
                light.color = new Color(1f, 0.96f, 0.85f);
            }

            go.AddComponent<PowerNode>().Configure(id, label, type, genW, consW, maxWh, startFuel, prio, light, manager);
        }

        private static void BuildEventSystem()
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void SpawnCropPlot(Transform parent, string plotId, Vector3 pos, List<CropDefinitionSO> crops, Material matSoil, Material matCrop, DynamicWeatherManager weather)
        {
            var soil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soil.name = $"CropPlot_{plotId}";
            soil.transform.SetParent(parent);
            soil.transform.position = pos;
            soil.transform.localScale = new Vector3(1.8f, 0.14f, 1.8f);
            soil.GetComponent<Renderer>().sharedMaterial = matSoil;
            soil.GetComponent<Collider>().isTrigger = true;

            var plant = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plant.name = "CropVisual";
            plant.transform.SetParent(soil.transform, false);
            plant.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            plant.transform.localScale = new Vector3(0.4f, 0.3f, 0.4f);
            Object.DestroyImmediate(plant.GetComponent<Collider>());
            plant.GetComponent<Renderer>().sharedMaterial = matCrop;
            plant.SetActive(false);

            soil.AddComponent<CropPlot>().Configure(plotId, crops, plant.transform, weather);
        }

        private static void SpawnCreature(Transform parent, string name, Vector3 pos, CreatureDefinitionSO def)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = def.visualScale;
            go.GetComponent<Renderer>().sharedMaterial = CreateMaterial($"Mat_Creature_{def.creatureId}", def.tintColor);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.speed = def.patrolSpeed;
            agent.baseOffset = 1f; // capsule pivot is at its centre
            agent.stoppingDistance = Mathf.Max(1.0f, def.attackRange * 0.7f);
            go.AddComponent<CreatureAI>().Configure(def, 12f);
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private static RectTransform CreateOverlayPanel(Transform parent, string name, string title, Font font, out Text headerText, out Transform contentRoot)
        {
            var panel = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 520f), new Color(0.08f, 0.1f, 0.13f, 0.94f));
            headerText = CreateLabel(panel, "Header", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(720f, 40f), font, 21, TextAnchor.MiddleCenter, Color.white);
            headerText.text = title;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentGo.transform.SetParent(panel, false);
            var rt = contentGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(20f, 20f); rt.offsetMax = new Vector2(-20f, -68f);

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f; vlg.childControlWidth = true; vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            contentRoot = contentGo.transform;
            return panel;
        }

        private static void AddCloseButton(RectTransform panel, Font font)
        {
            var btn = CreateHudButton(panel, "BtnClose", "FECHAR", new Vector2(1f, 1f), new Vector2(-60f, -32f), new Vector2(100f, 40f), new Color(0.58f, 0.22f, 0.22f, 0.95f), font);
            btn.gameObject.AddComponent<PanelCloseButton>();
        }

        private static Slider CreateVitalBar(Transform parent, string label, int index, Color fillColor, Font font)
        {
            float y = -22f - index * 34f;
            var row = new GameObject($"Bar_{label}", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(0f, y); rt.sizeDelta = new Vector2(-20f, 26f);

            var lbl = CreateLabel(row.transform, "Label", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(92f, 24f), font, 16, TextAnchor.MiddleLeft, Color.white);
            lbl.text = label;

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row.transform, false);
            var sRt = sliderGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.5f); sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.offsetMin = new Vector2(96f, -10f); sRt.offsetMax = new Vector2(-6f, 10f);

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sliderGo.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one; faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = fillColor;

            var slider = sliderGo.GetComponent<Slider>();
            slider.interactable = false; slider.fillRect = fRt; slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
            return slider;
        }

        private static Text CreateLabel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Font font, int fontSize, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var txt = go.GetComponent<Text>();
            txt.font = font; txt.fontSize = fontSize; txt.alignment = align; txt.color = color;
            return txt;
        }

        private static Button CreateHudButton(Transform parent, string name, string caption, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;

            var txt = CreateLabel(go.transform, "Text", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, font, 16, TextAnchor.MiddleCenter, Color.white);
            var txtRt = txt.GetComponent<RectTransform>();
            txtRt.offsetMin = Vector2.zero; txtRt.offsetMax = Vector2.zero;
            txt.text = caption;
            return go.GetComponent<Button>();
        }

        private static void SpawnTree(Transform parent, string name, Vector3 pos, ItemDefinitionSO wood, Material matTrunk, Material matLeaves)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent); tree.transform.position = pos;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(tree.transform, false); trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f); trunk.transform.localScale = new Vector3(0.55f, 1.8f, 0.55f);
            trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.transform.SetParent(tree.transform, false); crown.transform.localPosition = new Vector3(0f, 4.1f, 0f); crown.transform.localScale = new Vector3(2.8f, 2.4f, 2.8f);
            Object.DestroyImmediate(crown.GetComponent<Collider>());
            crown.GetComponent<Renderer>().sharedMaterial = matLeaves;
            var col = tree.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 1.8f, 0f); col.size = new Vector3(1.2f, 3.6f, 1.2f);
            tree.AddComponent<ResourceNode>().Configure("Árvore (Madeira)", wood, 2, 3, 90f);
        }

        private static void SpawnRock(Transform parent, string name, Vector3 pos, ItemDefinitionSO stone, Material matRock)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = name; rock.transform.SetParent(parent); rock.transform.position = pos + new Vector3(0f, 0.6f, 0f); rock.transform.localScale = new Vector3(1.7f, 1.1f, 1.5f);
            rock.GetComponent<Renderer>().sharedMaterial = matRock;
            rock.AddComponent<ResourceNode>().Configure("Rocha (Pedra)", stone, 2, 3, 120f);
        }

        private static void SpawnBush(Transform parent, string name, Vector3 pos, ItemDefinitionSO berries, Material matBerry)
        {
            var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bush.name = name; bush.transform.SetParent(parent); bush.transform.position = pos + new Vector3(0f, 0.5f, 0f); bush.transform.localScale = new Vector3(1.3f, 0.9f, 1.3f);
            bush.GetComponent<Renderer>().sharedMaterial = matBerry;
            bush.AddComponent<ResourceNode>().Configure("Arbusto de Frutas", berries, 2, 2, 75f);
        }

        private static void SpawnCrate(Transform parent, string name, Vector3 pos, string label, ItemDefinitionSO reward, int yield, Material matCrate)
        {
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = name; crate.transform.SetParent(parent); crate.transform.position = pos; crate.transform.localScale = new Vector3(1.1f, 0.9f, 1.1f);
            crate.GetComponent<Renderer>().sharedMaterial = matCrate;
            crate.AddComponent<ResourceNode>().Configure(label, reward, yield, 1, 180f);
        }

        private static ItemDefinitionSO CreateItem(
            string id, string displayName, ItemCategory category, int maxStack, float weight,
            bool consumable = false, float health = 0f, float hunger = 0f, float thirst = 0f,
            float radDelta = 0f, MedicalCondition cures = MedicalCondition.None)
        {
            var asset = CreateOrLoadAsset<ItemDefinitionSO>($"{ItemsPath}/Item_{id}.asset");
            asset.itemId = id; asset.displayName = displayName; asset.category = category;
            asset.maxStack = maxStack; asset.weight = weight; asset.isConsumable = consumable;
            asset.healthRestore = health; asset.hungerRestore = hunger; asset.thirstRestore = thirst;
            asset.radiationDelta = radDelta; asset.curesCondition = cures;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CraftingRecipeSO CreateRecipe(
            string id, string displayName, ItemDefinitionSO output, int outputQty, int techTier,
            params (ItemDefinitionSO item, int qty)[] ingredients)
        {
            var asset = CreateOrLoadAsset<CraftingRecipeSO>($"{RecipesPath}/Recipe_{id}.asset");
            asset.recipeId = id; asset.displayName = displayName; asset.outputItem = output;
            asset.outputQuantity = outputQty; asset.techTier = techTier;
            asset.ingredients = new List<RecipeIngredientEntry>();
            foreach (var entry in ingredients)
                asset.ingredients.Add(new RecipeIngredientEntry { item = entry.item, quantity = entry.qty });
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static BuildingPieceDefinitionSO CreateBuildingPiece(
            string id, string displayName, BuildingPieceType type, Vector3 dims, Vector3 offset,
            float durability, Color color, params (ItemDefinitionSO item, int qty)[] costs)
        {
            var asset = CreateOrLoadAsset<BuildingPieceDefinitionSO>($"{BuildingPath}/Piece_{id}.asset");
            asset.pieceId = id; asset.displayName = displayName; asset.pieceType = type;
            asset.dimensions = dims; asset.visualOffset = offset; asset.maxDurability = durability; asset.defaultColor = color;
            asset.costs = new List<BuildingCostEntry>();
            foreach (var c in costs) asset.costs.Add(new BuildingCostEntry { item = c.item, quantity = c.qty });
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CropDefinitionSO CreateCrop(
            string id, string displayName, ItemDefinitionSO seed, ItemDefinitionSO harvest,
            int harvestQty, int seedReturn, float duration, Color matureColor)
        {
            var asset = CreateOrLoadAsset<CropDefinitionSO>($"{FarmingPath}/Crop_{id}.asset");
            asset.cropId = id; asset.displayName = displayName; asset.seedItem = seed; asset.harvestItem = harvest;
            asset.harvestQuantity = harvestQty; asset.seedReturnQuantity = seedReturn; asset.growthDurationSeconds = duration; asset.matureColor = matureColor;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CreatureDefinitionSO CreateCreature(
            string id, string displayName, float hp, float patrolSpd, float chaseSpd,
            float detectRad, float hearRad, float atkRange, float atkDmg,
            bool hostile, bool flees, MedicalCondition cond, float condChance,
            Color color, Vector3 scale, params (ItemDefinitionSO item, int min, int max, float chance)[] loot)
        {
            var asset = CreateOrLoadAsset<CreatureDefinitionSO>($"{CreaturesPath}/Creature_{id}.asset");
            asset.creatureId = id; asset.displayName = displayName; asset.maxHealth = hp;
            asset.patrolSpeed = patrolSpd; asset.chaseSpeed = chaseSpd; asset.detectionRadius = detectRad; asset.hearingRadius = hearRad;
            asset.attackRange = atkRange; asset.attackDamage = atkDmg; asset.isHostile = hostile; asset.fleesOnDamage = flees;
            asset.inflictedCondition = cond; asset.conditionChance = condChance; asset.tintColor = color; asset.visualScale = scale;
            asset.lootTable = new List<CreatureLootEntry>();
            foreach (var l in loot)
                asset.lootTable.Add(new CreatureLootEntry { item = l.item, minQuantity = l.min, maxQuantity = l.max, dropChance = l.chance });
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
