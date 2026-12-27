using UnityEngine;

namespace Afterfall.Vehicles
{
    [CreateAssetMenu(fileName = "NewVehicle", menuName = "Afterfall/Vehicles/Vehicle Definition")]
    public sealed class VehicleDefinitionSO : ScriptableObject
    {
        public string vehicleId = "pickup_truck";
        public string displayName = "Caminhonete Abandonada";
        [Min(10f)] public float maxFuel = 100f;
        [Min(20f)] public float maxDurability = 100f;
        public float initialDurability = 25f;
        public float initialFuel = 15f;
        public float maxSpeed = 13.5f;
        public float turnSpeedDegrees = 85f;
        public float fuelBurnPerSecondMoving = 1.2f;
        public int repairScrapCost = 2;
    }
}
