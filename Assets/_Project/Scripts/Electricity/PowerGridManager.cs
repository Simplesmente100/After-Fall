using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Weather;
using Afterfall.World;

namespace Afterfall.Electricity
{
    /// <summary>
    /// Ticks the base electrical grid using DayNightCycle sunlight and DynamicWeatherManager cloud cover.
    /// </summary>
    public sealed class PowerGridManager : MonoBehaviour
    {
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private DynamicWeatherManager weatherManager;
        [SerializeField] private float broadcastInterval = 1.0f;

        private readonly PowerGridModel _model = new PowerGridModel();
        private float _broadcastTimer;

        public PowerGridModel Model => _model;

        public void Configure(DayNightCycle cycle, DynamicWeatherManager weather)
        {
            dayNightCycle = cycle;
            weatherManager = weather;
        }

        private void Awake()
        {
            ServiceLocator.Register(this);
        }

        public void RegisterNode(PowerNodeRecord record)
        {
            _model.RegisterNode(record);
        }

        private void Update()
        {
            float sun = dayNightCycle != null ? dayNightCycle.SunlightFactor : 0.7f;
            float weatherMult = 1.0f;
            if (weatherManager != null)
            {
                weatherMult = weatherManager.CurrentWeather switch
                {
                    WeatherType.Clear => 1.0f,
                    WeatherType.Heatwave => 1.0f,
                    WeatherType.Overcast => 0.55f,
                    WeatherType.Rain => 0.35f,
                    WeatherType.AcidRain => 0.30f,
                    WeatherType.RadiationStorm => 0.25f,
                    _ => 0.7f
                };
            }

            _model.Tick(Time.deltaTime, sun, weatherMult);

            _broadcastTimer += Time.deltaTime;
            if (_broadcastTimer >= broadcastInterval)
            {
                _broadcastTimer = 0f;
                EventBus.Publish(new PowerGridUpdatedEvent(
                    _model.TotalGenerationWatts,
                    _model.TotalConsumptionWatts,
                    _model.TotalStoredWh));
            }
        }

        public List<PowerNodeRecord> CaptureSnapshot() => _model.CaptureSnapshot();
        public void RestoreSnapshot(IEnumerable<PowerNodeRecord> saved) => _model.RestoreSnapshot(saved);
    }
}
