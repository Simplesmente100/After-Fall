using UnityEngine;
using UnityEngine.UI;
using Afterfall.Core;
using Afterfall.Economy;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile Cosmetic Locker & Store overlay (100% non-pay-to-win, zero gameplay stat bonuses).
    /// </summary>
    public sealed class CosmeticStoreUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerStatusText;
        [SerializeField] private Transform listContainer;
        [SerializeField] private CosmeticCatalogService catalogService;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(GameObject root, Text headerText, Transform container, CosmeticCatalogService service)
        {
            panelRoot = root;
            headerStatusText = headerText;
            listContainer = container;
            catalogService = service;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<CosmeticEquippedEvent>(OnCosmeticEquipped);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<CosmeticEquippedEvent>(OnCosmeticEquipped);
        }

        public void TogglePanel()
        {
            if (panelRoot == null) return;
            bool next = !panelRoot.activeSelf;
            panelRoot.SetActive(next);
            if (next) RebuildList();
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnPlayerDied(PlayerDiedEvent evt) { if (IsOpen) ClosePanel(); }
        private void OnCosmeticEquipped(CosmeticEquippedEvent evt) { if (IsOpen) RebuildList(); }

        private void RebuildList()
        {
            if (catalogService == null || listContainer == null) return;
            var model = catalogService.Model;
            if (headerStatusText != null)
                headerStatusText.text = $"Tokens Cosméticos: {model.CosmeticTokens}  |  100% Visual (Zero Pay-to-Win)";

            for (int i = listContainer.childCount - 1; i >= 0; i--)
                Destroy(listContainer.GetChild(i).gameObject);

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var item in model.GetCatalog())
            {
                bool owned = model.IsOwned(item.Id);
                bool equipped = item.Id == model.EquippedOutfitId || item.Id == model.EquippedAccentId;

                var row = new GameObject($"Cosm_{item.Id}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(listContainer, false);
                row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
                row.GetComponent<Image>().color = equipped
                    ? new Color(0.18f, 0.34f, 0.24f, 0.94f)
                    : new Color(0.14f, 0.16f, 0.20f, 0.92f);

                var layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(10, 10, 4, 4);
                layout.spacing = 8;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;

                var swatch = new GameObject("Swatch", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                swatch.transform.SetParent(row.transform, false);
                var sle = swatch.GetComponent<LayoutElement>();
                sle.preferredWidth = 28f; sle.preferredHeight = 28f;
                swatch.GetComponent<Image>().color = new Color(item.ColorR, item.ColorG, item.ColorB);

                var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
                lblGo.transform.SetParent(row.transform, false);
                lblGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
                var txt = lblGo.GetComponent<Text>();
                txt.font = font; txt.fontSize = 14; txt.color = Color.white; txt.alignment = TextAnchor.MiddleLeft;
                txt.text = $"{item.DisplayNamePtBr}  ({(owned ? "Desbloqueado" : item.TokenCost + " Tokens")})";

                var btnGo = new GameObject("BtnAction", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(row.transform, false);
                var ble = btnGo.GetComponent<LayoutElement>();
                ble.preferredWidth = 110f; ble.preferredHeight = 32f;
                btnGo.GetComponent<Image>().color = equipped
                    ? new Color(0.32f, 0.36f, 0.32f)
                    : (owned ? new Color(0.22f, 0.50f, 0.32f) : new Color(0.55f, 0.38f, 0.16f));

                string capturedId = item.Id;
                var btn = btnGo.GetComponent<Button>();
                btn.interactable = !equipped;
                btn.onClick.AddListener(() =>
                {
                    catalogService.PurchaseAndEquip(capturedId, out _);
                    RebuildList();
                });

                var btGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btGo.transform.SetParent(btnGo.transform, false);
                var rt = btGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var bt = btGo.GetComponent<Text>();
                bt.font = font; bt.fontSize = 13; bt.color = Color.white; bt.alignment = TextAnchor.MiddleCenter;
                bt.text = equipped ? "Equipado" : (owned ? "Equipar" : "Desbloquear");
            }
        }
    }
}
