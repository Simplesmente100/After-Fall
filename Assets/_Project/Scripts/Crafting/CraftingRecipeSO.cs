using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.Crafting
{
    [Serializable]
    public struct RecipeIngredientEntry
    {
        public ItemDefinitionSO item;
        [Min(1)] public int quantity;
    }

    [CreateAssetMenu(fileName = "NewRecipe", menuName = "Afterfall/Crafting/Crafting Recipe")]
    public sealed class CraftingRecipeSO : ScriptableObject
    {
        public string recipeId = "recipe_id";
        public string displayName = "Nova Receita";
        public ItemDefinitionSO outputItem;
        [Min(1)] public int outputQuantity = 1;
        [Min(1)] public int techTier = 1;
        public List<RecipeIngredientEntry> ingredients = new List<RecipeIngredientEntry>();

        public CraftingRecipeData ToData()
        {
            var data = new CraftingRecipeData
            {
                RecipeId = recipeId,
                DisplayName = displayName,
                OutputItemId = outputItem != null ? outputItem.itemId : string.Empty,
                OutputQuantity = outputQuantity,
                TechTier = techTier,
                Ingredients = new List<RecipeIngredient>(ingredients.Count)
            };

            for (int i = 0; i < ingredients.Count; i++)
            {
                if (ingredients[i].item == null) continue;
                data.Ingredients.Add(new RecipeIngredient
                {
                    ItemId = ingredients[i].item.itemId,
                    Quantity = Mathf.Max(1, ingredients[i].quantity)
                });
            }

            return data;
        }
    }
}
