namespace Afterfall.Farming
{
    /// <summary>Stage 2 contract for soil plots, irrigation, and offline growth simulation.</summary>
    public interface ICropPlot
    {
        bool IsPlanted { get; }
        float GrowthProgress { get; }
        float HydrationLevel { get; }
        void SimulateElapsedSeconds(float elapsedSeconds);
    }
}
