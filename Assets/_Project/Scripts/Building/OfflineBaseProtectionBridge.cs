using System;
using Afterfall.Core;
using Afterfall.Multiplayer;

namespace Afterfall.Building
{
    /// <summary>
    /// Bridges BuildablePiece damage checks with MultiplayerRulesEngine offline base raid protection.
    /// Zero impact on Solo mode (always returns false in Solo).
    /// </summary>
    public static class OfflineBaseProtectionBridge
    {
        public static bool IsProtectedFromDamage(PlacedBuildingRecord record)
        {
            if (record == null) return false;
            if (!ServiceLocator.TryGet<IMultiplayerService>(out var mp)) return false;
            if (mp.ActiveMode == GameMode.SoloLastSurvivor) return false;

            // In Cooperative mode, player structures are protected from PvP griefing.
            if (mp.ActiveMode == GameMode.CooperativeNewHope) return true;

            // In Competitive mode, legacy/offline structures receive raid protection window.
            return MultiplayerRulesEngine.IsBaseRaidProtected(
                mp.ActiveMode,
                ownerOnline: !record.IsLegacyRemnant,
                ownerLastSeenUtcTicks: DateTime.UtcNow.Ticks,
                nowUtcTicks: DateTime.UtcNow.Ticks);
        }
    }
}
