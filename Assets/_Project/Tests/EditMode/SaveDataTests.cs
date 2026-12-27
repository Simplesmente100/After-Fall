using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class SaveDataTests
    {
        [Test]
        public void SaveData_SerializesStage1AndStage2BuildingsCropsAndLegacyMarkers()
        {
            var original = new SaveData
            {
                WorldSeed = 998877,
                Mode = GameMode.SoloLastSurvivor,
                CurrentLifeNumber = 2,
                DayNumber = 4,
                HourOfDay = 15.5f,
                CurrentWeather = WeatherType.Rain,
                PlayerPosition = new Vector3Dto(12.5f, 1.2f, -8.4f),
                SavedAtUtcTicks = 638900000000000000L
            };
            original.LegacyMarkers.Add(new LegacyDeathMarker
            {
                LifeNumber = 1,
                Position = new Vector3Dto(24f, 1f, 6f),
                CauseOfDeath = "Intoxicação radioativa",
                SurvivedSeconds = 412f
            });
            original.Buildings.Add(new PlacedBuildingRecord
            {
                InstanceId = "b_01",
                PieceId = "storage_crate",
                Position = new Vector3Dto(4f, 0f, 4f),
                Yaw = 90f,
                Durability = 120f,
                MaxDurability = 150f,
                OwnerLifeNumber = 1,
                IsLegacyRemnant = true,
                StoredItems = new List<InventorySlot>
                {
                    new InventorySlot { ItemId = "wood", Quantity = 10, Durability = 100f }
                }
            });
            original.CropPlots.Add(new CropPlotRecord
            {
                PlotId = "plot_1",
                CropId = "corn",
                IsPlanted = true,
                GrowthProgress = 0.65f,
                HydrationLevel = 0.5f,
                LastSimulatedUtcTicks = 638900000000000000L
            });

            string json = JsonUtility.ToJson(original);
            var restored = JsonUtility.FromJson<SaveData>(json);

            Assert.IsNotNull(restored);
            Assert.AreEqual(2, restored.SchemaVersion);
            Assert.AreEqual(1, restored.LegacyMarkers.Count);
            Assert.AreEqual(1, restored.Buildings.Count);
            Assert.AreEqual("storage_crate", restored.Buildings[0].PieceId);
            Assert.AreEqual(1, restored.Buildings[0].StoredItems.Count);
            Assert.AreEqual(1, restored.CropPlots.Count);
            Assert.AreEqual(0.65f, restored.CropPlots[0].GrowthProgress, 0.001f);
        }
    }
}
