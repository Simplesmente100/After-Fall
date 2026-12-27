using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class FarmingModelTests
    {
        [Test]
        public void PlantWaterSimulateOfflineAndHarvest_ProducesCropAndSeeds()
        {
            var inv = new InventoryModel(10, 30f);
            var seed = new ItemData { Id = "corn_seed", DisplayName = "Semente", MaxStack = 20, Weight = 0.05f };
            var corn = new ItemData { Id = "corn", DisplayName = "Milho", MaxStack = 15, Weight = 0.3f };
            inv.TryAddItem(seed, 2, out _);

            var farming = new FarmingModel();
            farming.RegisterCrop(new CropData
            {
                CropId = "corn",
                DisplayName = "Milho",
                SeedItemId = "corn_seed",
                HarvestItemId = "corn",
                HarvestQuantity = 3,
                SeedReturnQuantity = 1,
                GrowthDurationSeconds = 100f,
                WaterConsumptionPerSecond = 0.005f
            });

            var plot = new CropPlotRecord { PlotId = "plot_1" };
            Assert.IsTrue(farming.TryPlant(plot, "corn", inv, 1000L));
            Assert.AreEqual(1, inv.GetItemCount("corn_seed"));

            farming.WaterPlot(plot, 0.8f);
            farming.SimulateElapsedSeconds(plot, 120f, isRaining: false, nowUtcTicks: 2000L);

            Assert.AreEqual(CropStage.Mature, FarmingModel.GetStage(plot));
            Assert.IsTrue(farming.TryHarvest(plot, inv, corn, seed, out int harvested));
            Assert.AreEqual(3, harvested);
            Assert.AreEqual(3, inv.GetItemCount("corn"));
            Assert.AreEqual(2, inv.GetItemCount("corn_seed"));
            Assert.IsFalse(plot.IsPlanted);
        }
    }
}
