using System;

namespace Afterfall.Core
{
    /// <summary>
    /// Pure C# immutable-style item definition DTO used across Inventory, Crafting, and Persistence.
    /// </summary>
    [Serializable]
    public sealed class ItemData
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public ItemCategory Category;
        public ItemRarity Rarity;
        public int MaxStack = 20;
        public float Weight = 0.5f;
        public float MaxDurability = 100f;
        public bool IsConsumable;

        // Consumable / medical effects
        public float HealthRestore;
        public float HungerRestore;
        public float ThirstRestore;
        public float StaminaRestore;
        public float RadiationDelta;
        public MedicalCondition CuresCondition;
    }
}
