using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
using Afterfall.Crafting;
using Afterfall.Inventory;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile crafting panel showing available recipes, ingredient counts, and Craft button.
    /// </summary>
    public sealed class CraftingUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform listContainer;
        [SerializeField] private CraftingController craftingController;
        [SerializeField] private InventoryController inventoryController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root, Transform container,
            CraftingController crafting, InventoryController inventory)
        {
            panelRoot = root;
            listContainer = container;
            craftingController = crafting;
            inventoryController = inventory;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        public void TogglePanel()
        {
            if (panelRoot == null) return;
            bool next = !panelRoot.activeSelf;
            panelRoot.SetActive(next);
            if (next) Refresh();
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Refresh();
            }
        }

        public void Refresh()
        {
            if (craftingController == null || inventoryController == null || listContainer == null) return;

            for (int i = listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(listContainer.GetChild(i).gameObject);
            }

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var recipes = craftingController.RecipeAssets;

            for (int i = 0; i < recipes.Count; i++)
            {
                var recipe = recipes[i];
                if (recipe == null || recipe.outputItem == null) continue;

                bool canCraft = craftingController.CanCraft(recipe);
                var sb = new StringBuilder();
                sb.Append(recipe.displayName).Append(" (x").Append(recipe.outputQuantity).Append(") — ");
                for (int j = 0; j < recipe.ingredients.Count; j++)
                {
                    var ing = recipe.ingredients[j];
                    if (ing.item == null) continue;
                    int have = inventoryController.Model.GetItemCount(ing.item.itemId);
                    if (j > 0) sb.Append(", ");
                    sb.Append(ing.item.displayName).Append(' ').Append(have).Append('/').Append(ing.quantity);
                }

                CreateRecipeRow(recipe, sb.ToString(), canCraft, font);
            }
        }

        private void CreateRecipeRow(CraftingRecipeSO recipe, string summary, bool canCraft, Font font)
        {
            var row = new GameObject($"Recipe_{recipe.recipeId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(listContainer, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);
            row.GetComponent<Image>().color = new Color(0.15f, 0.18f, 0.22f, 0.92f);

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 4, 4);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            lblGo.transform.SetParent(row.transform, false);
            lblGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var txt = lblGo.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.color = canCraft ? Color.white : new Color(0.65f, 0.65f, 0.65f);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.text = summary;

            var btnGo = new GameObject("BtnCraft", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(row.transform, false);
            var le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 105f;
            le.preferredHeight = 36f;

            btnGo.GetComponent<Image>().color = canCraft ? new Color(0.22f, 0.56f, 0.34f) : new Color(0.32f, 0.32f, 0.32f);
            var btn = btnGo.GetComponent<Button>();
            btn.interactable = canCraft;
            btn.onClick.AddListener(() =>
            {
                craftingController.TryCraft(recipe);
                Refresh();
            });

            var btnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var rt = btnTxtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var btnTxt = btnTxtGo.GetComponent<Text>();
            btnTxt.font = font;
            btnTxt.fontSize = 15;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            btnTxt.text = "Fabricar";
        }
    }
}
