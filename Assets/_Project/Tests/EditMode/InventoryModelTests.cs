using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class InventoryModelTests
    {
        [Test]
        public void TryAddItem_RespectsWeightLimitAndStacking()
        {
            var inv = new InventoryModel(maxSlots: 10, maxWeight: 5f);
            var stone = new ItemData { Id = "stone", DisplayName = "Pedra", MaxStack = 3, Weight = 1.0f };

            bool added = inv.TryAddItem(stone, 10, out int addedAmount);

            Assert.IsTrue(added);
            Assert.AreEqual(5, addedAmount);
            Assert.AreEqual(5, inv.GetItemCount("stone"));
            Assert.AreEqual(2, inv.Slots.Count); // 3 + 2
        }

        [Test]
        public void TryConsumeItem_ReducesQuantityAndRestoresSurvivalStats()
        {
            var inv = new InventoryModel(maxSlots: 10, maxWeight: 20f);
            var survival = new SurvivalModel(SurvivalConfigData.CreateDefault());
            survival.Tick(100f, false, 22f, 0f);
            float hungerBefore = survival.Hunger;

            var berries = new ItemData
            {
                Id = "berries",
                DisplayName = "Frutas Silvestres",
                MaxStack = 10,
                Weight = 0.2f,
                IsConsumable = true,
                HungerRestore = 20f
            };

            inv.TryAddItem(berries, 2, out _);
            bool consumed = inv.TryConsumeItem("berries", survival);

            Assert.IsTrue(consumed);
            Assert.AreEqual(1, inv.GetItemCount("berries"));
            Assert.Greater(survival.Hunger, hungerBefore);
        }
    }
}
