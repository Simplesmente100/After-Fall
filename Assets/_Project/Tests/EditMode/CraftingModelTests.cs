using System.Collections.Generic;
using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class CraftingModelTests
    {
        [Test]
        public void TryCraft_ConsumesIngredientsAndProducesOutput()
        {
            var inv = new InventoryModel(maxSlots: 10, maxWeight: 30f);
            var wood = new ItemData { Id = "wood", DisplayName = "Madeira", MaxStack = 20, Weight = 0.5f };
            var stone = new ItemData { Id = "stone", DisplayName = "Pedra", MaxStack = 20, Weight = 0.8f };
            var axe = new ItemData { Id = "stone_axe", DisplayName = "Machado de Pedra", MaxStack = 1, Weight = 2.0f };

            inv.TryAddItem(wood, 5, out _);
            inv.TryAddItem(stone, 3, out _);

            var crafting = new CraftingModel();
            crafting.RegisterRecipe(new CraftingRecipeData
            {
                RecipeId = "recipe_stone_axe",
                DisplayName = "Machado de Pedra",
                OutputItemId = "stone_axe",
                OutputQuantity = 1,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "wood", Quantity = 3 },
                    new RecipeIngredient { ItemId = "stone", Quantity = 2 }
                }
            });

            bool crafted = crafting.TryCraft("recipe_stone_axe", inv, axe);

            Assert.IsTrue(crafted);
            Assert.AreEqual(2, inv.GetItemCount("wood"));
            Assert.AreEqual(1, inv.GetItemCount("stone"));
            Assert.AreEqual(1, inv.GetItemCount("stone_axe"));
        }

        [Test]
        public void TryCraft_FailsWhenIngredientsInsufficient()
        {
            var inv = new InventoryModel(maxSlots: 10, maxWeight: 30f);
            var axe = new ItemData { Id = "stone_axe", DisplayName = "Machado de Pedra", MaxStack = 1, Weight = 2.0f };

            var crafting = new CraftingModel();
            crafting.RegisterRecipe(new CraftingRecipeData
            {
                RecipeId = "recipe_stone_axe",
                DisplayName = "Machado de Pedra",
                OutputItemId = "stone_axe",
                OutputQuantity = 1,
                Ingredients = new List<RecipeIngredient>
                {
                    new RecipeIngredient { ItemId = "wood", Quantity = 3 }
                }
            });

            Assert.IsFalse(crafting.TryCraft("recipe_stone_axe", inv, axe));
            Assert.AreEqual(0, inv.GetItemCount("stone_axe"));
        }
    }
}
