namespace Afterfall.Combat
{
    /// <summary>Stage 2 contract for damageable entities (players, creatures, structures).</summary>
    public interface IDamageable
    {
        float CurrentHealth { get; }
        bool IsAlive { get; }
        void TakeDamage(float amount, string source);
    }
}
