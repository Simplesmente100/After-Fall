using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.Farming
{
    [CreateAssetMenu(fileName = "NewCrop", menuName = "Afterfall/Farming/Crop Definition")]
    public sealed class CropDefinitionSO : ScriptableObject
    {
        public string cropId = "corn";
        public string displayName = "Milho";
        public ItemDefinitionSO seedItem;
        public ItemDefinitionSO harvestItem;
        [Min(1)] public int harvestQuantity = 2;
        [Min(0)] public int seedReturnQuantity = 1;
        [Min(15f)] public float growthDurationSeconds = 180f;
        [Min(0.0005f)] public float waterConsumptionPerSecond = 0.004f;
        public Color matureColor = new Color(0.85f, 0.74f, 0.22f);

        public CropData ToData()
        {
            return new CropData
            {
                CropId = cropId,
                DisplayName = displayName,
                SeedItemId = seedItem != null ? seedItem.itemId : string.Empty,
                HarvestItemId = harvestItem != null ? harvestItem.itemId : string.Empty,
                HarvestQuantity = harvestQuantity,
                SeedReturnQuantity = seedReturnQuantity,
                GrowthDurationSeconds = growthDurationSeconds,
                WaterConsumptionPerSecond = waterConsumptionPerSecond
            };
        }
    }
}
