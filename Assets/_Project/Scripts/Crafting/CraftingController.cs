using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.Crafting
{
    public sealed class CraftingController : MonoBehaviour
    {
        [SerializeField] private List<CraftingRecipeSO> recipes = new List<CraftingRecipeSO>();
        [SerializeField] private InventoryController inventoryController;

        private CraftingModel _model;

        public IReadOnlyList<CraftingRecipeSO> RecipeAssets => recipes;

        public CraftingModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            ServiceLocator.Register(this);
        }

        public void Configure(InventoryController inventory, List<CraftingRecipeSO> recipeList)
        {
            inventoryController = inventory;
            recipes = recipeList ?? new List<CraftingRecipeSO>();
            _model = null;
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_model != null) return;
            _model = new CraftingModel();
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] != null)
                {
                    _model.RegisterRecipe(recipes[i].ToData());
                }
            }
        }

        public bool CanCraft(CraftingRecipeSO recipe)
        {
            if (recipe == null || inventoryController == null) return false;
            EnsureInitialized();
            return _model.CanCraft(recipe.ToData(), inventoryController.Model);
        }

        public bool TryCraft(CraftingRecipeSO recipe)
        {
            if (recipe == null || recipe.outputItem == null || inventoryController == null) return false;
            EnsureInitialized();

            var outputData = recipe.outputItem.ToItemData();
            bool ok = _model.TryCraft(recipe.recipeId, inventoryController.Model, outputData);
            if (ok)
            {
                EventBus.Publish(new ItemCraftedEvent(recipe.recipeId, outputData.Id, recipe.outputQuantity));
            }
            return ok;
        }
    }
}
