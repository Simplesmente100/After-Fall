using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum ConnectionState
    {
        OfflineSolo = 0,
        Connecting = 1,
        Connected = 2,
        Reconnecting = 3,
        Disconnected = 4
    }

    [Serializable]
    public sealed class ServerInfoDto
    {
        public string ServerId;
        public string Name;
        public string Region;
        public GameMode Mode;
        public int CurrentPlayers;
        public int MaxPlayers = 20;
        public int TickRateHz = 20;
        public string HostUrl;
        public int SeasonNumber = 1;
    }

    [Serializable]
    public sealed class ServerListResponseDto
    {
        public List<ServerInfoDto> Servers = new List<ServerInfoDto>();
    }

    [Serializable]
    public sealed class AuthRequestDto
    {
        public string Username;
        public string Password;
    }

    [Serializable]
    public sealed class AuthResponseDto
    {
        public string UserId;
        public string Username;
        public string AccessToken;
        public bool Success;
        public string Error;
    }

    [Serializable]
    public sealed class PlayerSnapshotDto
    {
        public string PlayerId;
        public string DisplayName;
        public string AllianceId;
        public Vector3Dto Position;
        public float Yaw;
        public float Health = 100f;
        public bool IsDead;
        public bool IsDriving;
        public long ServerTick;
    }

    [Serializable]
    public sealed class WorldStateSnapshotDto
    {
        public string ServerId;
        public long ServerTick;
        public GameMode Mode;
        public List<PlayerSnapshotDto> Players = new List<PlayerSnapshotDto>();
        public float SelfDamageTotal; // PvP damage taken by the local player on this connection
    }

    [Serializable]
    public sealed class ActionCommandDto
    {
        public string CommandType; // "move", "attack_player", "build", "alliance_join", "chat"
        public string PlayerId;
        public string TargetId;
        public Vector3Dto Position;
        public float Yaw;
        public float Value;
        public string Payload;
        public long ClientTimestampMs;
    }

    [Serializable]
    public sealed class AllianceDto
    {
        public string AllianceId;
        public string Name;
        public string LeaderPlayerId;
        public List<string> MemberIds = new List<string>();
    }

    [Serializable]
    public sealed class LeaderboardEntryDto
    {
        public string PlayerId;
        public string DisplayName;
        public int SurvivedMinutes;
        public int Kills;
        public int SeasonNumber = 1;
    }

    [Serializable]
    public sealed class CloudBackupDto
    {
        public string UserId;
        public int WorldSeed;
        public string SaveJson;
        public long UploadedAtUtcTicks;
    }

    /// <summary>
    /// Pure C# authoritative multiplayer rules: 20-player cap, PvP/PvE friendly fire, alliances,
    /// offline base raid protection, and movement speed anti-cheat bounds.
    /// </summary>
    public static class MultiplayerRulesEngine
    {
        public const int DefaultMaxPlayers = 20;
        public const int DefaultTickRateHz = 20;
        public const float MaxAllowedSpeedMetersPerSec = 18.0f;
        public const int DefaultOfflineRaidProtectionMinutes = 30;

        public static bool CanPlayerJoin(int currentPlayers, int maxPlayers = DefaultMaxPlayers)
        {
            int cap = Math.Min(DefaultMaxPlayers, Math.Max(1, maxPlayers));
            return currentPlayers >= 0 && currentPlayers < cap;
        }

        public static bool CanDamagePlayer(
            GameMode mode,
            string attackerId,
            string targetId,
            string attackerAllianceId,
            string targetAllianceId)
        {
            if (mode != GameMode.CompetitiveLawOfSurvival) return false;
            if (string.IsNullOrWhiteSpace(attackerId) || string.IsNullOrWhiteSpace(targetId)) return false;
            if (attackerId == targetId) return false;

            if (!string.IsNullOrWhiteSpace(attackerAllianceId) &&
                attackerAllianceId == targetAllianceId)
            {
                return false; // No friendly fire between allies
            }

            return true;
        }

        public static bool CanAccessSharedStructure(
            GameMode mode,
            string actorId,
            string ownerId,
            string actorAllianceId,
            string ownerAllianceId)
        {
            if (mode == GameMode.CooperativeNewHope) return true;
            if (string.IsNullOrWhiteSpace(ownerId) || actorId == ownerId) return true;
            return !string.IsNullOrWhiteSpace(actorAllianceId) && actorAllianceId == ownerAllianceId;
        }

        public static bool IsBaseRaidProtected(
            GameMode mode,
            bool ownerOnline,
            long ownerLastSeenUtcTicks,
            long nowUtcTicks,
            int protectionMinutes = DefaultOfflineRaidProtectionMinutes)
        {
            if (mode == GameMode.SoloLastSurvivor) return false;
            if (mode == GameMode.CooperativeNewHope) return true; // PvE bases protected from players
            if (ownerOnline) return false;
            if (ownerLastSeenUtcTicks <= 0 || nowUtcTicks <= ownerLastSeenUtcTicks) return true;

            double offlineMinutes = TimeSpan.FromTicks(nowUtcTicks - ownerLastSeenUtcTicks).TotalMinutes;
            return offlineMinutes <= Math.Max(1, protectionMinutes);
        }

        public static bool ValidateMovementDelta(Vector3Dto previousPos, Vector3Dto nextPos, float deltaSeconds, float maxSpeedMps = MaxAllowedSpeedMetersPerSec)
        {
            if (deltaSeconds <= 0.001f) return true;
            float dx = nextPos.X - previousPos.X;
            float dy = nextPos.Y - previousPos.Y;
            float dz = nextPos.Z - previousPos.Z;
            float distSq = dx * dx + dy * dy + dz * dz;
            float maxDist = maxSpeedMps * deltaSeconds + 1.5f; // latency tolerance margin
            return distSq <= maxDist * maxDist;
        }

        /// <summary>
        /// Same check, also returning the position clamped to the maximum distance allowed.
        /// </summary>
        public static bool ValidateMovementDelta(Vector3Dto previousPos, Vector3Dto nextPos, float deltaSeconds, out Vector3Dto correctedPos, float maxSpeedMps = MaxAllowedSpeedMetersPerSec)
        {
            correctedPos = nextPos;
            if (ValidateMovementDelta(previousPos, nextPos, deltaSeconds, maxSpeedMps)) return true;

            float dx = nextPos.X - previousPos.X;
            float dy = nextPos.Y - previousPos.Y;
            float dz = nextPos.Z - previousPos.Z;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            float scale = (maxSpeedMps * deltaSeconds + 1.5f) / dist;
            correctedPos = new Vector3Dto(previousPos.X + dx * scale, previousPos.Y + dy * scale, previousPos.Z + dz * scale);
            return false;
        }
    }

    /// <summary>
    /// Distance-based proximity interest filtering to minimize mobile bandwidth for 20-player servers.
    /// </summary>
    public static class ProximityInterestManager
    {
        public static List<PlayerSnapshotDto> FilterNearbyPlayers(
            Vector3Dto observerPos,
            IReadOnlyList<PlayerSnapshotDto> allPlayers,
            string excludePlayerId,
            float interestRadiusMeters = 80f)
        {
            var result = new List<PlayerSnapshotDto>();
            if (allPlayers == null || allPlayers.Count == 0) return result;

            float radiusSq = Math.Max(1f, interestRadiusMeters) * Math.Max(1f, interestRadiusMeters);
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var p = allPlayers[i];
                if (p == null || p.PlayerId == excludePlayerId) continue;

                float dx = p.Position.X - observerPos.X;
                float dz = p.Position.Z - observerPos.Z;
                if (dx * dx + dz * dz <= radiusSq)
                {
                    result.Add(p);
                }
            }
            return result;
        }
    }
}
