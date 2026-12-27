using System;
using System.Collections.Generic;
using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Server-authoritative multiplayer contract supporting Solo (offline + optional cloud backup),
    /// Competitive (PvP up to 20 players), and Cooperative (PvE up to 20 players) at 20 Hz tick rate.
    /// </summary>
    public interface IMultiplayerService : IDisposable
    {
        bool IsConnected { get; }
        bool IsAuthoritativeServer { get; }
        int MaxPlayers { get; }
        int TargetTickRateHz { get; }
        GameMode ActiveMode { get; }
        ConnectionState State { get; }
        string LocalPlayerId { get; }
        string ActiveServerId { get; }
        string AllianceId { get; }

        void Connect(GameMode mode, string serverAddress = null, ushort port = 7777);
        void Disconnect();
        void SendPlayerSnapshot(PlayerSnapshotDto snapshot);
        void SendActionCommand(ActionCommandDto command);
        bool TryDequeueWorldSnapshot(out WorldStateSnapshotDto snapshot);
        void SetAlliance(string allianceId);
        void FetchServerList(string apiBaseUrl, Action<List<ServerInfoDto>> onComplete);
        void UploadSoloCloudBackup(string apiBaseUrl, CloudBackupDto backup, Action<bool, string> onComplete);
    }
}
