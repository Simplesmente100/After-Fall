using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Survival;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile inventory overlay showing weight capacity, slots, and Use / Drop actions.
    /// </summary>
    public sealed class InventoryUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Transform listContainer;
        [SerializeField] private InventoryController inventoryController;
        [SerializeField] private SurvivalController survivalController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root, Text header, Transform container,
            InventoryController inventory, SurvivalController survival)
        {
            panelRoot = root;
            headerText = header;
            listContainer = container;
            inventoryController = inventory;
            survivalController = survival;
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
            if (inventoryController == null || listContainer == null) return;

            for (int i = listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(listContainer.GetChild(i).gameObject);
            }

            var model = inventoryController.Model;
            if (headerText != null)
            {
                headerText.text = $"INVENTÁRIO  ({model.GetCurrentWeight():0.0} / {model.MaxWeight:0.0} kg  |  {model.Slots.Count}/{model.MaxSlots} slots)";
            }

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (model.Slots.Count == 0)
            {
                CreateInfoRow("Mochila vazia. Explore o mundo e colete recursos.", font);
                return;
            }

            for (int i = 0; i < model.Slots.Count; i++)
            {
                var slot = model.Slots[i];
                if (slot.IsEmpty) continue;

                bool hasData = model.TryGetItemData(slot.ItemId, out var data);
                string label = hasData ? $"{data.DisplayName}  x{slot.Quantity}  ({data.Weight * slot.Quantity:0.0} kg)" : $"{slot.ItemId} x{slot.Quantity}";
                CreateItemRow(slot.ItemId, label, hasData && data.IsConsumable, font);
            }
        }

        private void CreateInfoRow(string text, Font font)
        {
            var row = new GameObject("EmptyRow", typeof(RectTransform), typeof(Text));
            row.transform.SetParent(listContainer, false);
            var rt = row.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 36f);
            var t = row.GetComponent<Text>();
            t.font = font;
            t.fontSize = 16;
            t.color = new Color(0.85f, 0.85f, 0.85f);
            t.alignment = TextAnchor.MiddleLeft;
            t.text = text;
        }

        private void CreateItemRow(string itemId, string label, bool canConsume, Font font)
        {
            var row = new GameObject($"Row_{itemId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(listContainer, false);
            var rt = row.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 44f);

            var bg = row.GetComponent<Image>();
            bg.color = new Color(0.16f, 0.19f, 0.22f, 0.9f);

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 4, 4);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            labelGo.transform.SetParent(row.transform, false);
            var labelText = labelGo.GetComponent<Text>();
            labelText.font = font;
            labelText.fontSize = 16;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.text = label;
            labelGo.GetComponent<LayoutElement>().flexibleWidth = 1f;

            if (canConsume)
            {
                CreateActionButton(row.transform, "Usar", new Color(0.2f, 0.55f, 0.3f), font, () =>
                {
                    inventoryController.TryUseItem(itemId, survivalController);
                    Refresh();
                });
            }

            CreateActionButton(row.transform, "Descartar", new Color(0.6f, 0.22f, 0.22f), font, () =>
            {
                inventoryController.TryDropItem(itemId, 1);
                Refresh();
            });
        }

        private static void CreateActionButton(Transform parent, string caption, Color color, Font font, UnityEngine.Events.UnityAction onClick)
        {
            var btnGo = new GameObject($"Btn_{caption}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);
            var le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 95f;
            le.preferredHeight = 34f;

            btnGo.GetComponent<Image>().color = color;
            var btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(btnGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            var txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = 15;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = caption;
        }
    }
}
