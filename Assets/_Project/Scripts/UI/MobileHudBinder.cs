using UnityEngine;
using UnityEngine.UI;
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Afterfall.Bootstrap;
using Afterfall.Core;
using Afterfall.Multiplayer;
using Afterfall.Survival;
using Afterfall.Player;
using Afterfall.Vehicles;

namespace Afterfall.UI
{
    /// <summary>
    /// Binds mobile HUD buttons at runtime and coordinates modal overlays (Inventory, Crafting, Tech, Trade, Settings) with MobileInputState.
    /// </summary>
    public sealed class MobileHudBinder : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private MobileInputState inputState;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private CraftingUI craftingUI;
        [SerializeField] private BuildingUI buildingUI;
        [SerializeField] private TechTreeUI techTreeUI;
        [SerializeField] private TradeUI tradeUI;
        [SerializeField] private MultiplayerUI multiplayerUI;
        [SerializeField] private CosmeticStoreUI cosmeticStoreUI;
        [SerializeField] private PauseMenuUI pauseMenuUI;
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
        [SerializeField] private Button techButton;
        [SerializeField] private Button multiplayerButton;
        [SerializeField] private Button menuButton;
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
            TechTreeUI techUi,
            TradeUI tradeUi,
            MultiplayerUI multiUi,
            CosmeticStoreUI cosmUi,
            PauseMenuUI pauseUi,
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
            Button techBtn,
            Button multiBtn,
            Button menuBtn,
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
            techTreeUI = techUi;
            tradeUI = tradeUi;
            multiplayerUI = multiUi;
            cosmeticStoreUI = cosmUi;
            pauseMenuUI = pauseUi;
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
            techButton = techBtn;
            multiplayerButton = multiBtn;
            menuButton = menuBtn;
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
                inventoryButton.onClick.AddListener(() => { CloseOtherPanels(exceptInventory: true); inventoryUI.TogglePanel(); SyncModalState(); });

            if (craftingButton != null && craftingUI != null)
                craftingButton.onClick.AddListener(() => { CloseOtherPanels(exceptCrafting: true); craftingUI.TogglePanel(); SyncModalState(); });

            if (buildButton != null && buildingUI != null)
                buildButton.onClick.AddListener(() =>
                {
                    if (DrivableVehicle.ActiveDrivenVehicle != null) return;
                    CloseOtherPanels(exceptBuilding: true);
                    buildingUI.TogglePanel();
                    SyncModalState();
                });

            if (techButton != null && techTreeUI != null)
                techButton.onClick.AddListener(() => { CloseOtherPanels(exceptTech: true); techTreeUI.TogglePanel(); SyncModalState(); });

            if (multiplayerButton != null && multiplayerUI != null)
                multiplayerButton.onClick.AddListener(() => { CloseOtherPanels(exceptMultiplayer: true); multiplayerUI.TogglePanel(); SyncModalState(); });

            if (menuButton != null && pauseMenuUI != null)
                menuButton.onClick.AddListener(() => { CloseOtherPanels(exceptPause: true); pauseMenuUI.TogglePanel(); SyncModalState(); });

            if (saveButton != null && gameManager != null)
                saveButton.onClick.AddListener(() => gameManager.SaveCurrentWorld());

            if (graphicsButton != null && graphicsSettingsUI != null)
                graphicsButton.onClick.AddListener(() => { CloseOtherPanels(exceptGraphics: true); graphicsSettingsUI.TogglePanel(); SyncModalState(); });

            if (cameraToggleButton != null && thirdPersonCamera != null)
                cameraToggleButton.onClick.AddListener(thirdPersonCamera.TogglePerspective);

            if (presetLowButton != null && graphicsSettingsUI != null) presetLowButton.onClick.AddListener(graphicsSettingsUI.SetLow);
            if (presetMediumButton != null && graphicsSettingsUI != null) presetMediumButton.onClick.AddListener(graphicsSettingsUI.SetMedium);
            if (presetHighButton != null && graphicsSettingsUI != null) presetHighButton.onClick.AddListener(graphicsSettingsUI.SetHigh);
        }

        private MainMenuUI _mainMenu;

        private void Start()
        {
            _mainMenu = FindFirstObjectByType<MainMenuUI>();
        }

        // Single place that decides, every frame, whether input is blocked and whether the world is paused.
        private void Update()
        {
            if (BackPressed()) HandleBack();

            bool menuOpen =
                (_mainMenu != null && _mainMenu.IsOpen) ||
                (pauseMenuUI != null && pauseMenuUI.IsOpen) ||
                (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen) ||
                (cosmeticStoreUI != null && cosmeticStoreUI.IsOpen) ||
                (multiplayerUI != null && multiplayerUI.IsOpen);

            // An online world keeps running while a menu is open.
            bool solo = !ServiceLocator.TryGet<MultiplayerSessionController>(out var session) ||
                        session.ActiveMode == GameMode.SoloLastSurvivor;
            bool pauseWorld = menuOpen && solo;

            Time.timeScale = pauseWorld ? 0f : 1f;
            bool isDead = false;
            if (ServiceLocator.TryGet<SurvivalController>(out var survival))
            {
                survival.IsPaused = pauseWorld;
                isDead = survival.Model.IsDead;
            }

            if (inputState != null)
            {
                bool blocked = menuOpen || isDead ||
                    (inventoryUI != null && inventoryUI.IsOpen) ||
                    (craftingUI != null && craftingUI.IsOpen) ||
                    (techTreeUI != null && techTreeUI.IsOpen) ||
                    (tradeUI != null && tradeUI.IsOpen);
                if (blocked != inputState.IsModalBlocked) inputState.SetModalBlocked(blocked);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        // Android's back button is reported as Escape.
        private static bool BackPressed()
        {
#if AFTERFALL_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private void HandleBack()
        {
            if (_mainMenu != null && _mainMenu.IsOpen) return;
            if (ServiceLocator.TryGet<SurvivalController>(out var survival) && survival.Model.IsDead) return;

            bool anyOpen =
                (inventoryUI != null && inventoryUI.IsOpen) ||
                (craftingUI != null && craftingUI.IsOpen) ||
                (buildingUI != null && buildingUI.IsOpen) ||
                (techTreeUI != null && techTreeUI.IsOpen) ||
                (tradeUI != null && tradeUI.IsOpen) ||
                (multiplayerUI != null && multiplayerUI.IsOpen) ||
                (cosmeticStoreUI != null && cosmeticStoreUI.IsOpen) ||
                (pauseMenuUI != null && pauseMenuUI.IsOpen) ||
                (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen);

            if (anyOpen) CloseOtherPanels();
            else if (pauseMenuUI != null) pauseMenuUI.TogglePanel();
        }

        private void CloseOtherPanels(
            bool exceptInventory = false,
            bool exceptCrafting = false,
            bool exceptBuilding = false,
            bool exceptTech = false,
            bool exceptMultiplayer = false,
            bool exceptPause = false,
            bool exceptGraphics = false)
        {
            if (!exceptInventory && inventoryUI != null) inventoryUI.ClosePanel();
            if (!exceptCrafting && craftingUI != null) craftingUI.ClosePanel();
            if (!exceptBuilding && buildingUI != null) buildingUI.ClosePanel();
            if (!exceptTech && techTreeUI != null) techTreeUI.ClosePanel();
            if (!exceptMultiplayer && multiplayerUI != null) multiplayerUI.ClosePanel();
            if (cosmeticStoreUI != null && cosmeticStoreUI.IsOpen) cosmeticStoreUI.ClosePanel();
            if (!exceptPause && pauseMenuUI != null && pauseMenuUI.IsOpen) pauseMenuUI.ClosePanel();
            if (tradeUI != null && tradeUI.IsOpen) tradeUI.ClosePanel();
            if (!exceptGraphics && graphicsSettingsUI != null && graphicsSettingsUI.IsOpen) graphicsSettingsUI.TogglePanel();
        }

        private void SyncModalState()
        {
            if (inputState == null) return;
            bool modalOpen =
                (inventoryUI != null && inventoryUI.IsOpen) ||
                (craftingUI != null && craftingUI.IsOpen) ||
                (techTreeUI != null && techTreeUI.IsOpen) ||
                (tradeUI != null && tradeUI.IsOpen) ||
                (multiplayerUI != null && multiplayerUI.IsOpen) ||
                (cosmeticStoreUI != null && cosmeticStoreUI.IsOpen) ||
                (pauseMenuUI != null && pauseMenuUI.IsOpen) ||
                (graphicsSettingsUI != null && graphicsSettingsUI.IsOpen);
            inputState.SetModalBlocked(modalOpen);
        }
    }
}
