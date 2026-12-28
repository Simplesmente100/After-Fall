using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
using Afterfall.Medical;
using Afterfall.Weather;

namespace Afterfall.UI
{
    /// <summary>
    /// Main Landscape Android HUD displaying survival vitals, time/weather/biome, medical hints, radiation alert, vehicle & Stage 1-3 toasts.
    /// </summary>
    public sealed class SurvivalHUD : MonoBehaviour
    {
        [Header("Vitals Sliders")]
        [SerializeField] private Slider healthBar;
        [SerializeField] private Slider hungerBar;
        [SerializeField] private Slider thirstBar;
        [SerializeField] private Slider staminaBar;
        [SerializeField] private Slider radiationBar;

        [Header("Status Labels")]
        [SerializeField] private Text statusHeaderText;
        [SerializeField] private Text conditionsText;
        [SerializeField] private Text radiationAlertText;
        [SerializeField] private Text notificationText;

        [Header("Interaction Prompt")]
        [SerializeField] private GameObject interactButtonRoot;
        [SerializeField] private Text interactButtonLabel;

        private float _notificationTimer;
        private int _currentDay = 1;
        private float _currentHour = 8f;
        private WeatherType _currentWeather = WeatherType.Clear;
        private string _currentBiomeName = "Floresta Morta";
        private float _bodyTemp = 36.8f;
        private string _vehicleStatusSuffix = string.Empty;
        private string _multiplayerBadge = "Solo";

        public void Configure(
            Slider health, Slider hunger, Slider thirst, Slider stamina, Slider radiation,
            Text statusHeader, Text conditions, Text radiationAlert, Text notification,
            GameObject interactRoot, Text interactLabel)
        {
            healthBar = health;
            hungerBar = hunger;
            thirstBar = thirst;
            staminaBar = stamina;
            radiationBar = radiation;
            statusHeaderText = statusHeader;
            conditionsText = conditions;
            radiationAlertText = radiationAlert;
            notificationText = notification;
            interactButtonRoot = interactRoot;
            interactButtonLabel = interactLabel;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SurvivalStatsChangedEvent>(OnSurvivalChanged);
            EventBus.Subscribe<InteractionPromptEvent>(OnInteractionPrompt);
            EventBus.Subscribe<RadiationZoneChangedEvent>(OnRadiationZoneChanged);
            EventBus.Subscribe<TimeOfDayChangedEvent>(OnTimeChanged);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Subscribe<ItemCraftedEvent>(OnItemCrafted);
            EventBus.Subscribe<GameSavedEvent>(OnGameSaved);
            EventBus.Subscribe<StructurePlacedEvent>(OnStructurePlaced);
            EventBus.Subscribe<CropStateChangedEvent>(OnCropStateChanged);
            EventBus.Subscribe<CreatureKilledEvent>(OnCreatureKilled);
            EventBus.Subscribe<CombatHitEvent>(OnCombatHit);
            EventBus.Subscribe<FishingResultEvent>(OnFishingResult);
            EventBus.Subscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Subscribe<VehicleStateChangedEvent>(OnVehicleStateChanged);
            EventBus.Subscribe<WorldEventTriggeredEvent>(OnWorldEventTriggered);
            EventBus.Subscribe<BiomeChangedEvent>(OnBiomeChanged);
            EventBus.Subscribe<MultiplayerConnectionChangedEvent>(OnMultiplayerChanged);
            EventBus.Subscribe<AllianceUpdatedEvent>(OnAllianceUpdated);
            EventBus.Subscribe<CloudBackupResultEvent>(OnCloudBackupResult);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SurvivalStatsChangedEvent>(OnSurvivalChanged);
            EventBus.Unsubscribe<InteractionPromptEvent>(OnInteractionPrompt);
            EventBus.Unsubscribe<RadiationZoneChangedEvent>(OnRadiationZoneChanged);
            EventBus.Unsubscribe<TimeOfDayChangedEvent>(OnTimeChanged);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<ItemCollectedEvent>(OnItemCollected);
            EventBus.Unsubscribe<ItemCraftedEvent>(OnItemCrafted);
            EventBus.Unsubscribe<GameSavedEvent>(OnGameSaved);
            EventBus.Unsubscribe<StructurePlacedEvent>(OnStructurePlaced);
            EventBus.Unsubscribe<CropStateChangedEvent>(OnCropStateChanged);
            EventBus.Unsubscribe<CreatureKilledEvent>(OnCreatureKilled);
            EventBus.Unsubscribe<CombatHitEvent>(OnCombatHit);
            EventBus.Unsubscribe<FishingResultEvent>(OnFishingResult);
            EventBus.Unsubscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Unsubscribe<VehicleStateChangedEvent>(OnVehicleStateChanged);
            EventBus.Unsubscribe<WorldEventTriggeredEvent>(OnWorldEventTriggered);
            EventBus.Unsubscribe<BiomeChangedEvent>(OnBiomeChanged);
            EventBus.Unsubscribe<MultiplayerConnectionChangedEvent>(OnMultiplayerChanged);
            EventBus.Unsubscribe<AllianceUpdatedEvent>(OnAllianceUpdated);
            EventBus.Unsubscribe<CloudBackupResultEvent>(OnCloudBackupResult);
        }

        private void Start()
        {
            if (interactButtonRoot != null) interactButtonRoot.SetActive(false);
            if (radiationAlertText != null) radiationAlertText.gameObject.SetActive(false);
            if (notificationText != null) notificationText.text = string.Empty;
            RefreshHeader();
        }

        private void Update()
        {
            if (_notificationTimer > 0f)
            {
                _notificationTimer -= Time.unscaledDeltaTime;
                if (_notificationTimer <= 0f && notificationText != null)
                {
                    notificationText.text = string.Empty;
                }
            }
        }

        private void OnSurvivalChanged(SurvivalStatsChangedEvent evt)
        {
            var s = evt.Snapshot;
            if (healthBar != null) healthBar.value = s.Health / 100f;
            if (hungerBar != null) hungerBar.value = s.Hunger / 100f;
            if (thirstBar != null) thirstBar.value = s.Thirst / 100f;
            if (staminaBar != null) staminaBar.value = s.Stamina / 100f;
            if (radiationBar != null) radiationBar.value = s.Radiation / 100f;

            _bodyTemp = s.BodyTemperature;
            RefreshHeader();

            if (conditionsText != null)
            {
                List<string> conds = MedicalSystem.FormatConditionsPtBr(s.Conditions);
                if (conds.Count > 0)
                {
                    string hint = MedicalSystem.GetRecommendedTreatmentPtBr(s.Conditions);
                    conditionsText.text = string.IsNullOrEmpty(hint)
                        ? "Alertas: " + string.Join(" | ", conds)
                        : $"Alertas: {string.Join(" | ", conds)} ({hint})";
                }
                else
                {
                    conditionsText.text = string.Empty;
                }
            }
        }

        private void OnInteractionPrompt(InteractionPromptEvent evt)
        {
            if (interactButtonRoot != null) interactButtonRoot.SetActive(evt.HasTarget);
            if (interactButtonLabel != null && evt.HasTarget) interactButtonLabel.text = evt.PromptText;
        }

        private void OnRadiationZoneChanged(RadiationZoneChangedEvent evt)
        {
            if (radiationAlertText == null) return;
            radiationAlertText.gameObject.SetActive(evt.InZone);
            if (evt.InZone) radiationAlertText.text = $"RADIAÇÃO: {evt.ZoneName} ({evt.IntensityPerSecond:0.0} mSv/s)";
        }

        private void OnTimeChanged(TimeOfDayChangedEvent evt) { _currentDay = evt.DayNumber; _currentHour = evt.HourOfDay; RefreshHeader(); }
        private void OnWeatherChanged(WeatherChangedEvent evt) { _currentWeather = evt.Weather; RefreshHeader(); }
        private void OnItemCollected(ItemCollectedEvent evt) => ShowNotification($"+{evt.Quantity} {evt.DisplayName}");
        private void OnItemCrafted(ItemCraftedEvent evt) => ShowNotification($"Preparado: {evt.OutputItemId} (x{evt.OutputQuantity})");
        private void OnGameSaved(GameSavedEvent evt) => ShowNotification(evt.Success ? "Mundo salvo localmente." : "Erro ao salvar.");
        private void OnStructurePlaced(StructurePlacedEvent evt) => ShowNotification($"Construído: {evt.DisplayName}");
        private void OnCropStateChanged(CropStateChangedEvent evt) => ShowNotification(evt.Message);
        private void OnCreatureKilled(CreatureKilledEvent evt) => ShowNotification($"Abatido: {evt.DisplayName}");
        private void OnCombatHit(CombatHitEvent evt) => ShowNotification($"Acerto em {evt.TargetName} (-{evt.DamageDealt:0})");
        private void OnFishingResult(FishingResultEvent evt) => ShowNotification(evt.Message);
        private void OnTechUnlocked(TechUnlockedEvent evt) => ShowNotification($"Tecnologia Desbloqueada: {evt.DisplayName}", 3.5f);
        private void OnWorldEventTriggered(WorldEventTriggeredEvent evt) => ShowNotification(evt.RadioMessage, 5.0f);

        private void OnMultiplayerChanged(MultiplayerConnectionChangedEvent evt)
        {
            _multiplayerBadge = evt.StatusText;
            RefreshHeader();
            ShowNotification($"Modo: {evt.StatusText}", 2.8f);
        }

        private void OnAllianceUpdated(AllianceUpdatedEvent evt)
        {
            string msg = string.IsNullOrEmpty(evt.AllianceId) ? "Você saiu da aliança." : $"Aliança ativa: {evt.AllianceName}";
            ShowNotification(msg, 2.8f);
        }

        private void OnCloudBackupResult(CloudBackupResultEvent evt)
        {
            ShowNotification(evt.Message, 3.5f);
        }

        private void OnBiomeChanged(BiomeChangedEvent evt)
        {
            _currentBiomeName = evt.DisplayNamePtBr;
            RefreshHeader();
            ShowNotification($"Bioma: {_currentBiomeName}", 2.2f);
        }

        private void OnVehicleStateChanged(VehicleStateChangedEvent evt)
        {
            _vehicleStatusSuffix = evt.IsDriving
                ? $"  |  {evt.VehicleName} (Comb: {evt.FuelPercent:0}%)"
                : string.Empty;
            if (interactButtonRoot != null && evt.IsDriving)
            {
                interactButtonRoot.SetActive(true);
                if (interactButtonLabel != null) interactButtonLabel.text = "Sair do Veículo";
            }
            RefreshHeader();
        }

        public void ShowNotification(string message, float duration = 2.6f)
        {
            if (notificationText == null) return;
            notificationText.text = message;
            _notificationTimer = duration;
        }

        private void RefreshHeader()
        {
            if (statusHeaderText == null) return;
            int hh = Mathf.FloorToInt(_currentHour);
            int mm = Mathf.FloorToInt((_currentHour - hh) * 60f);
            string weatherLabel = DynamicWeatherManager.FormatWeatherPtBr(_currentWeather);
            statusHeaderText.text = $"Dia {_currentDay}  {hh:00}:{mm:00}  |  {_currentBiomeName}  |  {weatherLabel}  |  {_bodyTemp:0.0}°C{_vehicleStatusSuffix}";
        }
    }
}
