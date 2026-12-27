using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Player;

namespace Afterfall.UI
{
    /// <summary>
    /// Binds mobile HUD buttons to gameplay systems at runtime so listeners work reliably in IL2CPP Android builds.
    /// </summary>
    public sealed class MobileHudBinder : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private CraftingUI craftingUI;
        [SerializeField] private GraphicsSettingsUI graphicsSettingsUI;
        [SerializeField] private GameManager gameManager;

        [Header("Action Buttons")]
        [SerializeField] private Button sprintButton;
        [SerializeField] private Button crouchButton;
        [SerializeField] private Button jumpButton;
        [SerializeField] private Button interactButton;

        [Header("Utility Buttons")]
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button craftingButton;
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
            GraphicsSettingsUI gfxUi,
            GameManager manager,
            Button sprintBtn,
            Button crouchBtn,
            Button jumpBtn,
            Button interactBtn,
            Button invBtn,
            Button craftBtn,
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
            graphicsSettingsUI = gfxUi;
            gameManager = manager;
            sprintButton = sprintBtn;
            crouchButton = crouchBtn;
            jumpButton = jumpBtn;
            interactButton = interactBtn;
            inventoryButton = invBtn;
            craftingButton = craftBtn;
            saveButton = saveBtn;
            graphicsButton = gfxBtn;
            cameraToggleButton = camBtn;
            presetLowButton = lowBtn;
            presetMediumButton = medBtn;
            presetHighButton = highBtn;
        }

        private void Awake()
        {
            if (sprintButton != null && inputState != null)
                sprintButton.onClick.AddListener(inputState.ToggleSprint);
            if (crouchButton != null && inputState != null)
                crouchButton.onClick.AddListener(inputState.ToggleCrouch);
            if (jumpButton != null && inputState != null)
                jumpButton.onClick.AddListener(inputState.TriggerJump);
            if (interactButton != null && inputState != null)
                interactButton.onClick.AddListener(inputState.TriggerInteract);

            if (inventoryButton != null && inventoryUI != null)
                inventoryButton.onClick.AddListener(() =>
                {
                    if (craftingUI != null) craftingUI.ClosePanel();
                    inventoryUI.TogglePanel();
                });

            if (craftingButton != null && craftingUI != null)
                craftingButton.onClick.AddListener(() =>
                {
                    if (inventoryUI != null) inventoryUI.ClosePanel();
                    craftingUI.TogglePanel();
                });

            if (saveButton != null && gameManager != null)
                saveButton.onClick.AddListener(() => gameManager.SaveCurrentWorld());

            if (graphicsButton != null && graphicsSettingsUI != null)
                graphicsButton.onClick.AddListener(graphicsSettingsUI.TogglePanel);

            if (cameraToggleButton != null && thirdPersonCamera != null)
                cameraToggleButton.onClick.AddListener(thirdPersonCamera.TogglePerspective);

            if (presetLowButton != null && graphicsSettingsUI != null)
                presetLowButton.onClick.AddListener(graphicsSettingsUI.SetLow);
            if (presetMediumButton != null && graphicsSettingsUI != null)
                presetMediumButton.onClick.AddListener(graphicsSettingsUI.SetMedium);
            if (presetHighButton != null && graphicsSettingsUI != null)
                presetHighButton.onClick.AddListener(graphicsSettingsUI.SetHigh);
        }
    }
}
