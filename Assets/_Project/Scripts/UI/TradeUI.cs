using UnityEngine;
using UnityEngine.UI;
using Afterfall.AI;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile NPC barter panel opened via TradeRequestedEvent with reputation-adjusted pricing.
    /// </summary>
    public sealed class TradeUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Transform listContainer;
        [SerializeField] private Button closeButton;
        [SerializeField] private CommunityManager communityManager;
        [SerializeField] private InventoryController inventoryController;
        [SerializeField] private MobileInputState inputState;

        private string _activeFactionId = "traders_guild";
        private string _activeNpcName = "Mercador";

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root, Text header, Transform container, Button closeBtn,
            CommunityManager community, InventoryController inventory, MobileInputState input)
        {
            panelRoot = root;
            headerText = header;
            listContainer = container;
            closeButton = closeBtn;
            communityManager = community;
            inventoryController = inventory;
            inputState = input;
        }

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TradeRequestedEvent>(OnTradeRequested);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TradeRequestedEvent>(OnTradeRequested);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnTradeRequested(TradeRequestedEvent evt)
        {
            _activeFactionId = evt.FactionId;
            _activeNpcName = evt.NpcName;
            if (panelRoot != null) panelRoot.SetActive(true);
            if (inputState != null) inputState.SetModalBlocked(true);
            Refresh();
        }

        private void OnInventoryChanged(InventoryChangedEvent evt) { if (IsOpen) Refresh(); }
        private void OnPlayerDied(PlayerDiedEvent evt) { if (IsOpen) ClosePanel(); }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (inputState != null) inputState.SetModalBlocked(false);
        }

        public void Refresh()
        {
            if (communityManager == null || inventoryController == null || listContainer == null) return;

            var stance = communityManager.Model.GetStance(_activeFactionId);
            int rep = communityManager.Model.GetReputation(_activeFactionId);
            if (headerText != null)
            {
                headerText.text = $"COMÉRCIO: {_activeNpcName}  |  Reputação: {rep} ({SurvivorNpcAI.FormatStancePtBr(stance)})";
            }

            for (int i = listContainer.childCount - 1; i >= 0; i--)
                Destroy(listContainer.GetChild(i).gameObject);

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var offers = communityManager.DefaultOffers;

            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                int adjustedGive = communityManager.Model.GetAdjustedGiveQuantity(offer.GiveQuantity, stance);
                int have = inventoryController.Model.GetItemCount(offer.GiveItemId);
                bool canAfford = have >= adjustedGive && stance != FactionStance.Hostile;
                string label = $"Entregar {adjustedGive}x {offer.GiveItemId} (tem {have})  ->  Receber {offer.ReceiveQuantity}x {offer.ReceiveItemId}";
                CreateOfferRow(offer, label, canAfford, font);
            }
        }

        private void CreateOfferRow(TradeOfferData offer, string label, bool canAfford, Font font)
        {
            var row = new GameObject($"Offer_{offer.OfferId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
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
            txt.font = font; txt.fontSize = 15; txt.color = Color.white; txt.alignment = TextAnchor.MiddleLeft; txt.text = label;

            var btnGo = new GameObject("BtnTrade", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(row.transform, false);
            var le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 105f; le.preferredHeight = 36f;
            btnGo.GetComponent<Image>().color = canAfford ? new Color(0.22f, 0.56f, 0.34f) : new Color(0.32f, 0.32f, 0.32f);
            var btn = btnGo.GetComponent<Button>();
            btn.interactable = canAfford;
            btn.onClick.AddListener(() => { communityManager.TryTrade(_activeFactionId, offer, inventoryController); Refresh(); });

            var btGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btGo.transform.SetParent(btnGo.transform, false);
            var rt = btGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bt = btGo.GetComponent<Text>();
            bt.font = font; bt.fontSize = 15; bt.color = Color.white; bt.alignment = TextAnchor.MiddleCenter; bt.text = "Trocar";
        }
    }
}
