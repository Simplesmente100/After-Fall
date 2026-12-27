using System.Collections.Generic;
using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class BuildingModelTests
    {
        [Test]
        public void TryPlaceBuilding_ConsumesMaterials_AndPreservesOnPermadeath()
        {
            var inv = new InventoryModel(10, 40f);
            var wood = new ItemData { Id = "wood", DisplayName = "Madeira", MaxStack = 30, Weight = 0.5f };
            inv.TryAddItem(wood, 6, out _);

            var building = new BuildingModel();
            building.RegisterPiece(new BuildingPieceData
            {
                PieceId = "wood_wall",
                DisplayName = "Parede de Madeira",
                PieceType = BuildingPieceType.WoodWall,
                MaxDurability = 150f,
                DecayPerHour = 1f,
                Costs = new List<RecipeIngredient> { new RecipeIngredient { ItemId = "wood", Quantity = 4 } }
            });

            bool placed = building.TryPlaceBuilding("wood_wall", new Vector3Dto(2f, 0f, 4f), 90f, 1, inv, out var rec);

            Assert.IsTrue(placed);
            Assert.NotNull(rec);
            Assert.AreEqual(2, inv.GetItemCount("wood"));
            Assert.AreEqual(150f, rec.Durability);

            building.ApplyDamage(rec.InstanceId, 50f, out bool destroyed);
            Assert.IsFalse(destroyed);
            Assert.AreEqual(100f, rec.Durability);

            building.Repair(rec.InstanceId, 30f);
            Assert.AreEqual(130f, rec.Durability);

            building.MarkAllAsLegacyOnPermadeath();
            Assert.IsTrue(rec.IsLegacyRemnant);
        }
    }
}
