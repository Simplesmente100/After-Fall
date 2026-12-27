using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Afterfall.Building;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile modular building overlay: select piece, rotate 45 deg, toggle grid snap, place, or cancel.
    /// Does NOT block player movement or camera orbit so the player can walk and aim the ghost preview.
    /// </summary>
    public sealed class BuildingUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform listContainer;
        [SerializeField] private Text selectedInfoText;
        [SerializeField] private Button rotateButton;
        [SerializeField] private Button snapButton;
        [SerializeField] private Button placeButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private BuildingPlacementController buildingController;
        [SerializeField] private InventoryController inventoryController;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root, Transform container, Text selectedInfo,
            Button rotateBtn, Button snapBtn, Button placeBtn, Button cancelBtn,
            BuildingPlacementController building, InventoryController inventory)
        {
            panelRoot = root;
            listContainer = container;
            selectedInfoText = selectedInfo;
            rotateButton = rotateBtn;
            snapButton = snapBtn;
            placeButton = placeBtn;
            cancelButton = cancelBtn;
            buildingController = building;
            inventoryController = inventory;
        }

        private void Awake()
        {
            if (rotateButton != null) rotateButton.onClick.AddListener(() => buildingController?.RotatePreview(45f));
            if (snapButton != null) snapButton.onClick.AddListener(() =>
            {
                if (buildingController == null) return;
                buildingController.ToggleGridSnap();
                RefreshHeader();
            });
            if (placeButton != null) placeButton.onClick.AddListener(() =>
            {
                if (buildingController != null && buildingController.TryConfirmPlacement())
                {
                    Refresh();
                }
            });
            if (cancelButton != null) cancelButton.onClick.AddListener(ClosePanel);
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
            if (panelRoot.activeSelf)
            {
                ClosePanel();
            }
            else
            {
                panelRoot.SetActive(true);
                buildingController?.EnterBuildMode();
                Refresh();
            }
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            buildingController?.ExitBuildMode();
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            if (IsOpen) Refresh();
        }

        public void Refresh()
        {
            RefreshHeader();
            if (buildingController == null || buildingController.Database == null || listContainer == null) return;

            for (int i = listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(listContainer.GetChild(i).gameObject);
            }

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var pieces = buildingController.Database.pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                if (piece == null) continue;
                bool canAfford = buildingController.CanAfford(piece);
                bool isSelected = buildingController.SelectedPiece == piece;

                var sb = new StringBuilder();
                sb.Append(piece.displayName).Append(" — ");
                for (int j = 0; j < piece.costs.Count; j++)
                {
                    var c = piece.costs[j];
                    if (c.item == null) continue;
                    int have = inventoryController != null ? inventoryController.Model.GetItemCount(c.item.itemId) : 0;
                    if (j > 0) sb.Append(", ");
                    sb.Append(c.item.displayName).Append(' ').Append(have).Append('/').Append(c.quantity);
                }

                CreatePieceRow(piece, sb.ToString(), canAfford, isSelected, font);
            }
        }

        private void RefreshHeader()
        {
            if (selectedInfoText == null || buildingController == null) return;
            string pieceName = buildingController.SelectedPiece != null ? buildingController.SelectedPiece.displayName : "Nenhuma";
            string snapLabel = buildingController.SnapToGrid ? "Encaixe: Grade" : "Encaixe: Livre";
            selectedInfoText.text = $"CONSTRUÇÃO: {pieceName}  |  {snapLabel}";
        }

        private void CreatePieceRow(BuildingPieceDefinitionSO piece, string text, bool canAfford, bool isSelected, Font font)
        {
            var row = new GameObject($"Piece_{piece.pieceId}", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(listContainer, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);
            row.GetComponent<Image>().color = isSelected
                ? new Color(0.22f, 0.48f, 0.32f, 0.95f)
                : (canAfford ? new Color(0.16f, 0.20f, 0.24f, 0.9f) : new Color(0.22f, 0.14f, 0.14f, 0.85f));

            row.GetComponent<Button>().onClick.AddListener(() =>
            {
                buildingController.SelectPiece(piece);
                Refresh();
            });

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(row.transform, false);
            var rt = lblGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 0f);
            rt.offsetMax = new Vector2(-10f, 0f);

            var lbl = lblGo.GetComponent<Text>();
            lbl.font = font;
            lbl.fontSize = 14;
            lbl.color = Color.white;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.text = text;
        }
    }
}
