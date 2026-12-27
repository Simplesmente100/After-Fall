using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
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
    /// Root scene orchestrator connecting Survival, Inventory, World, Persistence, and Permadeath respawn.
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
            DayNightCycle cycle,
            DynamicWeatherManager weather,
            WorldChunkManager chunks,
            JsonSaveManager persistence)
        {
            playerController = player;
            survivalController = survival;
            inventoryController = inventory;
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
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveCurrentWorld();
            }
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
                LegacyMarkers = new List<LegacyDeathMarker>(_legacyMarkers)
            };

            return saveManager.Save(data);
        }

        public void StartNewLifeAfterPermadeath()
        {
            _currentLifeNumber++;
            if (inventoryController != null)
            {
                inventoryController.ClearForPermadeath();
            }
            if (survivalController != null)
            {
                survivalController.ResetForNewLife();
            }
            if (playerController != null)
            {
                playerController.TeleportTo(defaultSpawnPoint, 0f);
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

            if (dayNightCycle != null)
            {
                dayNightCycle.SetTime(data.DayNumber, data.HourOfDay);
            }
            if (weatherManager != null)
            {
                weatherManager.ApplyWeather(data.CurrentWeather);
            }
            if (playerController != null)
            {
                playerController.TeleportTo(
                    new Vector3(data.PlayerPosition.X, data.PlayerPosition.Y, data.PlayerPosition.Z),
                    data.PlayerYaw);
            }
            if (inventoryController != null)
            {
                inventoryController.RestoreSnapshot(data.Inventory);
            }
            if (survivalController != null)
            {
                survivalController.RestoreSnapshot(data.Survival);
            }
        }

        private void SpawnLegacyMarkerVisual(Vector3 position, int lifeNumber)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = $"LegacyRemnant_Life{lifeNumber}";
            marker.transform.position = new Vector3(position.x, position.y + 0.35f, position.z);
            marker.transform.localScale = new Vector3(0.55f, 0.7f, 0.35f);
            if (marker.TryGetComponent<Collider>(out var col))
            {
                Destroy(col);
            }
        }
    }
}
