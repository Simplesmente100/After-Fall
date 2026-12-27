using System;
using System.Collections.Generic;
using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Solo local authority implementation (Último Sobrevivente).
    /// </summary>
    public sealed class OfflineMultiplayerService : IMultiplayerService
    {
        public bool IsConnected => true;
        public bool IsAuthoritativeServer => true;
        public int MaxPlayers => 1;
        public int TargetTickRateHz => MultiplayerRulesEngine.DefaultTickRateHz;
        public GameMode ActiveMode { get; private set; } = GameMode.SoloLastSurvivor;
        public ConnectionState State => ConnectionState.OfflineSolo;
        public string LocalPlayerId => "local_survivor";
        public string ActiveServerId => "solo_local";
        public string AllianceId { get; private set; } = string.Empty;

        public void Connect(GameMode mode, string serverAddress = null, ushort port = 7777)
        {
            ActiveMode = mode;
        }

        public void Disconnect() { }
        public void SendPlayerSnapshot(PlayerSnapshotDto snapshot) { }
        public void SendActionCommand(ActionCommandDto command) { }

        public bool TryDequeueWorldSnapshot(out WorldStateSnapshotDto snapshot)
        {
            snapshot = null;
            return false;
        }

        public void SetAlliance(string allianceId) => AllianceId = allianceId ?? string.Empty;

        public void FetchServerList(string apiBaseUrl, Action<List<ServerInfoDto>> onComplete)
        {
            onComplete?.Invoke(new List<ServerInfoDto>());
        }

        public void UploadSoloCloudBackup(string apiBaseUrl, CloudBackupDto backup, Action<bool, string> onComplete)
        {
            onComplete?.Invoke(false, "Configure um servidor backend para backup em nuvem.");
        }

        public void Dispose() { }
    }
}
