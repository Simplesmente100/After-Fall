using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Building;
using Afterfall.Core;
using Afterfall.Farming;
using Afterfall.Inventory;
using Afterfall.Multiplayer;
using Afterfall.Persistence;
using Afterfall.Player;
using Afterfall.Survival;
using Afterfall.Weather;
using Afterfall.World;

namespace Afterfall.Bootstrap
{
    /// <summary>
    /// Root scene orchestrator connecting Survival, Inventory, Building, Farming, World, Persistence, and Permadeath respawn.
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
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private DynamicWeatherManager weatherManager;
        [SerializeField] private WorldChunkManager chunkManager;
        [SerializeField] private JsonSaveManager saveManager;

        private readonly List<LegacyDeathMarker> _legacyMarkers = new List<LegacyDeathMarker>();
        private IMultiplayerService _multiplayerService;
        private int _currentLifeNumber = 1;

        public int CurrentLifeNumber => _currentLifeNumber;
        public IReadOnlyList<LegacyDeathMarker> LegacyMarkers => _legacyMarkers;

        public void ConfigureReferences(
            ThirdPersonController player,
            SurvivalController survival,
            InventoryController inventory,
            BuildingPlacementController building,
            DayNightCycle cycle,
            DynamicWeatherManager weather,
            WorldChunkManager chunks,
            JsonSaveManager persistence)
        {
            playerController = player;
            survivalController = survival;
            inventoryController = inventory;
            buildingController = building;
            dayNightCycle = cycle;
            weatherManager = weather;
            chunkManager = chunks;
            saveManager = persistence;
        }

        private void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.orientation = ScreenOrientation.LandscapeLeft;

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
                chunkManager.Configure(worldSeed, playerController.transform);
            }

            if (autoLoadOnStart && saveManager != null && saveManager.TryLoad(out var loaded))
            {
                ApplyLoadedSave(loaded);
            }
            else if (survivalController != null)
            {
                survivalController.BroadcastSnapshot();
            }

            if (buildingController != null)
            {
                buildingController.SetCurrentLifeNumber(_currentLifeNumber);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveCurrentWorld();
        }

        private void OnApplicationQuit()
        {
            SaveCurrentWorld();
        }

        public bool SaveCurrentWorld()
        {
            if (saveManager == null || playerController == null || survivalController == null || inventoryController == null)
            {
                return false;
            }

            Vector3 pos = playerController.transform.position;
            var cropSnapshots = new List<CropPlotRecord>();
            var plots = FindObjectsByType<CropPlot>(FindObjectsSortMode.None);
            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] != null) cropSnapshots.Add(plots[i].CaptureSnapshot());
            }

            var data = new SaveData
            {
                WorldSeed = worldSeed,
                Mode = gameMode,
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
                CropPlots = cropSnapshots
            };

            return saveManager.Save(data);
        }

        public void StartNewLifeAfterPermadeath()
        {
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
            if (playerController == null) return;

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

            // Restore crop plots and simulate offline elapsed time.
            if (data.CropPlots != null && data.CropPlots.Count > 0)
            {
                float offlineSeconds = 0f;
                if (data.SavedAtUtcTicks > 0)
                {
                    long deltaTicks = DateTime.UtcNow.Ticks - data.SavedAtUtcTicks;
                    if (deltaTicks > 0)
                    {
                        offlineSeconds = Mathf.Min(86400f, (float)TimeSpan.FromTicks(deltaTicks).TotalSeconds);
                    }
                }

                var scenePlots = FindObjectsByType<CropPlot>(FindObjectsSortMode.None);
                var lookup = new Dictionary<string, CropPlot>(scenePlots.Length);
                for (int i = 0; i < scenePlots.Length; i++)
                {
                    if (scenePlots[i] != null && !string.IsNullOrEmpty(scenePlots[i].PlotId))
                    {
                        lookup[scenePlots[i].PlotId] = scenePlots[i];
                    }
                }

                for (int i = 0; i < data.CropPlots.Count; i++)
                {
                    var savedPlot = data.CropPlots[i];
                    if (savedPlot != null && lookup.TryGetValue(savedPlot.PlotId, out var plotComp))
                    {
                        plotComp.RestoreSnapshot(savedPlot, offlineSeconds);
                    }
                }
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
