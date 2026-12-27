namespace Afterfall.AI
{
    public enum CreatureState
    {
        Idle = 0,
        Patrol = 1,
        Investigate = 2,
        Chase = 3,
        Attack = 4,
        Flee = 5,
        Dead = 6
    }

    /// <summary>Stage 2 contract for wildlife, infected, and mutant state machines.</summary>
    public interface ICreatureAI
    {
        CreatureState CurrentState { get; }
        void AlertToNoise(UnityEngine.Vector3 worldPosition, float loudness);
    }
}
