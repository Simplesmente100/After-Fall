using UnityEngine;
using Afterfall.Core;

namespace Afterfall.World
{
    /// <summary>
    /// 24-hour day/night lighting, sunlight factor (for solar panels), and ambient temperature controller.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light sunLight;
        [SerializeField] private float dayLengthMinutes = 12f;
        [SerializeField] private float currentHour = 8f;
        [SerializeField] private int dayNumber = 1;
        [SerializeField] private float minNightTempCelsius = 10f;
        [SerializeField] private float maxDayTempCelsius = 28f;

        private float _lastBroadcastMinute = -1f;

        public int DayNumber => dayNumber;
        public float CurrentHour => currentHour;

        public float SunlightFactor
        {
            get
            {
                if (currentHour < 6f || currentHour > 18.5f) return 0f;
                return Mathf.Sin(Mathf.InverseLerp(6f, 18.5f, currentHour) * Mathf.PI);
            }
        }

        public float BaseAmbientTemperatureCelsius
        {
            get
            {
                float radians = ((currentHour - 8f) / 24f) * Mathf.PI * 2f;
                float t = (Mathf.Sin(radians) + 1f) * 0.5f;
                return Mathf.Lerp(minNightTempCelsius, maxDayTempCelsius, t);
            }
        }

        public void SetSunLight(Light directionalLight) => sunLight = directionalLight;

        public void SetTime(int day, float hour)
        {
            dayNumber = Mathf.Max(1, day);
            currentHour = Mathf.Repeat(hour, 24f);
            UpdateLighting();
            EventBus.Publish(new TimeOfDayChangedEvent(dayNumber, currentHour));
        }

        private void Update()
        {
            float hoursPerSecond = 24f / Mathf.Max(60f, dayLengthMinutes * 60f);
            currentHour += hoursPerSecond * Time.deltaTime;
            if (currentHour >= 24f)
            {
                currentHour -= 24f;
                dayNumber++;
            }

            UpdateLighting();

            int totalMinutes = Mathf.FloorToInt(currentHour * 60f);
            if (Mathf.Abs(totalMinutes - _lastBroadcastMinute) >= 1f)
            {
                _lastBroadcastMinute = totalMinutes;
                EventBus.Publish(new TimeOfDayChangedEvent(dayNumber, currentHour));
            }
        }

        private void UpdateLighting()
        {
            if (sunLight == null) return;

            float sunAngle = (currentHour / 24f) * 360f - 90f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);

            float dayFactor = SunlightFactor;
            sunLight.intensity = Mathf.Lerp(0.12f, 1.35f, dayFactor);
            sunLight.color = Color.Lerp(new Color(0.35f, 0.45f, 0.7f), new Color(1f, 0.94f, 0.84f), dayFactor);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.12f, 0.14f, 0.2f), new Color(0.45f, 0.48f, 0.52f), dayFactor);
        }
    }
}
