using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum CropStage
    {
        Empty = 0,
        Seeded = 1,
        Sprout = 2,
        Growing = 3,
        Mature = 4,
        Wilted = 5
    }

    [Serializable]
    public sealed class CropData
    {
        public string CropId;
        public string DisplayName;
        public string SeedItemId;
        public string HarvestItemId;
        public int HarvestQuantity = 2;
        public int SeedReturnQuantity = 1;
        public float GrowthDurationSeconds = 240f;
        public float WaterConsumptionPerSecond = 0.004f;
    }

    [Serializable]
    public sealed class CropPlotRecord
    {
        public string PlotId;
        public string CropId;
        public bool IsPlanted;
        public float GrowthProgress; // 0..1
        public float HydrationLevel; // 0..1
        public bool IsWilted;
        public long LastSimulatedUtcTicks;
        public Vector3Dto Position;
    }

    /// <summary>
    /// Pure C# farming simulation supporting soil planting, watering, rain irrigation, wilting, harvesting, and offline growth.
    /// </summary>
    public sealed class FarmingModel
    {
        private readonly Dictionary<string, CropData> _crops = new Dictionary<string, CropData>();

        public void RegisterCrop(CropData crop)
        {
            if (crop == null || string.IsNullOrWhiteSpace(crop.CropId)) return;
            _crops[crop.CropId] = crop;
        }

        public bool TryGetCrop(string cropId, out CropData data)
        {
            return _crops.TryGetValue(cropId, out data);
        }

        public bool TryPlant(CropPlotRecord plot, string cropId, InventoryModel inventory, long nowUtcTicks)
        {
            if (plot == null || plot.IsPlanted || inventory == null) return false;
            if (!_crops.TryGetValue(cropId, out var crop)) return false;
            if (!inventory.TryRemoveItem(crop.SeedItemId, 1)) return false;

            plot.CropId = crop.CropId;
            plot.IsPlanted = true;
            plot.GrowthProgress = 0f;
            plot.IsWilted = false;
            plot.HydrationLevel = Math.Max(plot.HydrationLevel, 0.35f);
            plot.LastSimulatedUtcTicks = nowUtcTicks;
            return true;
        }

        public void WaterPlot(CropPlotRecord plot, float amount = 0.65f)
        {
            if (plot == null) return;
            plot.HydrationLevel = Clamp01(plot.HydrationLevel + Math.Max(0f, amount));
        }

        public void SimulateElapsedSeconds(CropPlotRecord plot, float elapsedSeconds, bool isRaining, long nowUtcTicks)
        {
            if (plot == null || elapsedSeconds <= 0f) return;
            plot.LastSimulatedUtcTicks = nowUtcTicks;

            if (isRaining)
            {
                plot.HydrationLevel = Clamp01(plot.HydrationLevel + elapsedSeconds * 0.02f);
            }

            if (!plot.IsPlanted || plot.IsWilted) return;
            if (!_crops.TryGetValue(plot.CropId, out var crop)) return;

            float duration = Math.Max(10f, crop.GrowthDurationSeconds);
            float waterUse = Math.Max(0.0001f, crop.WaterConsumptionPerSecond);

            if (plot.HydrationLevel > 0.01f)
            {
                float hydratedSeconds = isRaining
                    ? elapsedSeconds
                    : Math.Min(elapsedSeconds, plot.HydrationLevel / waterUse);

                plot.GrowthProgress = Clamp01(plot.GrowthProgress + hydratedSeconds / duration);

                if (!isRaining)
                {
                    plot.HydrationLevel = Clamp01(plot.HydrationLevel - elapsedSeconds * waterUse);
                }

                // If plot remained completely dry for a long period while still growing, it wilts.
                float drySeconds = elapsedSeconds - hydratedSeconds;
                if (drySeconds > duration * 0.75f && plot.GrowthProgress < 1f)
                {
                    plot.IsWilted = true;
                }
            }
            else if (plot.GrowthProgress < 1f && elapsedSeconds > duration * 0.75f)
            {
                plot.IsWilted = true;
            }
        }

        public bool TryHarvest(
            CropPlotRecord plot,
            InventoryModel inventory,
            ItemData harvestItem,
            ItemData seedItem,
            out int harvestedCount)
        {
            harvestedCount = 0;
            if (plot == null || !plot.IsPlanted || inventory == null) return false;
            if (!_crops.TryGetValue(plot.CropId, out var crop)) return false;

            if (plot.IsWilted)
            {
                // Clear dead plant so plot can be reused.
                ResetPlot(plot);
                return true;
            }

            if (plot.GrowthProgress < 0.999f || harvestItem == null) return false;

            inventory.TryAddItem(harvestItem, Math.Max(1, crop.HarvestQuantity), out harvestedCount);
            if (seedItem != null && crop.SeedReturnQuantity > 0)
            {
                inventory.TryAddItem(seedItem, crop.SeedReturnQuantity, out _);
            }

            ResetPlot(plot);
            return true;
        }

        public static CropStage GetStage(CropPlotRecord plot)
        {
            if (plot == null || !plot.IsPlanted) return CropStage.Empty;
            if (plot.IsWilted) return CropStage.Wilted;
            if (plot.GrowthProgress >= 0.999f) return CropStage.Mature;
            if (plot.GrowthProgress >= 0.60f) return CropStage.Growing;
            if (plot.GrowthProgress >= 0.25f) return CropStage.Sprout;
            return CropStage.Seeded;
        }

        private static void ResetPlot(CropPlotRecord plot)
        {
            plot.IsPlanted = false;
            plot.CropId = string.Empty;
            plot.GrowthProgress = 0f;
            plot.IsWilted = false;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
