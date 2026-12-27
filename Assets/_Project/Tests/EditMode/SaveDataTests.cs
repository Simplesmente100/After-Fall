using NUnit.Framework;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class SaveDataTests
    {
        [Test]
        public void SaveData_SerializesAndRestoresPermadeathLegacyMarkers()
        {
            var original = new SaveData
            {
                WorldSeed = 998877,
                Mode = GameMode.SoloLastSurvivor,
                CurrentLifeNumber = 2,
                DayNumber = 4,
                HourOfDay = 15.5f,
                CurrentWeather = WeatherType.AcidRain,
                PlayerPosition = new Vector3Dto(12.5f, 1.2f, -8.4f)
            };
            original.LegacyMarkers.Add(new LegacyDeathMarker
            {
                LifeNumber = 1,
                Position = new Vector3Dto(24f, 1f, 6f),
                CauseOfDeath = "Intoxicação radioativa",
                SurvivedSeconds = 412f
            });

            string json = JsonUtility.ToJson(original);
            var restored = JsonUtility.FromJson<SaveData>(json);

            Assert.IsNotNull(restored);
            Assert.AreEqual(998877, restored.WorldSeed);
            Assert.AreEqual(2, restored.CurrentLifeNumber);
            Assert.AreEqual(WeatherType.AcidRain, restored.CurrentWeather);
            Assert.AreEqual(1, restored.LegacyMarkers.Count);
            Assert.AreEqual("Intoxicação radioativa", restored.LegacyMarkers[0].CauseOfDeath);
        }
    }
}
