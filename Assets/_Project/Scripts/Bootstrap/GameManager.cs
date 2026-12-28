using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Afterfall.AI;
using Afterfall.Building;
using Afterfall.Core;
using Afterfall.Electricity;
using Afterfall.Events;
using Afterfall.Farming;
using Afterfall.Inventory;
using Afterfall.Economy;
using Afterfall.Multiplayer;
using Afterfall.Persistence;
using Afterfall.Player;
using Afterfall.Survival;
using Afterfall.Vehicles;
using Afterfall.Weather;
using Afterfall.World;

namespace Afterfall.Bootstrap
{
    /// <summary>
    /// Root scene orchestrator connecting all Stage 1-3 gameplay systems, SaveData v3 persistence, and permadeath flow.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Mode & World")]
        [SerializeField] private GameMode gameMode = GameMode.SoloLastSurvivor;
        [SerializeField] private int worldSeed = 20260401;
        [SerializeField] private Vector3 defaultSpawnPoint = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Scene References")]
        [SerializeField] private ThirdPersonController playerController;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private InventoryController inventoryController;
        [SerializeField] private BuildingPlacementController buildingController;
        [SerializeField] private PowerGridManager powerGridManager;
        [SerializeField] private TechTreeController techTreeController;
        [SerializeField] private CommunityManager communityManager;
        [SerializeField] private WorldEventManager worldEventManager;
        [SerializeField] private BiomeGenerator biomeGenerator;
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private DynamicWeatherManager weatherManager;
        [SerializeField] private WorldChunkManager chunkManager;
        [SerializeField] private JsonSaveManager saveManager;
        [SerializeField] private MultiplayerSessionController multiplayerSession;
        [SerializeField] private CosmeticCatalogService cosmeticCatalog;

        private readonly List<LegacyDeathMarker> _legacyMarkers = new List<LegacyDeathMarker>();
        private long _lastCloudBackupUtcTicks;
        private IMultiplayerService _multiplayerService;
        private int _currentLifeNumber = 1;
        private bool _soloSaveLocked;
        private bool _replayingDeath;
        private float _autosaveTimer;
        private const float AutosaveIntervalSeconds = 60f;

        // Survive a scene reload (new game / return from online).
        private static bool _skipMainMenuOnce;
        private static SaveData _carriedCosmetics;

        public int CurrentLifeNumber => _currentLifeNumber;
        public IReadOnlyList<LegacyDeathMarker> LegacyMarkers => _legacyMarkers;

        public void ConfigureReferences(
            ThirdPersonController player,
            SurvivalController survival,
            InventoryController inventory,
            BuildingPlacementController building,
            PowerGridManager powerGrid,
            TechTreeController techTree,
            CommunityManager community,
            WorldEventManager worldEvents,
            BiomeGenerator biomeGen,
            DayNightCycle cycle,
            DynamicWeatherManager weather,
            WorldChunkManager chunks,
            JsonSaveManager persistence,
            MultiplayerSessionController mpSession = null,
            CosmeticCatalogService cosmetics = null)
        {
            playerController = player;
            survivalController = survival;
            inventoryController = inventory;
            buildingController = building;
            powerGridManager = powerGrid;
            techTreeController = techTree;
            communityManager = community;
            worldEventManager = worldEvents;
            biomeGenerator = biomeGen;
            dayNightCycle = cycle;
            weatherManager = weather;
            chunkManager = chunks;
            saveManager = persistence;
            multiplayerSession = mpSession;
            cosmeticCatalog = cosmetics;
        }

        private void Awake()
        {
            Application.targetFrameRate = 30;

            _multiplayerService = new OfflineMultiplayerService();
            _multiplayerService.Connect(gameMode);
            ServiceLocator.Register<IMultiplayerService>(_multiplayerService);
            ServiceLocator.Register(this);

            EventBus.Subscribe<PlayerDiedEvent>(HandlePlayerDied);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(HandlePlayerDied);
        }

        private void Start()
        {
            if (chunkManager != null && playerController != null)
            {
                chunkManager.Configure(worldSeed, playerController.transform, survivalController, biomeGenerator);
            }

            if (autoLoadOnStart && saveManager != null && saveManager.TryLoad(out var loaded))
            {
                ApplyLoadedSave(loaded);
            }
            else if (survivalController != null)
            {
                survivalController.BroadcastSnapshot();
            }

            if (_carriedCosmetics != null && cosmeticCatalog != null)
            {
                cosmeticCatalog.RestoreFromSave(_carriedCosmetics.OwnedCosmeticIds, _carriedCosmetics.EquippedOutfitId,
                    _carriedCosmetics.EquippedAccentId, _carriedCosmetics.CosmeticTokens);
                _carriedCosmetics = null;
                SaveCurrentWorld();
            }

            if (survivalController != null && survivalController.Model.IsDead)
            {
                StartCoroutine(ShowLoadedDeath());
            }

            if (buildingController != null)
            {
                buildingController.SetCurrentLifeNumber(_currentLifeNumber);
            }
        }

        // A save made while dead must still show the death screen, or the player would be stuck.
        private IEnumerator ShowLoadedDeath()
        {
            yield return null;
            var model = survivalController.Model;
            if (!model.IsDead) yield break;

            _replayingDeath = true;
            EventBus.Publish(new PlayerDiedEvent(model.LastCauseOfDeath, model.SurvivalSeconds, true));
            _replayingDeath = false;
        }

        private void Update()
        {
            _autosaveTimer += Time.deltaTime;
            if (_autosaveTimer >= AutosaveIntervalSeconds)
            {
                _autosaveTimer = 0f;
                SaveCurrentWorld();
            }
        }

        public static bool ConsumeSkipMainMenu()
        {
            bool skip = _skipMainMenuOnce;
            _skipMainMenuOnce = false;
            return skip;
        }

        /// <summary>Stops this scene from writing the solo save (used while online).</summary>
        public void LockSoloSave() => _soloSaveLocked = true;

        public void StartNewGame()
        {
            if (saveManager == null) return;

            var carried = new SaveData();
            if (cosmeticCatalog != null)
            {
                carried.OwnedCosmeticIds = cosmeticCatalog.Model.CaptureOwnedIds();
                carried.EquippedOutfitId = cosmeticCatalog.Model.EquippedOutfitId;
                carried.EquippedAccentId = cosmeticCatalog.Model.EquippedAccentId;
                carried.CosmeticTokens = cosmeticCatalog.Model.CosmeticTokens;
            }

            if (!saveManager.ArchiveSave()) return;
            _carriedCosmetics = carried;
            ReloadSoloWorld();
        }

        public void ReloadSoloWorld()
        {
            _soloSaveLocked = true;
            if (DrivableVehicle.ActiveDrivenVehicle != null)
            {
                DrivableVehicle.ActiveDrivenVehicle.ExitVehicle();
            }

            _skipMainMenuOnce = true;
            Time.timeScale = 1f;
            ServiceLocator.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnApplicationPause(bool pauseStatus) { if (pauseStatus) SaveCurrentWorld(); }
        private void OnApplicationQuit() { SaveCurrentWorld(); }

        public bool SaveCurrentWorld()
        {
            if (_soloSaveLocked || saveManager == null || playerController == null || survivalController == null || inventoryController == null)
            {
                return false;
            }

            Vector3 pos = playerController.transform.position;

            var cropSnapshots = new List<CropPlotRecord>();
            var plots = FindObjectsByType<CropPlot>(FindObjectsSortMode.None);
            for (int i = 0; i < plots.Length; i++)
                if (plots[i] != null) cropSnapshots.Add(plots[i].CaptureSnapshot());

            var vehicleSnapshots = new List<VehicleRecord>();
            var vehicles = FindObjectsByType<DrivableVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < vehicles.Length; i++)
                if (vehicles[i] != null) vehicleSnapshots.Add(vehicles[i].CaptureSnapshot());

            var data = new SaveData
            {
                SchemaVersion = 5,
                WorldSeed = worldSeed,
                Mode = multiplayerSession != null ? multiplayerSession.ActiveMode : gameMode,
                LastServerId = multiplayerSession != null ? multiplayerSession.ActiveServerId : "solo_local",
                AllianceId = multiplayerSession != null ? multiplayerSession.AllianceId : string.Empty,
                LastCloudBackupUtcTicks = _lastCloudBackupUtcTicks,
                OwnedCosmeticIds = cosmeticCatalog != null ? cosmeticCatalog.Model.CaptureOwnedIds() : new List<string>(),
                EquippedOutfitId = cosmeticCatalog != null ? cosmeticCatalog.Model.EquippedOutfitId : "outfit_survivor_default",
                EquippedAccentId = cosmeticCatalog != null ? cosmeticCatalog.Model.EquippedAccentId : "accent_pack_default",
                CosmeticTokens = cosmeticCatalog != null ? cosmeticCatalog.Model.CosmeticTokens : 150,
                CurrentLifeNumber = _currentLifeNumber,
                DayNumber = dayNightCycle != null ? dayNightCycle.DayNumber : 1,
                HourOfDay = dayNightCycle != null ? dayNightCycle.CurrentHour : 8f,
                CurrentWeather = weatherManager != null ? weatherManager.CurrentWeather : WeatherType.Clear,
                PlayerPosition = new Vector3Dto(pos.x, pos.y, pos.z),
                PlayerYaw = playerController.transform.eulerAngles.y,
                Survival = survivalController.Model.CaptureSnapshot(),
                Inventory = inventoryController.CaptureSnapshot(),
                LegacyMarkers = new List<LegacyDeathMarker>(_legacyMarkers),
                Buildings = buildingController != null ? buildingController.CaptureSnapshot() : new List<PlacedBuildingRecord>(),
                CropPlots = cropSnapshots,
                PowerNodes = powerGridManager != null ? powerGridManager.CaptureSnapshot() : new List<PowerNodeRecord>(),
                UnlockedTechIds = techTreeController != null ? techTreeController.CaptureUnlockedSnapshot() : new List<string>(),
                Vehicles = vehicleSnapshots,
                Factions = communityManager != null ? communityManager.CaptureSnapshot() : new List<FactionRecord>(),
                ActiveWorldEvents = worldEventManager != null ? worldEventManager.CaptureSnapshot() : new List<WorldEventRecord>()
            };

            return saveManager.Save(data);
        }

        public bool HasExistingSave() => saveManager != null && saveManager.HasSaveFile();

        public void TriggerSoloCloudBackup()
        {
            if (multiplayerSession == null || saveManager == null) return;
            SaveCurrentWorld();
            if (saveManager.TryLoad(out var latest))
            {
                _lastCloudBackupUtcTicks = System.DateTime.UtcNow.Ticks;
                latest.LastCloudBackupUtcTicks = _lastCloudBackupUtcTicks;
                string json = JsonUtility.ToJson(latest);
                multiplayerSession.UploadSoloBackup(worldSeed, json);
            }
        }

        public void StartNewLifeAfterPermadeath()
        {
            if (DrivableVehicle.ActiveDrivenVehicle != null)
            {
                DrivableVehicle.ActiveDrivenVehicle.ExitVehicle();
            }

            _currentLifeNumber++;
            if (buildingController != null)
            {
                buildingController.ExitBuildMode();
                buildingController.SetCurrentLifeNumber(_currentLifeNumber);
            }
            if (inventoryController != null) inventoryController.ClearForPermadeath();
            if (survivalController != null) survivalController.ResetForNewLife();
            if (playerController != null)
            {
                playerController.TeleportTo(defaultSpawnPoint, 0f);
                if (playerController.TryGetComponent<MobileInputState>(out var input)) input.SetModalBlocked(false);
            }

            SaveCurrentWorld();
        }

        private void HandlePlayerDied(PlayerDiedEvent evt)
        {
            if (playerController == null || _replayingDeath) return;

            if (DrivableVehicle.ActiveDrivenVehicle != null)
            {
                DrivableVehicle.ActiveDrivenVehicle.ExitVehicle();
            }

            Vector3 deathPos = playerController.transform.position;
            _legacyMarkers.Add(new LegacyDeathMarker
            {
                LifeNumber = _currentLifeNumber,
                Position = new Vector3Dto(deathPos.x, deathPos.y, deathPos.z),
                CauseOfDeath = evt.CauseOfDeath,
                SurvivedSeconds = evt.SurvivalSeconds
            });

            if (buildingController != null)
            {
                buildingController.ExitBuildMode();
                buildingController.MarkAllAsLegacyOnPermadeath();
            }

            SpawnLegacyMarkerVisual(deathPos, _currentLifeNumber);
            SaveCurrentWorld();
        }

        private void ApplyLoadedSave(SaveData data)
        {
            worldSeed = data.WorldSeed;
            gameMode = data.Mode;
            _lastCloudBackupUtcTicks = data.LastCloudBackupUtcTicks;
            if (multiplayerSession != null && !string.IsNullOrEmpty(data.AllianceId))
                multiplayerSession.SetAlliance(data.AllianceId, data.AllianceId);
            if (cosmeticCatalog != null)
                cosmeticCatalog.RestoreFromSave(data.OwnedCosmeticIds, data.EquippedOutfitId, data.EquippedAccentId, data.CosmeticTokens);
            _currentLifeNumber = Mathf.Max(1, data.CurrentLifeNumber);

            _legacyMarkers.Clear();
            if (data.LegacyMarkers != null)
            {
                _legacyMarkers.AddRange(data.LegacyMarkers);
                for (int i = 0; i < _legacyMarkers.Count; i++)
                {
                    var m = _legacyMarkers[i];
                    SpawnLegacyMarkerVisual(new Vector3(m.Position.X, m.Position.Y, m.Position.Z), m.LifeNumber);
                }
            }

            if (dayNightCycle != null) dayNightCycle.SetTime(data.DayNumber, data.HourOfDay);
            if (weatherManager != null) weatherManager.ApplyWeather(data.CurrentWeather);
            if (playerController != null)
            {
                playerController.TeleportTo(
                    new Vector3(data.PlayerPosition.X, data.PlayerPosition.Y, data.PlayerPosition.Z),
                    data.PlayerYaw);
            }
            if (inventoryController != null) inventoryController.RestoreSnapshot(data.Inventory);
            if (survivalController != null) survivalController.RestoreSnapshot(data.Survival);
            if (buildingController != null && data.Buildings != null)
            {
                buildingController.SetCurrentLifeNumber(_currentLifeNumber);
                buildingController.RestoreSnapshot(data.Buildings);
            }

            if (powerGridManager != null && data.PowerNodes != null) powerGridManager.RestoreSnapshot(data.PowerNodes);
            if (techTreeController != null && data.UnlockedTechIds != null) techTreeController.RestoreUnlockedSnapshot(data.UnlockedTechIds);
            if (communityManager != null && data.Factions != null) communityManager.RestoreSnapshot(data.Factions);
            if (worldEventManager != null && data.ActiveWorldEvents != null) worldEventManager.RestoreSnapshot(data.ActiveWorldEvents);

            if (data.Vehicles != null && data.Vehicles.Count > 0)
            {
                var sceneVehicles = FindObjectsByType<DrivableVehicle>(FindObjectsSortMode.None);
                var vMap = new Dictionary<string, DrivableVehicle>(sceneVehicles.Length);
                for (int i = 0; i < sceneVehicles.Length; i++)
                    if (sceneVehicles[i] != null && !string.IsNullOrEmpty(sceneVehicles[i].VehicleId))
                        vMap[sceneVehicles[i].VehicleId] = sceneVehicles[i];

                for (int i = 0; i < data.Vehicles.Count; i++)
                {
                    var savedV = data.Vehicles[i];
                    if (savedV != null && vMap.TryGetValue(savedV.VehicleId, out var comp))
                        comp.RestoreSnapshot(savedV);
                }
            }

            if (data.CropPlots != null && data.CropPlots.Count > 0)
            {
                float offlineSeconds = 0f;
                if (data.SavedAtUtcTicks > 0)
                {
                    long deltaTicks = DateTime.UtcNow.Ticks - data.SavedAtUtcTicks;
                    if (deltaTicks > 0) offlineSeconds = Mathf.Min(86400f, (float)TimeSpan.FromTicks(deltaTicks).TotalSeconds);
                }

                var scenePlots = FindObjectsByType<CropPlot>(FindObjectsSortMode.None);
                var lookup = new Dictionary<string, CropPlot>(scenePlots.Length);
                for (int i = 0; i < scenePlots.Length; i++)
                    if (scenePlots[i] != null && !string.IsNullOrEmpty(scenePlots[i].PlotId))
                        lookup[scenePlots[i].PlotId] = scenePlots[i];

                for (int i = 0; i < data.CropPlots.Count; i++)
                {
                    var savedPlot = data.CropPlots[i];
                    if (savedPlot != null && lookup.TryGetValue(savedPlot.PlotId, out var plotComp))
                        plotComp.RestoreSnapshot(savedPlot, offlineSeconds);
                }
            }

            if (chunkManager != null && playerController != null)
            {
                chunkManager.Configure(worldSeed, playerController.transform, survivalController, biomeGenerator);
            }
        }

        private void SpawnLegacyMarkerVisual(Vector3 position, int lifeNumber)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = $"LegacyRemnant_Life{lifeNumber}";
            marker.transform.position = new Vector3(position.x, position.y + 0.35f, position.z);
            marker.transform.localScale = new Vector3(0.55f, 0.7f, 0.35f);
            if (marker.TryGetComponent<Collider>(out var col)) Destroy(col);
        }
    }
}
