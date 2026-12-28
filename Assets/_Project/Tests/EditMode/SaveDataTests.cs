using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class SaveDataTests
    {
        [Test]
        public void SaveData_SerializesStages1Through3Completely()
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
            original.LegacyMarkers.Add(new LegacyDeathMarker { LifeNumber = 1, Position = new Vector3Dto(24f, 1f, 6f), CauseOfDeath = "Intoxicação radioativa", SurvivedSeconds = 412f });
            original.Buildings.Add(new PlacedBuildingRecord { InstanceId = "b_01", PieceId = "storage_crate", Durability = 120f, MaxDurability = 150f, IsLegacyRemnant = true, StoredItems = new List<InventorySlot> { new InventorySlot { ItemId = "wood", Quantity = 10, Durability = 100f } } });
            original.CropPlots.Add(new CropPlotRecord { PlotId = "plot_1", CropId = "corn", IsPlanted = true, GrowthProgress = 0.65f, HydrationLevel = 0.5f });
            original.PowerNodes.Add(new PowerNodeRecord { NodeId = "gen_1", NodeType = PowerNodeType.FuelGenerator, FuelLevel = 55f, IsEnabled = true });
            original.UnlockedTechIds.Add("tech_electricity");
            original.Vehicles.Add(new VehicleRecord { VehicleId = "pickup_1", DisplayName = "Pickup", FuelLevel = 42f, Durability = 80f });
            original.Factions.Add(new FactionRecord { FactionId = "traders_guild", DisplayName = "Caravana", Reputation = 35 });
            original.ActiveWorldEvents.Add(new WorldEventRecord { EventId = "ev_1", EventType = WorldEventType.HelicopterCrash, Title = "Queda", RemainingSeconds = 120f, IsActive = true });

            string json = JsonUtility.ToJson(original);
            var restored = JsonUtility.FromJson<SaveData>(json);

            Assert.IsNotNull(restored);
            Assert.AreEqual(original.SchemaVersion, restored.SchemaVersion);
            Assert.AreEqual(1, restored.Buildings.Count);
            Assert.AreEqual(1, restored.CropPlots.Count);
            Assert.AreEqual(1, restored.PowerNodes.Count);
            Assert.AreEqual(1, restored.UnlockedTechIds.Count);
            Assert.AreEqual(1, restored.Vehicles.Count);
            Assert.AreEqual(42f, restored.Vehicles[0].FuelLevel, 0.01f);
            Assert.AreEqual(1, restored.Factions.Count);
            Assert.AreEqual(35, restored.Factions[0].Reputation);
            Assert.AreEqual(1, restored.ActiveWorldEvents.Count);
        }
    }
}
