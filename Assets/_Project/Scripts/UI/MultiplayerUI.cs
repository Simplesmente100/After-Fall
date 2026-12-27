using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Afterfall.Bootstrap;
using Afterfall.Core;
using Afterfall.Multiplayer;

namespace Afterfall.UI
{
    /// <summary>
    /// Mobile Multiplayer & Mode Selector overlay: Solo / Competitivo (PvP 20p) / Cooperativo (PvE 20p),
    /// Server Browser, Alliance management, and optional Solo Cloud Backup.
    /// </summary>
    public sealed class MultiplayerUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text statusText;
        [SerializeField] private Transform serverListContainer;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button competitiveButton;
        [SerializeField] private Button cooperativeButton;
        [SerializeField] private Button refreshServersButton;
        [SerializeField] private Button allianceButton;
        [SerializeField] private Button cloudBackupButton;
        [SerializeField] private MultiplayerSessionController sessionController;
        [SerializeField] private GameManager gameManager;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        public void Configure(
            GameObject root, Text status, Transform serverList,
            Button soloBtn, Button compBtn, Button coopBtn,
            Button refreshBtn, Button allianceBtn, Button backupBtn,
            MultiplayerSessionController session, GameManager manager)
        {
            panelRoot = root;
            statusText = status;
            serverListContainer = serverList;
            soloButton = soloBtn;
            competitiveButton = compBtn;
            cooperativeButton = coopBtn;
            refreshServersButton = refreshBtn;
            allianceButton = allianceBtn;
            cloudBackupButton = backupBtn;
            sessionController = session;
            gameManager = manager;
        }

        private void Awake()
        {
            if (soloButton != null) soloButton.onClick.AddListener(() => sessionController?.SwitchMode(GameMode.SoloLastSurvivor));
            if (competitiveButton != null) competitiveButton.onClick.AddListener(() => sessionController?.SwitchMode(GameMode.CompetitiveLawOfSurvival));
            if (cooperativeButton != null) cooperativeButton.onClick.AddListener(() => sessionController?.SwitchMode(GameMode.CooperativeNewHope));
            if (refreshServersButton != null) refreshServersButton.onClick.AddListener(RefreshServers);
            if (allianceButton != null) allianceButton.onClick.AddListener(ToggleAlliance);
            if (cloudBackupButton != null) cloudBackupButton.onClick.AddListener(() => gameManager?.TriggerSoloCloudBackup());
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MultiplayerConnectionChangedEvent>(OnConnectionChanged);
            EventBus.Subscribe<AllianceUpdatedEvent>(OnAllianceUpdated);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MultiplayerConnectionChangedEvent>(OnConnectionChanged);
            EventBus.Unsubscribe<AllianceUpdatedEvent>(OnAllianceUpdated);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        public void TogglePanel()
        {
            if (panelRoot == null) return;
            bool next = !panelRoot.activeSelf;
            panelRoot.SetActive(next);
            if (next)
            {
                RefreshHeader();
                RefreshServers();
            }
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnConnectionChanged(MultiplayerConnectionChangedEvent evt) => RefreshHeader();
        private void OnAllianceUpdated(AllianceUpdatedEvent evt) => RefreshHeader();
        private void OnPlayerDied(PlayerDiedEvent evt) { if (IsOpen) ClosePanel(); }

        private void ToggleAlliance()
        {
            if (sessionController == null) return;
            if (string.IsNullOrEmpty(sessionController.AllianceId))
                sessionController.SetAlliance("alliance_nova", "Aliança Nova Esperança");
            else
                sessionController.SetAlliance(string.Empty, string.Empty);
        }

        private void RefreshHeader()
        {
            if (statusText == null || sessionController == null) return;
            string modeStatus = MultiplayerSessionController.FormatModeStatus(sessionController.ActiveMode, sessionController.ConnectionState);
            string ally = string.IsNullOrEmpty(sessionController.AllianceId) ? "Sem Aliança" : $"Aliança: {sessionController.AllianceId}";
            statusText.text = $"{modeStatus}  |  Jogadores próximos: {sessionController.RemotePlayerCount}  |  {ally}";
        }

        public void RefreshServers()
        {
            if (sessionController == null || serverListContainer == null) return;

            for (int i = serverListContainer.childCount - 1; i >= 0; i--)
                Destroy(serverListContainer.GetChild(i).gameObject);

            Font font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sessionController.FetchServers(servers =>
            {
                if (serverListContainer == null) return;
                if (servers == null || servers.Count == 0)
                {
                    CreateRow($"Nenhum servidor online em {sessionController.BackendUrl} (inicie Backend/docker-compose.yml).", null, font);
                    return;
                }

                for (int i = 0; i < servers.Count; i++)
                {
                    var s = servers[i];
                    string label = $"{s.Name} [{s.Region}] — {s.CurrentPlayers}/{s.MaxPlayers} jogadores ({s.TickRateHz}Hz)";
                    CreateRow(label, s, font);
                }
            });
        }

        private void CreateRow(string label, ServerInfoDto server, Font font)
        {
            var row = new GameObject("ServerRow", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(serverListContainer, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 42f);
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
            txt.font = font; txt.fontSize = 14; txt.color = Color.white; txt.alignment = TextAnchor.MiddleLeft; txt.text = label;

            if (server != null)
            {
                var btnGo = new GameObject("BtnJoin", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGo.transform.SetParent(row.transform, false);
                var le = btnGo.GetComponent<LayoutElement>();
                le.preferredWidth = 96f; le.preferredHeight = 32f;
                btnGo.GetComponent<Image>().color = new Color(0.22f, 0.56f, 0.34f);
                btnGo.GetComponent<Button>().onClick.AddListener(() => sessionController.SwitchMode(server.Mode, server.HostUrl));

                var btGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btGo.transform.SetParent(btnGo.transform, false);
                var rt = btGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                var bt = btGo.GetComponent<Text>();
                bt.font = font; bt.fontSize = 14; bt.color = Color.white; bt.alignment = TextAnchor.MiddleCenter; bt.text = "Entrar";
            }
        }
    }
}
