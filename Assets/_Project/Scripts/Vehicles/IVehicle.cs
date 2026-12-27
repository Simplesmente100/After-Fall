namespace Afterfall.Vehicles
{
    /// <summary>Stage 3 contract for repairable vehicles with fuel and cargo capacity.</summary>
    public interface IVehicle
    {
        string VehicleId { get; }
        float FuelLevel { get; }
        float Durability { get; }
        bool CanOperate { get; }
    }
}
