using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Server-authoritative multiplayer abstraction prepared for Stage 4
    /// (Unity Netcode for GameObjects + Unity Transport, up to 20 players, 20 Hz tick).
    /// </summary>
    public interface IMultiplayerService
    {
        bool IsConnected { get; }
        bool IsAuthoritativeServer { get; }
        int MaxPlayers { get; }
        int TargetTickRateHz { get; }
        GameMode ActiveMode { get; }

        void Connect(GameMode mode, string serverAddress = null, ushort port = 7777);
        void Disconnect();
    }
}
