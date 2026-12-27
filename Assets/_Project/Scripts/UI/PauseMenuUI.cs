using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Core;
using Afterfall.Player;
using Afterfall.Survival;

namespace Afterfall.UI
{
    /// <summary>
    /// In-game Pause Menu accessible from the HUD MENU button.
    /// Pauses survival decay while open and closes cleanly on Permadeath.
    /// </summary>
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button saveNowButton;
        [SerializeField] private Button cosmeticsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;

        [SerializeField] private MobileInputState inputState;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private CosmeticStoreUI cosmeticStoreUI;
        [SerializeField] private GraphicsSettingsUI graphicsSettingsUI;
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private GameManager gameManager;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root,
            Button resumeBtn, Button saveBtn, Button cosmBtn, Button setBtn, Button menuBtn,
            MobileInputState input, SurvivalController survival,
            CosmeticStoreUI cosmUi, GraphicsSettingsUI gfxUi, MainMenuUI mainUi, GameManager manager)
        {
            panelRoot = root;
            resumeButton = resumeBtn;
            saveNowButton = saveBtn;
            cosmeticsButton = cosmBtn;
            settingsButton = setBtn;
            mainMenuButton = menuBtn;
            inputState = input;
            survivalController = survival;
            cosmeticStoreUI = cosmUi;
            graphicsSettingsUI = gfxUi;
            mainMenuUI = mainUi;
            gameManager = manager;
        }

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(ClosePanel);
            if (saveNowButton != null) saveNowButton.onClick.AddListener(() => gameManager?.SaveCurrentWorld());
            if (cosmeticsButton != null) cosmeticsButton.onClick.AddListener(() =>
            {
                ClosePanel();
                cosmeticStoreUI?.TogglePanel();
                inputState?.SetModalBlocked(true);
            });
            if (settingsButton != null) settingsButton.onClick.AddListener(() =>
            {
                ClosePanel();
                graphicsSettingsUI?.TogglePanel();
                inputState?.SetModalBlocked(true);
            });
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() =>
            {
                gameManager?.SaveCurrentWorld();
                ClosePanel();
                mainMenuUI?.ShowMenu();
            });
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        public void TogglePanel()
        {
            if (panelRoot == null) return;
            if (panelRoot.activeSelf) ClosePanel();
            else OpenPanel();
        }

        public void OpenPanel()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (survivalController != null) survivalController.IsPaused = true;
            if (inputState != null) inputState.SetModalBlocked(true);
            EventBus.Publish(new GamePauseStateChangedEvent(true, isMainMenu: false));
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (survivalController != null) survivalController.IsPaused = false;
            if (inputState != null) inputState.SetModalBlocked(false);
            EventBus.Publish(new GamePauseStateChangedEvent(false, isMainMenu: false));
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (IsOpen) ClosePanel();
        }
    }
}
