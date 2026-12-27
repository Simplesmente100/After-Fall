using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Binds mobile HUD buttons at runtime and coordinates modal overlays with MobileInputState.
    /// </summary>
    public sealed class MobileHudBinder : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private CraftingUI craftingUI;
        [SerializeField] private BuildingUI buildingUI;
        [SerializeField] private GraphicsSettingsUI graphicsSettingsUI;
        [SerializeField] private GameManager gameManager;

        [Header("Action Buttons")]
        [SerializeField] private Button sprintButton;
        [SerializeField] private Button crouchButton;
        [SerializeField] private Button jumpButton;
        [SerializeField] private Button interactButton;
        [SerializeField] private Button attackButton;

        [Header("Utility Buttons")]
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button craftingButton;
        [SerializeField] private Button buildButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button graphicsButton;
        [SerializeField] private Button cameraToggleButton;

        [Header("Graphics Preset Buttons")]
        [SerializeField] private Button presetLowButton;
        [SerializeField] private Button presetMediumButton;
        [SerializeField] private Button presetHighButton;

        public void Configure(
            MobileInputState input,
            ThirdPersonCamera cam,
            InventoryUI invUi,
            CraftingUI craftUi,
            BuildingUI buildUi,
            GraphicsSettingsUI gfxUi,
            GameManager manager,
            Button sprintBtn,
            Button crouchBtn,
            Button jumpBtn,
            Button interactBtn,
            Button attackBtn,
            Button invBtn,
            Button craftBtn,
            Button buildBtn,
            Button saveBtn,
            Button gfxBtn,
            Button camBtn,
            Button lowBtn,
            Button medBtn,
            Button highBtn)
        {
            inputState = input;
            thirdPersonCamera = cam;
            inventoryUI = invUi;
            craftingUI = craftUi;
            buildingUI = buildUi;
            graphicsSettingsUI = gfxUi;
            gameManager = manager;
            sprintButton = sprintBtn;
            crouchButton = crouchBtn;
            jumpButton = jumpBtn;
            interactButton = interactBtn;
            attackButton = attackBtn;
            inventoryButton = invBtn;
            craftingButton = craftBtn;
            buildButton = buildBtn;
            saveButton = saveBtn;
            graphicsButton = gfxBtn;
            cameraToggleButton = camBtn;
            presetLowButton = lowBtn;
            presetMediumButton = medBtn;
            presetHighButton = highBtn;
        }

        private void Awake()
        {
            if (sprintButton != null && inputState != null) sprintButton.onClick.AddListener(inputState.ToggleSprint);
            if (crouchButton != null && inputState != null) crouchButton.onClick.AddListener(inputState.ToggleCrouch);
            if (jumpButton != null && inputState != null) jumpButton.onClick.AddListener(inputState.TriggerJump);
            if (interactButton != null && inputState != null) interactButton.onClick.AddListener(inputState.TriggerInteract);
            if (attackButton != null && inputState != null) attackButton.onClick.AddListener(inputState.TriggerAttack);

            if (inventoryButton != null && inventoryUI != null)
                inventoryButton.onClick.AddListener(() =>
                {
                    if (craftingUI != null) craftingUI.ClosePanel();
                    if (buildingUI != null) buildingUI.ClosePanel();
                    if (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen) graphicsSettingsUI.TogglePanel();
                    inventoryUI.TogglePanel();
                    SyncModalState();
                });

            if (craftingButton != null && craftingUI != null)
                craftingButton.onClick.AddListener(() =>
                {
                    if (inventoryUI != null) inventoryUI.ClosePanel();
                    if (buildingUI != null) buildingUI.ClosePanel();
                    if (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen) graphicsSettingsUI.TogglePanel();
                    craftingUI.TogglePanel();
                    SyncModalState();
                });

            if (buildButton != null && buildingUI != null)
                buildButton.onClick.AddListener(() =>
                {
                    if (inventoryUI != null) inventoryUI.ClosePanel();
                    if (craftingUI != null) craftingUI.ClosePanel();
                    if (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen) graphicsSettingsUI.TogglePanel();
                    buildingUI.TogglePanel();
                    SyncModalState();
                });

            if (saveButton != null && gameManager != null)
                saveButton.onClick.AddListener(() => gameManager.SaveCurrentWorld());

            if (graphicsButton != null && graphicsSettingsUI != null)
                graphicsButton.onClick.AddListener(() =>
                {
                    if (inventoryUI != null) inventoryUI.ClosePanel();
                    if (craftingUI != null) craftingUI.ClosePanel();
                    graphicsSettingsUI.TogglePanel();
                    SyncModalState();
                });

            if (cameraToggleButton != null && thirdPersonCamera != null)
                cameraToggleButton.onClick.AddListener(thirdPersonCamera.TogglePerspective);

            if (presetLowButton != null && graphicsSettingsUI != null) presetLowButton.onClick.AddListener(graphicsSettingsUI.SetLow);
            if (presetMediumButton != null && graphicsSettingsUI != null) presetMediumButton.onClick.AddListener(graphicsSettingsUI.SetMedium);
            if (presetHighButton != null && graphicsSettingsUI != null) presetHighButton.onClick.AddListener(graphicsSettingsUI.SetHigh);
        }

        private void SyncModalState()
        {
            if (inputState == null) return;
            bool modalOpen =
                (inventoryUI != null && inventoryUI.IsOpen) ||
                (craftingUI != null && craftingUI.IsOpen) ||
                (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen);
            inputState.SetModalBlocked(modalOpen);
        }
    }
}
