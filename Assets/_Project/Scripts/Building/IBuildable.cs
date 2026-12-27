namespace Afterfall.Building
{
    /// <summary>Stage 2 contract for modular shelters, walls, bunkers, and base durability.</summary>
    public interface IBuildable
    {
        string StructureId { get; }
        float Durability { get; }
        float MaxDurability { get; }
        void ApplyDamage(float amount);
        void Repair(float amount);
    }
}
