using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Solo local authority implementation used in Stage 1 prototype.
    /// </summary>
    public sealed class OfflineMultiplayerService : IMultiplayerService
    {
        public bool IsConnected => true;
        public bool IsAuthoritativeServer => true;
        public int MaxPlayers => 1;
        public int TargetTickRateHz => 20;
        public GameMode ActiveMode { get; private set; } = GameMode.SoloLastSurvivor;

        public void Connect(GameMode mode, string serverAddress = null, ushort port = 7777)
        {
            ActiveMode = mode;
        }

        public void Disconnect()
        {
        }
    }
}
