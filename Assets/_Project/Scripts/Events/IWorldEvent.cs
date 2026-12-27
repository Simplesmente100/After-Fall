namespace Afterfall.Events
{
    /// <summary>Stage 3 contract for dynamic world events (helicopter crashes, convoys, radio drops).</summary>
    public interface IWorldEvent
    {
        string EventId { get; }
        bool IsActive { get; }
        void Trigger();
    }
}
