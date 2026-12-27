using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    [Serializable]
    public sealed class VehicleRecord
    {
        public string VehicleId;
        public string DisplayName;
        public Vector3Dto Position;
        public float Yaw;
        public float FuelLevel;
        public float MaxFuel = 100f;
        public float Durability = 25f;
        public float MaxDurability = 100f;
        public float FuelBurnPerSecondMoving = 1.2f;
        public float MaxSpeed = 13.5f;
        public List<InventorySlot> CargoSlots = new List<InventorySlot>();
    }

    /// <summary>
    /// Pure C# vehicle state logic: repair, refueling, driving fuel burn, durability damage, and cargo storage.
    /// </summary>
    public sealed class VehicleModel
    {
        public VehicleRecord Record { get; private set; }
        public InventoryModel CargoInventory { get; }

        public bool CanOperate => Record != null && Record.Durability >= 20f && Record.FuelLevel > 0.1f;

        public VehicleModel(VehicleRecord initialRecord, int cargoSlots = 12, float cargoMaxWeight = 80f)
        {
            Record = initialRecord ?? new VehicleRecord { VehicleId = "pickup_1", DisplayName = "Caminhonete Abandonada" };
            if (Record.CargoSlots == null) Record.CargoSlots = new List<InventorySlot>();
            CargoInventory = new InventoryModel(cargoSlots, cargoMaxWeight);
            CargoInventory.RestoreSnapshot(Record.CargoSlots);
        }

        public bool TryRepair(InventoryModel playerInventory, string scrapItemId = "scrap", int scrapCost = 2, float repairAmount = 35f)
        {
            if (playerInventory == null || Record == null || Record.Durability >= Record.MaxDurability) return false;
            if (!playerInventory.TryRemoveItem(scrapItemId, scrapCost)) return false;

            Record.Durability = Math.Min(Record.MaxDurability, Record.Durability + Math.Max(1f, repairAmount));
            return true;
        }

        public bool TryRefuel(InventoryModel playerInventory, string fuelItemId = "fuel_can", float fuelAmount = 45f)
        {
            if (playerInventory == null || Record == null || Record.FuelLevel >= Record.MaxFuel) return false;
            if (!playerInventory.TryRemoveItem(fuelItemId, 1)) return false;

            Record.FuelLevel = Math.Min(Record.MaxFuel, Record.FuelLevel + Math.Max(1f, fuelAmount));
            return true;
        }

        public bool TickDrive(float deltaTime, float throttleAbs01)
        {
            if (!CanOperate || deltaTime <= 0f) return false;
            if (throttleAbs01 > 0.05f)
            {
                float burn = Record.FuelBurnPerSecondMoving * Math.Min(1f, throttleAbs01) * deltaTime;
                Record.FuelLevel = Math.Max(0f, Record.FuelLevel - burn);
            }
            return CanOperate;
        }

        public void ApplyDamage(float amount)
        {
            if (Record == null || amount <= 0f) return;
            Record.Durability = Math.Max(0f, Record.Durability - amount);
        }

        public VehicleRecord CaptureSnapshot(Vector3Dto position, float yaw)
        {
            Record.Position = position;
            Record.Yaw = yaw;
            Record.CargoSlots = CargoInventory.CaptureSnapshot();
            return new VehicleRecord
            {
                VehicleId = Record.VehicleId,
                DisplayName = Record.DisplayName,
                Position = Record.Position,
                Yaw = Record.Yaw,
                FuelLevel = Record.FuelLevel,
                MaxFuel = Record.MaxFuel,
                Durability = Record.Durability,
                MaxDurability = Record.MaxDurability,
                FuelBurnPerSecondMoving = Record.FuelBurnPerSecondMoving,
                MaxSpeed = Record.MaxSpeed,
                CargoSlots = CargoInventory.CaptureSnapshot()
            };
        }

        public void RestoreSnapshot(VehicleRecord saved)
        {
            if (saved == null) return;
            Record = saved;
            if (Record.CargoSlots == null) Record.CargoSlots = new List<InventorySlot>();
            CargoInventory.RestoreSnapshot(Record.CargoSlots);
        }
    }
}
