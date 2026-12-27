using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Core;

namespace Afterfall.UI
{
    /// <summary>
    /// Permadeath overlay showing cause of death and survival duration, triggering a new life while preserving world remnants.
    /// </summary>
    public sealed class DeathScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button respawnButton;
        [SerializeField] private GameManager gameManager;

        public void Configure(GameObject root, Text summary, Button respawnBtn, GameManager manager)
        {
            panelRoot = root;
            summaryText = summary;
            respawnButton = respawnBtn;
            gameManager = manager;

            if (respawnButton != null)
            {
                respawnButton.onClick.RemoveAllListeners();
                respawnButton.onClick.AddListener(OnRespawnClicked);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void Start()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (respawnButton != null)
            {
                respawnButton.onClick.RemoveListener(OnRespawnClicked);
                respawnButton.onClick.AddListener(OnRespawnClicked);
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (summaryText != null)
            {
                int mins = Mathf.FloorToInt(evt.SurvivalSeconds / 60f);
                int secs = Mathf.FloorToInt(evt.SurvivalSeconds % 60f);
                summaryText.text = $"VOCÊ MORREU\n\nCausa: {evt.CauseOfDeath}\nTempo sobrevivido: {mins:00}m {secs:00}s\n\n" +
                    "Morte permanente ativa: seus itens foram perdidos, mas os vestígios no mundo foram preservados.";
            }
        }

        private void OnRespawnClicked()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (gameManager != null)
            {
                gameManager.StartNewLifeAfterPermadeath();
            }
        }
    }
}
