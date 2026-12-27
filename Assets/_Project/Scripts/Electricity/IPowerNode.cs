namespace Afterfall.Electricity
{
    /// <summary>Stage 3 contract for generators, solar panels, batteries, and power consumers.</summary>
    public interface IPowerNode
    {
        float GenerationWatts { get; }
        float ConsumptionWatts { get; }
        float StoredWattHours { get; }
    }
}
