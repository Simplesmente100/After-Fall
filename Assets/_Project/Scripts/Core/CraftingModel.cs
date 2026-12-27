using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    [Serializable]
    public struct RecipeIngredient
    {
        public string ItemId;
        public int Quantity;
    }

    [Serializable]
    public sealed class CraftingRecipeData
    {
        public string RecipeId;
        public string DisplayName;
        public string OutputItemId;
        public int OutputQuantity = 1;
        public int TechTier = 1;
        public List<RecipeIngredient> Ingredients = new List<RecipeIngredient>();
    }

    /// <summary>
    /// Pure C# crafting rule engine decoupled from Unity UI.
    /// </summary>
    public sealed class CraftingModel
    {
        private readonly List<CraftingRecipeData> _recipes = new List<CraftingRecipeData>();

        public IReadOnlyList<CraftingRecipeData> Recipes => _recipes;

        public void RegisterRecipe(CraftingRecipeData recipe)
        {
            if (recipe == null || string.IsNullOrWhiteSpace(recipe.RecipeId)) return;
            for (int i = 0; i < _recipes.Count; i++)
            {
                if (_recipes[i].RecipeId == recipe.RecipeId)
                {
                    _recipes[i] = recipe;
                    return;
                }
            }
            _recipes.Add(recipe);
        }

        public bool CanCraft(CraftingRecipeData recipe, InventoryModel inventory)
        {
            if (recipe == null || inventory == null) return false;
            if (recipe.Ingredients == null || recipe.Ingredients.Count == 0) return false;

            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                var ing = recipe.Ingredients[i];
                if (ing.Quantity <= 0) continue;
                if (inventory.GetItemCount(ing.ItemId) < ing.Quantity)
                {
                    return false;
                }
            }

            return true;
        }

        public bool TryCraft(string recipeId, InventoryModel inventory, ItemData outputItem)
        {
            if (inventory == null || outputItem == null) return false;
            CraftingRecipeData recipe = null;
            for (int i = 0; i < _recipes.Count; i++)
            {
                if (_recipes[i].RecipeId == recipeId)
                {
                    recipe = _recipes[i];
                    break;
                }
            }

            if (recipe == null || !CanCraft(recipe, inventory))
            {
                return false;
            }

            // Consume ingredients first, then add output.
            for (int i = 0; i < recipe.Ingredients.Count; i++)
            {
                var ing = recipe.Ingredients[i];
                if (ing.Quantity > 0)
                {
                    inventory.TryRemoveItem(ing.ItemId, ing.Quantity);
                }
            }

            inventory.TryAddItem(outputItem, Math.Max(1, recipe.OutputQuantity), out _);
            return true;
        }
    }
}
