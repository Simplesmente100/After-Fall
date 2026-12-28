using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Survival;
using Afterfall.Vehicles;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Orchestrates active multiplayer mode (Solo / Competitive / Cooperative), 20 Hz snapshot sync,
    /// remote player avatar pooling, alliance membership, and Solo cloud backups.
    /// </summary>
    public sealed class MultiplayerSessionController : MonoBehaviour
    {
        [SerializeField] private string defaultBackendUrl = "http://127.0.0.1:8080";
        [SerializeField] private Transform localPlayerTransform;
        [SerializeField] private SurvivalController localSurvival;

        private IMultiplayerService _activeService;
        private readonly Dictionary<string, RemotePlayerAvatar> _remoteAvatars = new Dictionary<string, RemotePlayerAvatar>();
        private Material _remoteAvatarMat;
        private float _syncTimer;
        private float _appliedSelfDamage;
        private ConnectionState _lastPublishedState = ConnectionState.OfflineSolo;

        public string BackendUrl => defaultBackendUrl;
        public GameMode ActiveMode => _activeService != null ? _activeService.ActiveMode : GameMode.SoloLastSurvivor;
        public ConnectionState ConnectionState => _activeService != null ? _activeService.State : ConnectionState.OfflineSolo;
        public string LocalPlayerId => _activeService != null ? _activeService.LocalPlayerId : "local_survivor";
        public string ActiveServerId => _activeService != null ? _activeService.ActiveServerId : "solo_local";
        public string AllianceId => _activeService != null ? _activeService.AllianceId : string.Empty;
        public int RemotePlayerCount => _remoteAvatars.Count;

        public void Configure(Transform player, SurvivalController survival, string backendUrl = null)
        {
            localPlayerTransform = player;
            localSurvival = survival;
            if (!string.IsNullOrWhiteSpace(backendUrl)) defaultBackendUrl = backendUrl;
        }

        private void Awake()
        {
            _activeService = new OfflineMultiplayerService();
            _activeService.Connect(GameMode.SoloLastSurvivor);
            ServiceLocator.Register<IMultiplayerService>(_activeService);
            ServiceLocator.Register(this);
        }

        private void OnDestroy()
        {
            CleanupServiceAndAvatars();
            if (_remoteAvatarMat != null) Destroy(_remoteAvatarMat);
        }

        private void OnApplicationQuit()
        {
            CleanupServiceAndAvatars();
        }

        public void SwitchMode(GameMode mode, string serverUrl = null)
        {
            string targetUrl = string.IsNullOrWhiteSpace(serverUrl) ? defaultBackendUrl : serverUrl;
            defaultBackendUrl = targetUrl;

            bool wasOnline = ActiveMode != GameMode.SoloLastSurvivor;
            bool hasManager = ServiceLocator.TryGet<Afterfall.Bootstrap.GameManager>(out var manager);
            if (hasManager && !wasOnline && mode != GameMode.SoloLastSurvivor)
            {
                // Keep the solo world untouched while playing online.
                manager.SaveCurrentWorld();
                manager.LockSoloSave();
            }

            CleanupServiceAndAvatars();
            _appliedSelfDamage = 0f;

            if (mode == GameMode.SoloLastSurvivor)
            {
                _activeService = new OfflineMultiplayerService();
                _activeService.Connect(GameMode.SoloLastSurvivor);
            }
            else
            {
                _activeService = new AuthoritativeMultiplayerService();
                _activeService.Connect(mode, targetUrl);
            }

            ServiceLocator.Register<IMultiplayerService>(_activeService);
            _lastPublishedState = _activeService.State;
            EventBus.Publish(new MultiplayerConnectionChangedEvent(_activeService.State, mode, FormatModeStatus(mode, _activeService.State)));

            if (hasManager && wasOnline && mode == GameMode.SoloLastSurvivor)
            {
                manager.ReloadSoloWorld();
            }
        }

        public void SetAlliance(string allianceId, string allianceName)
        {
            _activeService?.SetAlliance(allianceId);
            EventBus.Publish(new AllianceUpdatedEvent(allianceId, allianceName));
        }

        public void SendPvpAttackCommand(string targetPlayerId, float damage, string weaponId)
        {
            _activeService?.SendActionCommand(new ActionCommandDto
            {
                CommandType = "attack_player",
                PlayerId = LocalPlayerId,
                TargetId = targetPlayerId,
                Value = damage,
                Payload = weaponId,
                ClientTimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
        }

        public void FetchServers(Action<List<ServerInfoDto>> onComplete)
        {
            if (_activeService is AuthoritativeMultiplayerService auth)
            {
                auth.FetchServerList(defaultBackendUrl, onComplete);
                return;
            }

            // Use a short-lived REST helper without tearing down Solo session
            var temp = new AuthoritativeMultiplayerService();
            temp.FetchServerList(defaultBackendUrl, list =>
            {
                temp.Dispose();
                onComplete?.Invoke(list);
            });
        }

        public void UploadSoloBackup(int worldSeed, string saveJson)
        {
            var backup = new CloudBackupDto
            {
                UserId = LocalPlayerId,
                WorldSeed = worldSeed,
                SaveJson = saveJson,
                UploadedAtUtcTicks = DateTime.UtcNow.Ticks
            };

            // The server requires an account and the game has no login screen yet.
            var temp = new AuthoritativeMultiplayerService();
            temp.UploadSoloCloudBackup(defaultBackendUrl, backup, (ok, msg) =>
            {
                temp.Dispose();
                EventBus.Publish(new CloudBackupResultEvent(ok, msg));
            });
        }

        private void Update()
        {
            if (_activeService == null) return;

            if (_activeService.State != _lastPublishedState)
            {
                _lastPublishedState = _activeService.State;
                EventBus.Publish(new MultiplayerConnectionChangedEvent(
                    _activeService.State,
                    _activeService.ActiveMode,
                    FormatModeStatus(_activeService.ActiveMode, _activeService.State)));
            }

            // Drain incoming authoritative snapshots on Unity main thread
            while (_activeService.TryDequeueWorldSnapshot(out var worldSnap))
            {
                ApplyWorldSnapshot(worldSnap);
            }

            // 20 Hz outbound local snapshot pump
            if (_activeService.ActiveMode != GameMode.SoloLastSurvivor && _activeService.IsConnected && localPlayerTransform != null)
            {
                _syncTimer += Time.deltaTime;
                float interval = 1f / Mathf.Max(1, _activeService.TargetTickRateHz);
                if (_syncTimer >= interval)
                {
                    _syncTimer = 0f;
                    Vector3 p = localPlayerTransform.position;
                    _activeService.SendPlayerSnapshot(new PlayerSnapshotDto
                    {
                        PlayerId = LocalPlayerId,
                        DisplayName = LocalPlayerId,
                        AllianceId = AllianceId,
                        Position = new Vector3Dto(p.x, p.y, p.z),
                        Yaw = localPlayerTransform.eulerAngles.y,
                        Health = localSurvival != null ? localSurvival.CurrentHealth : 100f,
                        IsDead = localSurvival != null && localSurvival.Model.IsDead,
                        IsDriving = DrivableVehicle.ActiveDrivenVehicle != null
                    });
                }
            }
        }

        private void ApplyWorldSnapshot(WorldStateSnapshotDto worldSnap)
        {
            if (worldSnap == null || worldSnap.Players == null) return;

            // The server total restarts from zero after a reconnect.
            if (worldSnap.SelfDamageTotal < _appliedSelfDamage) _appliedSelfDamage = 0f;
            float newDamage = worldSnap.SelfDamageTotal - _appliedSelfDamage;
            if (newDamage > 0f && localSurvival != null)
            {
                _appliedSelfDamage = worldSnap.SelfDamageTotal;
                localSurvival.ApplyDamage(newDamage, "Ataque de outro sobrevivente");
            }

            var seenIds = new HashSet<string>();
            for (int i = 0; i < worldSnap.Players.Count; i++)
            {
                var p = worldSnap.Players[i];
                if (p == null || string.IsNullOrEmpty(p.PlayerId) || p.PlayerId == LocalPlayerId) continue;

                seenIds.Add(p.PlayerId);
                if (_remoteAvatars.TryGetValue(p.PlayerId, out var avatar) && avatar != null)
                {
                    avatar.ApplySnapshot(p);
                }
                else
                {
                    _remoteAvatars[p.PlayerId] = SpawnRemoteAvatar(p);
                }
            }

            // Despawn players outside proximity interest or disconnected
            var toRemove = new List<string>();
            foreach (var kv in _remoteAvatars)
            {
                if (!seenIds.Contains(kv.Key)) toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                if (_remoteAvatars[toRemove[i]] != null) Destroy(_remoteAvatars[toRemove[i]].gameObject);
                _remoteAvatars.Remove(toRemove[i]);
            }
        }

        private RemotePlayerAvatar SpawnRemoteAvatar(PlayerSnapshotDto snap)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"RemotePlayer_{snap.PlayerId}";
            go.transform.localScale = new Vector3(0.75f, 0.95f, 0.75f);

            if (_remoteAvatarMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _remoteAvatarMat = new Material(shader);
                Color c = new Color(0.72f, 0.38f, 0.20f);
                if (_remoteAvatarMat.HasProperty("_BaseColor")) _remoteAvatarMat.SetColor("_BaseColor", c);
                if (_remoteAvatarMat.HasProperty("_Color")) _remoteAvatarMat.SetColor("_Color", c);
            }
            go.GetComponent<Renderer>().sharedMaterial = _remoteAvatarMat;

            var avatar = go.AddComponent<RemotePlayerAvatar>();
            avatar.Initialize(this, snap);
            return avatar;
        }

        private void CleanupServiceAndAvatars()
        {
            if (_activeService != null)
            {
                _activeService.Disconnect();
                _activeService.Dispose();
                _activeService = null;
            }
            foreach (var kv in _remoteAvatars)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _remoteAvatars.Clear();
        }

        public static string FormatModeStatus(GameMode mode, ConnectionState state)
        {
            string m = mode switch
            {
                GameMode.SoloLastSurvivor => "Solo",
                GameMode.CompetitiveLawOfSurvival => "Competitivo PvP",
                GameMode.CooperativeNewHope => "Cooperativo PvE",
                _ => "Solo"
            };
            string s = state switch
            {
                ConnectionState.OfflineSolo => "Local",
                ConnectionState.Connecting => "Conectando...",
                ConnectionState.Connected => "Online (20Hz)",
                ConnectionState.Reconnecting => "Reconectando...",
                _ => "Offline"
            };
            return $"{m} [{s}]";
        }
    }
}
