using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;
using Afterfall.World;

namespace Afterfall.Weather
{
    /// <summary>
    /// Dynamic post-apocalyptic weather state machine affecting temperature, fog, rain irrigation, and weather radiation.
    /// </summary>
    public sealed class DynamicWeatherManager : MonoBehaviour
    {
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private float weatherChangeIntervalSeconds = 180f;
        [SerializeField] private WeatherType currentWeather = WeatherType.Clear;

        private float _timer;

        public WeatherType CurrentWeather => currentWeather;
        public float TemperatureOffsetCelsius { get; private set; }
        public float AmbientRadiationBonus { get; private set; }
        public bool IsRaining => currentWeather == WeatherType.Rain || currentWeather == WeatherType.AcidRain;

        public void Configure(DayNightCycle cycle, SurvivalController survival)
        {
            dayNightCycle = cycle;
            survivalController = survival;
            ApplyWeather(currentWeather);
        }

        private void Start()
        {
            ApplyWeather(currentWeather);
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= weatherChangeIntervalSeconds)
            {
                _timer = 0f;
                int nextIndex = ((int)currentWeather + 1) % 7;
                ApplyWeather((WeatherType)nextIndex);
            }

            if (survivalController != null)
            {
                float baseTemp = dayNightCycle != null ? dayNightCycle.BaseAmbientTemperatureCelsius : 22f;
                survivalController.SetAmbientTemperature(baseTemp + TemperatureOffsetCelsius);
                survivalController.SetWeatherRadiationExposure(AmbientRadiationBonus);
            }
        }

        public void ApplyWeather(WeatherType weather)
        {
            currentWeather = weather;
            switch (weather)
            {
                case WeatherType.Clear:
                    TemperatureOffsetCelsius = 0f;
                    AmbientRadiationBonus = 0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.004f;
                    RenderSettings.fogColor = new Color(0.68f, 0.72f, 0.75f);
                    break;
                case WeatherType.Overcast:
                    TemperatureOffsetCelsius = -2f;
                    AmbientRadiationBonus = 0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.008f;
                    RenderSettings.fogColor = new Color(0.55f, 0.58f, 0.60f);
                    break;
                case WeatherType.Rain:
                    TemperatureOffsetCelsius = -5f;
                    AmbientRadiationBonus = 0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.012f;
                    RenderSettings.fogColor = new Color(0.45f, 0.50f, 0.55f);
                    break;
                case WeatherType.AcidRain:
                    TemperatureOffsetCelsius = -3f;
                    AmbientRadiationBonus = 0.5f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.016f;
                    RenderSettings.fogColor = new Color(0.52f, 0.58f, 0.35f);
                    break;
                case WeatherType.Heatwave:
                    TemperatureOffsetCelsius = 14f;
                    AmbientRadiationBonus = 0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.006f;
                    RenderSettings.fogColor = new Color(0.82f, 0.70f, 0.54f);
                    break;
                case WeatherType.ColdSnap:
                    TemperatureOffsetCelsius = -18f;
                    AmbientRadiationBonus = 0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.010f;
                    RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
                    break;
                case WeatherType.RadiationStorm:
                    TemperatureOffsetCelsius = 2f;
                    AmbientRadiationBonus = 2.0f;
                    RenderSettings.fog = true;
                    RenderSettings.fogDensity = 0.022f;
                    RenderSettings.fogColor = new Color(0.58f, 0.62f, 0.25f);
                    break;
            }

            if (survivalController != null)
            {
                survivalController.SetWeatherRadiationExposure(AmbientRadiationBonus);
            }

            EventBus.Publish(new WeatherChangedEvent(currentWeather, TemperatureOffsetCelsius));
        }

        public static string FormatWeatherPtBr(WeatherType weather)
        {
            return weather switch
            {
                WeatherType.Clear => "Céu Limpo",
                WeatherType.Overcast => "Nublado",
                WeatherType.Rain => "Chuva",
                WeatherType.AcidRain => "Chuva Ácida",
                WeatherType.Heatwave => "Onda de Calor",
                WeatherType.ColdSnap => "Onda de Frio",
                WeatherType.RadiationStorm => "Tempestade Radioativa",
                _ => "Desconhecido"
            };
        }
    }
}
