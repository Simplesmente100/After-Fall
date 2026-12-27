using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
using Afterfall.Electricity;
using Afterfall.Inventory;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile technology progression modal displaying Tier 1-4 unlocks and material costs.
    /// </summary>
    public sealed class TechTreeUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform listContainer;
        [SerializeField] private TechTreeController techController;
        [SerializeField] private InventoryController inventoryController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(GameObject root, Transform container, TechTreeController tech, InventoryController inventory)
        {
            panelRoot = root;
            listContainer = container;
            techController = tech;
            inventoryController = inventory;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<TechUnlockedEvent>(OnTechUnlocked);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<TechUnlockedEvent>(OnTechUnlocked);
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

        private void OnInventoryChanged(InventoryChangedEvent evt) { if (IsOpen) Refresh(); }
        private void OnTechUnlocked(TechUnlockedEvent evt) { if (IsOpen) Refresh(); }

        public void Refresh()
        {
            if (techController == null || listContainer == null) return;

            for (int i = listContainer.childCount - 1; i >= 0; i--)
                Destroy(listContainer.GetChild(i).gameObject);

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var nodes = techController.Model.Nodes;

            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                bool unlocked = techController.IsUnlocked(node.TechId);
                bool canUnlock = techController.CanUnlock(node.TechId);

                var sb = new StringBuilder();
                sb.Append("[Nível ").Append((int)node.Tier).Append("] ").Append(node.DisplayName);
                if (unlocked)
                {
                    sb.Append(" — DESBLOQUEADO");
                }
                else if (node.Costs != null && node.Costs.Count > 0)
                {
                    sb.Append(" — ");
                    for (int j = 0; j < node.Costs.Count; j++)
                    {
                        var c = node.Costs[j];
                        int have = inventoryController != null ? inventoryController.Model.GetItemCount(c.ItemId) : 0;
                        if (j > 0) sb.Append(", ");
                        sb.Append(c.ItemId).Append(' ').Append(have).Append('/').Append(c.Quantity);
                    }
                }

                CreateTechRow(node.TechId, sb.ToString(), unlocked, canUnlock, font);
            }
        }

        private void CreateTechRow(string techId, string label, bool unlocked, bool canUnlock, Font font)
        {
            var row = new GameObject($"Tech_{techId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(listContainer, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);
            row.GetComponent<Image>().color = unlocked ? new Color(0.14f, 0.30f, 0.20f, 0.92f) : new Color(0.15f, 0.18f, 0.22f, 0.92f);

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
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.text = label;

            if (!unlocked)
            {
                var btnGo = new GameObject("BtnUnlock", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(row.transform, false);
                var le = btnGo.GetComponent<LayoutElement>();
                le.preferredWidth = 125f;
                le.preferredHeight = 36f;
                btnGo.GetComponent<Image>().color = canUnlock ? new Color(0.22f, 0.56f, 0.34f) : new Color(0.32f, 0.32f, 0.32f);
                var btn = btnGo.GetComponent<Button>();
                btn.interactable = canUnlock;
                btn.onClick.AddListener(() => { techController.TryUnlock(techId); Refresh(); });

                var btGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btGo.transform.SetParent(btnGo.transform, false);
                var rt = btGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var bt = btGo.GetComponent<Text>();
                bt.font = font; bt.fontSize = 14; bt.color = Color.white; bt.alignment = TextAnchor.MiddleCenter; bt.text = "Desbloquear";
            }
        }
    }
}
