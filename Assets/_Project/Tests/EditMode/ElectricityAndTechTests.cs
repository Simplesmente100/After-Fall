using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class ElectricityAndTechTests
    {
        [Test]
        public void PowerGrid_PriorityLoadShedding_AndBatteryCharge()
        {
            var grid = new PowerGridModel();
            var solar = new PowerNodeRecord { NodeId = "solar", NodeType = PowerNodeType.SolarPanel, BaseGenerationWatts = 100f, IsEnabled = true };
            var bat = new PowerNodeRecord { NodeId = "bat", NodeType = PowerNodeType.BatteryBank, MaxStorageWh = 100f, StoredWh = 0f, IsEnabled = true };
            var turret = new PowerNodeRecord { NodeId = "turret", NodeType = PowerNodeType.AutoTurret, BaseConsumptionWatts = 70f, Priority = 5, IsEnabled = true };
            var light = new PowerNodeRecord { NodeId = "light", NodeType = PowerNodeType.Worklight, BaseConsumptionWatts = 50f, Priority = 1, IsEnabled = true };

            grid.RegisterNode(solar);
            grid.RegisterNode(bat);
            grid.RegisterNode(turret);
            grid.RegisterNode(light);

            // 100W solar covers high-priority turret (70W), sheds low-priority light (50W), and charges battery with 30W surplus.
            grid.Tick(3600f, sunlightFactor01: 1f, weatherSolarMultiplier: 1f);

            Assert.IsTrue(turret.IsPowered);
            Assert.IsFalse(light.IsPowered);
            Assert.AreEqual(30f, bat.StoredWh, 0.1f);
        }

        [Test]
        public void TechTree_EnforcesPrerequisites_AndConsumesMaterials()
        {
            var tree = TechTreeModel.CreateDefaultAfterfallTree();
            var inv = new InventoryModel(10, 40f);
            inv.TryAddItem(new ItemData { Id = "scrap", MaxStack = 20, Weight = 0.5f }, 3, out _);
            inv.TryAddItem(new ItemData { Id = "wood", MaxStack = 20, Weight = 0.5f }, 2, out _);

            Assert.IsTrue(tree.IsUnlocked("tech_primitive"));
            Assert.IsFalse(tree.CanUnlock("tech_electricity", inv)); // Prerequisite not met
            Assert.IsTrue(tree.TryUnlock("tech_scrap_mechanics", inv));
            Assert.IsTrue(tree.IsUnlocked("tech_scrap_mechanics"));
            Assert.AreEqual(0, inv.GetItemCount("scrap"));
        }
    }
}
