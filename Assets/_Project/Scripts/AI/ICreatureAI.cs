namespace Afterfall.AI
{
    public enum CreatureState { Idle, Patrol, Investigate, Chase, Attack, Flee }

    /// <summary>Stage 2 contract for wildlife, infected, and mutant state machines.</summary>
    public interface ICreatureAI
    {
        CreatureState CurrentState { get; }
        void AlertToNoise(UnityEngine.Vector3 worldPosition, float loudness);
    }
}
