using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Survival
{
    /// <summary>
    /// Unity MonoBehaviour wrapper around the pure C# SurvivalModel.
    /// Drives ticks from ambient temperature, weather, radiation zones, and player exertion.
    /// </summary>
    public sealed class SurvivalController : MonoBehaviour
    {
        [SerializeField] private SurvivalConfigSO configAsset;
        [SerializeField] private float hudBroadcastInterval = 0.1f;

        private SurvivalModel _model;
        private float _broadcastTimer;
        private float _currentRadiationExposure;
        private float _ambientTemperatureCelsius = 22f;
        private bool _isSprinting;

        public SurvivalModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        public float AmbientTemperatureCelsius => _ambientTemperatureCelsius;
        public float CurrentRadiationExposure => _currentRadiationExposure;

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

        public void SetConfig(SurvivalConfigSO config)
        {
            configAsset = config;
        }

        public void SetSprinting(bool sprinting)
        {
            _isSprinting = sprinting;
        }

        public void SetAmbientTemperature(float temperatureCelsius)
        {
            _ambientTemperatureCelsius = temperatureCelsius;
        }

        public void SetRadiationExposure(float exposurePerSecond)
        {
            _currentRadiationExposure = Mathf.Max(0f, exposurePerSecond);
        }

        private void Update()
        {
            EnsureInitialized();
            if (_model.IsDead) return;

            _model.Tick(Time.deltaTime, _isSprinting, _ambientTemperatureCelsius, _currentRadiationExposure);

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

        public void ApplyDamage(float amount, string cause)
        {
            EnsureInitialized();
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
            _currentRadiationExposure = 0f;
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
