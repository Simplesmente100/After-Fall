using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Inventory
{
    [CreateAssetMenu(fileName = "NewItem", menuName = "Afterfall/Items/Item Definition")]
    public sealed class ItemDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string itemId = "item_id";
        public string displayName = "Novo Item";
        [TextArea(2, 4)] public string description = string.Empty;
        public ItemCategory category = ItemCategory.Material;
        public ItemRarity rarity = ItemRarity.Common;
        public Sprite icon;

        [Header("Physical & Stack")]
        [Min(1)] public int maxStack = 20;
        [Min(0f)] public float weight = 0.5f;
        [Min(1f)] public float maxDurability = 100f;

        [Header("Consumable / Medical")]
        public bool isConsumable;
        public float healthRestore;
        public float hungerRestore;
        public float thirstRestore;
        public float staminaRestore;
        public float radiationDelta;
        public MedicalCondition curesCondition = MedicalCondition.None;

        public ItemData ToItemData()
        {
            return new ItemData
            {
                Id = itemId,
                DisplayName = displayName,
                Description = description,
                Category = category,
                Rarity = rarity,
                MaxStack = maxStack,
                Weight = weight,
                MaxDurability = maxDurability,
                IsConsumable = isConsumable,
                HealthRestore = healthRestore,
                HungerRestore = hungerRestore,
                ThirstRestore = thirstRestore,
                StaminaRestore = staminaRestore,
                RadiationDelta = radiationDelta,
                CuresCondition = curesCondition
            };
        }
    }
}
