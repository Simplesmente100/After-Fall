using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Core;
using Afterfall.Player;
using Afterfall.Survival;

namespace Afterfall.UI
{
    /// <summary>
    /// Full-screen post-apocalyptic Main Menu shown at boot.
    /// Cleanly pauses survival decay and blocks gameplay input while open.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newSoloButton;
        [SerializeField] private Button multiplayerButton;
        [SerializeField] private Button cosmeticsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [SerializeField] private MobileInputState inputState;
        [SerializeField] private SurvivalController survivalController;
        [SerializeField] private MultiplayerUI multiplayerUI;
        [SerializeField] private CosmeticStoreUI cosmeticStoreUI;
        [SerializeField] private GraphicsSettingsUI graphicsSettingsUI;
        [SerializeField] private GameManager gameManager;

        public bool IsOpen => menuRoot != null && menuRoot.activeSelf;

        public void Configure(
            GameObject root,
            Button contBtn, Button soloBtn, Button multiBtn, Button cosmBtn, Button setBtn, Button exitBtn,
            MobileInputState input, SurvivalController survival,
            MultiplayerUI mpUi, CosmeticStoreUI cosmUi, GraphicsSettingsUI gfxUi, GameManager manager)
        {
            menuRoot = root;
            continueButton = contBtn;
            newSoloButton = soloBtn;
            multiplayerButton = multiBtn;
            cosmeticsButton = cosmBtn;
            settingsButton = setBtn;
            quitButton = exitBtn;
            inputState = input;
            survivalController = survival;
            multiplayerUI = mpUi;
            cosmeticStoreUI = cosmUi;
            graphicsSettingsUI = gfxUi;
            gameManager = manager;
        }

        private void Awake()
        {
            if (continueButton != null) continueButton.onClick.AddListener(EnterWorld);
            if (newSoloButton != null) newSoloButton.onClick.AddListener(OnNewGameClicked);
            if (multiplayerButton != null) multiplayerButton.onClick.AddListener(() =>
            {
                EnterWorld();
                multiplayerUI?.TogglePanel();
                inputState?.SetModalBlocked(true);
            });
            if (cosmeticsButton != null) cosmeticsButton.onClick.AddListener(() =>
            {
                EnterWorld();
                cosmeticStoreUI?.TogglePanel();
                inputState?.SetModalBlocked(true);
            });
            if (settingsButton != null) settingsButton.onClick.AddListener(() =>
            {
                EnterWorld();
                graphicsSettingsUI?.TogglePanel();
                inputState?.SetModalBlocked(true);
            });
            if (quitButton != null) quitButton.onClick.AddListener(QuitApplication);
        }

        private bool _confirmingNewGame;

        private void Start()
        {
            if (GameManager.ConsumeSkipMainMenu()) EnterWorld();
            else ShowMenu();
        }

        // Two taps are required when a save exists, so a world is not replaced by accident.
        private void OnNewGameClicked()
        {
            if (gameManager == null) return;
            if (gameManager.HasExistingSave() && !_confirmingNewGame)
            {
                _confirmingNewGame = true;
                SetNewGameLabel("APAGAR MUNDO? TOQUE DE NOVO");
                return;
            }
            gameManager.StartNewGame();
        }

        private void SetNewGameLabel(string text)
        {
            var label = newSoloButton != null ? newSoloButton.GetComponentInChildren<Text>() : null;
            if (label != null) label.text = text;
        }

        public void ShowMenu()
        {
            if (menuRoot != null) menuRoot.SetActive(true);
            _confirmingNewGame = false;
            SetNewGameLabel("NOVO JOGO — SOLO");
            if (continueButton != null && gameManager != null)
                continueButton.interactable = gameManager.HasExistingSave();
            if (survivalController != null) survivalController.IsPaused = true;
            if (inputState != null) inputState.SetModalBlocked(true);
            EventBus.Publish(new GamePauseStateChangedEvent(true, isMainMenu: true));
        }

        public void EnterWorld()
        {
            if (menuRoot != null) menuRoot.SetActive(false);
            if (survivalController != null) survivalController.IsPaused = false;
            if (inputState != null) inputState.SetModalBlocked(false);
            EventBus.Publish(new GamePauseStateChangedEvent(false, isMainMenu: false));
        }

        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
