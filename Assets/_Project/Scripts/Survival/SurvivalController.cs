using UnityEngine;
using Afterfall.Combat;
using Afterfall.Core;

namespace Afterfall.Survival
{
    /// <summary>
    /// Unity MonoBehaviour wrapper around SurvivalModel.
    /// Separates zone vs weather radiation and campfire warmth offsets to prevent cross-module interference.
    /// </summary>
    public sealed class SurvivalController : MonoBehaviour, IDamageable
    {
        [SerializeField] private SurvivalConfigSO configAsset;
        [SerializeField] private float hudBroadcastInterval = 0.1f;

        private SurvivalModel _model;
        private float _broadcastTimer;
        private float _zoneRadiationExposure;
        private float _weatherRadiationExposure;
        private float _biomeRadiationExposure;
        private float _ambientTemperatureCelsius = 22f;
        private float _biomeTemperatureOffsetCelsius;
        private float _externalWarmthOffsetCelsius;
        private bool _isSprinting;

        public SurvivalModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        public float AmbientTemperatureCelsius => _ambientTemperatureCelsius + _biomeTemperatureOffsetCelsius + _externalWarmthOffsetCelsius;
        public float CurrentRadiationExposure => _zoneRadiationExposure + _weatherRadiationExposure + _biomeRadiationExposure;
        public float CurrentHealth => Model.Health;
        public bool IsAlive => !Model.IsDead;
        public bool IsPaused { get; set; }

        private void Awake()
        {
            EnsureInitialized();
            ServiceLocator.Register(this);
        }

        private void OnDestroy()
        {
            if (_model != null)
            {
                _model.OnDied -= HandleModelDied;
            }
        }

        public void EnsureInitialized()
        {
            if (_model != null) return;
            var configData = configAsset != null
                ? configAsset.ToData()
                : SurvivalConfigData.CreateDefault();

            _model = new SurvivalModel(configData);
            _model.OnDied += HandleModelDied;
        }

        public void SetConfig(SurvivalConfigSO config) => configAsset = config;
        public void SetSprinting(bool sprinting) => _isSprinting = sprinting;
        public void SetAmbientTemperature(float temperatureCelsius) => _ambientTemperatureCelsius = temperatureCelsius;
        public void SetRadiationExposure(float exposurePerSecond) => _zoneRadiationExposure = Mathf.Max(0f, exposurePerSecond);
        public void SetWeatherRadiationExposure(float exposurePerSecond) => _weatherRadiationExposure = Mathf.Max(0f, exposurePerSecond);
        public void SetBiomeRadiationExposure(float exposurePerSecond) => _biomeRadiationExposure = Mathf.Max(0f, exposurePerSecond);
        public void SetBiomeTemperatureOffset(float offsetCelsius) => _biomeTemperatureOffsetCelsius = offsetCelsius;
        public void AddWarmthOffset(float deltaCelsius) => _externalWarmthOffsetCelsius += deltaCelsius;
        public void RemoveWarmthOffset(float deltaCelsius) => _externalWarmthOffsetCelsius = Mathf.Max(0f, _externalWarmthOffsetCelsius - deltaCelsius);

        public bool TryConsumeStamina(float amount)
        {
            EnsureInitialized();
            bool ok = _model.TryConsumeStamina(amount);
            if (ok) BroadcastSnapshot();
            return ok;
        }

        private void Update()
        {
            EnsureInitialized();
            if (_model.IsDead || IsPaused) return;

            _model.Tick(Time.deltaTime, _isSprinting, AmbientTemperatureCelsius, CurrentRadiationExposure);

            _broadcastTimer += Time.deltaTime;
            if (_broadcastTimer >= hudBroadcastInterval)
            {
                _broadcastTimer = 0f;
                BroadcastSnapshot();
            }
        }

        public void BroadcastSnapshot()
        {
            EnsureInitialized();
            EventBus.Publish(new SurvivalStatsChangedEvent(_model.CaptureSnapshot()));
        }

        public void TakeDamage(float amount, string source)
        {
            ApplyDamage(amount, source);
        }

        public void ApplyDamage(float amount, string cause)
        {
            EnsureInitialized();
            if (IsPaused) return;
            _model.ApplyDamage(amount, cause);
            BroadcastSnapshot();
        }

        public void DrinkWater(float thirstRestore, float radiationGain = 0f)
        {
            EnsureInitialized();
            var temp = new ItemData
            {
                Id = "__water_direct",
                DisplayName = "Água",
                IsConsumable = true,
                ThirstRestore = thirstRestore,
                RadiationDelta = radiationGain
            };
            _model.ApplyConsumable(temp);
            BroadcastSnapshot();
        }

        public void ResetForNewLife()
        {
            EnsureInitialized();
            _zoneRadiationExposure = 0f;
            _externalWarmthOffsetCelsius = 0f;
            _model.ResetToNewLife();
            BroadcastSnapshot();
        }

        public void RestoreSnapshot(SurvivalSnapshot snapshot)
        {
            EnsureInitialized();
            _model.RestoreFromSnapshot(snapshot);
            BroadcastSnapshot();
        }

        private void HandleModelDied(string cause, float survivedSeconds)
        {
            BroadcastSnapshot();
            EventBus.Publish(new PlayerDiedEvent(cause, survivedSeconds, true));
        }
    }
}
