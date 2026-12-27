using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class VehicleModelTests
    {
        [Test]
        public void BrokenVehicle_RequiresRepairAndFuel_ThenBurnsFuelWhenDriving()
        {
            var inv = new InventoryModel(10, 40f);
            inv.TryAddItem(new ItemData { Id = "scrap", MaxStack = 20, Weight = 0.5f }, 2, out _);
            inv.TryAddItem(new ItemData { Id = "fuel_can", MaxStack = 5, Weight = 3.0f }, 1, out _);

            var vehicle = new VehicleModel(new VehicleRecord
            {
                VehicleId = "pickup_1",
                DisplayName = "Pickup",
                Durability = 10f,
                MaxDurability = 100f,
                FuelLevel = 0f,
                MaxFuel = 100f,
                FuelBurnPerSecondMoving = 2f
            });

            Assert.IsFalse(vehicle.CanOperate);
            Assert.IsTrue(vehicle.TryRepair(inv, "scrap", 2, 40f));
            Assert.IsFalse(vehicle.CanOperate); // Still no fuel
            Assert.IsTrue(vehicle.TryRefuel(inv, "fuel_can", 40f));
            Assert.IsTrue(vehicle.CanOperate);

            vehicle.TickDrive(5f, 1f);
            Assert.AreEqual(30f, vehicle.Record.FuelLevel, 0.01f);
        }
    }
}
