using System.Collections.Concurrent;
using System.Net.WebSockets;

namespace Afterfall.Server.Models;

public enum GameMode
{
    SoloLastSurvivor = 0,
    CompetitiveLawOfSurvival = 1,
    CooperativeNewHope = 2
}

public struct Vector3Dto
{
    public float X;
    public float Y;
    public float Z;

    public Vector3Dto(float x, float y, float z) { X = x; Y = y; Z = z; }
}

public sealed class ServerInfoDto
{
    public string ServerId = string.Empty;
    public string Name = string.Empty;
    public string Region = "SA-East";
    public GameMode Mode;
    public int CurrentPlayers;
    public int MaxPlayers = 20;
    public int TickRateHz = 20;
    public string HostUrl = string.Empty;
    public bool IsOnline = true;
}

public sealed class ServerListResponseDto
{
    public List<ServerInfoDto> Servers = new();
}

public sealed class AuthRequestDto
{
    public string Username = string.Empty;
    public string Password = string.Empty;
}

public sealed class AuthResponseDto
{
    public bool Success;
    public string UserId = string.Empty;
    public string Username = string.Empty;
    public string AccessToken = string.Empty;
    public string Message = string.Empty;
}

public sealed class PlayerSnapshotDto
{
    public string PlayerId = string.Empty;
    public string DisplayName = string.Empty;
    public string AllianceId = string.Empty;
    public Vector3Dto Position;
    public float Yaw;
    public float Health = 100f;
    public bool IsDead;
    public bool IsDriving;
    public long LastUpdateUtcMs;
}

public sealed class WorldStateSnapshotDto
{
    public long ServerTick;
    public long ServerUtcTicks;
    public int ConnectedPlayerCount;
    public List<PlayerSnapshotDto> Players = new();
    public float SelfDamageTotal; // PvP damage taken by the receiving player on this connection
}

public sealed class ActionCommandDto
{
    public string CommandType = string.Empty;
    public string PlayerId = string.Empty;
    public string TargetId = string.Empty;
    public Vector3Dto Position;
    public float Yaw;
    public float Value;
    public string Payload = string.Empty;
    public long ClientTimestampMs;
}

public sealed class LeaderboardEntryDto
{
    public int Rank;
    public string PlayerId = string.Empty;
    public string DisplayName = string.Empty;
    public int DaysSurvived;
    public int Score;
    public GameMode Mode;
}

public sealed class CloudBackupDto
{
    public string UserId = string.Empty;
    public int WorldSeed;
    public string SaveJson = string.Empty;
    public long UploadedAtUtcTicks;
}

public sealed class ConnectedClient
{
    public required string PlayerId { get; init; }
    public required WebSocket Socket { get; init; }
    public PlayerSnapshotDto Snapshot { get; } = new();
    public readonly SemaphoreSlim SendLock = new(1, 1);
    public float DamageTaken;
    public long LastAttackUtcMs;
}

/// <summary>
/// Authoritative in-memory server instance (max 20 players, 20 Hz tick, proximity interest filtering, anti-cheat bounds).
/// </summary>
public sealed class ServerInstance
{
    public const int MaxPlayersCap = 20;
    public const int TickRateHz = 20;
    public const float MaxAllowedSpeedMetersPerSec = 18.0f;
    public const float InterestRadiusMeters = 85.0f;

    public string ServerId { get; }
    public string Name { get; }
    public string Region { get; }
    public GameMode Mode { get; }
    public long CurrentTick { get; private set; }

    public ConcurrentDictionary<string, ConnectedClient> Clients { get; } = new();

    public ServerInstance(string serverId, string name, string region, GameMode mode)
    {
        ServerId = serverId;
        Name = name;
        Region = region;
        Mode = mode;
    }

    public ServerInfoDto ToInfoDto(string hostUrl) => new()
    {
        ServerId = ServerId,
        Name = Name,
        Region = Region,
        Mode = Mode,
        CurrentPlayers = Clients.Count,
        MaxPlayers = MaxPlayersCap,
        TickRateHz = TickRateHz,
        HostUrl = hostUrl,
        IsOnline = true
    };

    public bool TryAddClient(ConnectedClient client)
    {
        if (Clients.Count >= MaxPlayersCap && !Clients.ContainsKey(client.PlayerId))
            return false;

        client.Snapshot.PlayerId = client.PlayerId;
        client.Snapshot.DisplayName = client.PlayerId;
        client.Snapshot.LastUpdateUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        Clients[client.PlayerId] = client;
        return true;
    }

    // Removes only this connection, so an old socket closing cannot drop a newer one with the same id.
    public void RemoveClient(ConnectedClient client)
    {
        Clients.TryRemove(new KeyValuePair<string, ConnectedClient>(client.PlayerId, client));
    }

    public void ApplyCommand(string playerId, ActionCommandDto cmd)
    {
        if (!Clients.TryGetValue(playerId, out var client)) return;

        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        switch (cmd.CommandType)
        {
            case "move":
            {
                float dt = Math.Clamp((nowMs - client.Snapshot.LastUpdateUtcMs) / 1000f, 0.02f, 2.0f);
                float dx = cmd.Position.X - client.Snapshot.Position.X;
                float dz = cmd.Position.Z - client.Snapshot.Position.Z;
                float dist = MathF.Sqrt(dx * dx + dz * dz);
                float maxDist = MaxAllowedSpeedMetersPerSec * dt + 2.0f;

                // Server-authoritative anti-cheat movement clamp
                if (client.Snapshot.LastUpdateUtcMs > 0 && dist > maxDist && dist > 0.001f)
                {
                    float ratio = maxDist / dist;
                    client.Snapshot.Position = new Vector3Dto(
                        client.Snapshot.Position.X + dx * ratio,
                        cmd.Position.Y,
                        client.Snapshot.Position.Z + dz * ratio);
                }
                else
                {
                    client.Snapshot.Position = cmd.Position;
                }

                client.Snapshot.Yaw = cmd.Yaw;
                client.Snapshot.Health = Math.Clamp(cmd.Value, 0f, 100f);
                client.Snapshot.IsDead = client.Snapshot.Health <= 0f;
                if (!string.IsNullOrEmpty(cmd.Payload)) client.Snapshot.AllianceId = cmd.Payload;
                client.Snapshot.LastUpdateUtcMs = nowMs;
                break;
            }
            case "alliance_join":
            {
                client.Snapshot.AllianceId = cmd.Payload ?? string.Empty;
                break;
            }
            case "attack_player":
            {
                if (Mode != GameMode.CompetitiveLawOfSurvival) return;
                if (string.IsNullOrWhiteSpace(cmd.TargetId) || cmd.TargetId == playerId) return;
                if (!Clients.TryGetValue(cmd.TargetId, out var target)) return;

                // Prevent friendly fire between alliance members
                if (!string.IsNullOrEmpty(client.Snapshot.AllianceId) &&
                    client.Snapshot.AllianceId == target.Snapshot.AllianceId)
                    return;

                if (client.Snapshot.IsDead || target.Snapshot.IsDead) return;
                if (nowMs - client.LastAttackUtcMs < 450) return;

                float ax = target.Snapshot.Position.X - client.Snapshot.Position.X;
                float az = target.Snapshot.Position.Z - client.Snapshot.Position.Z;
                if (ax * ax + az * az > 7f * 7f) return;
                client.LastAttackUtcMs = nowMs;

                float dmg = Math.Clamp(cmd.Value, 0f, 65f);
                target.DamageTaken += dmg;
                target.Snapshot.Health = Math.Max(0f, target.Snapshot.Health - dmg);
                target.Snapshot.IsDead = target.Snapshot.Health <= 0f;
                break;
            }
        }
    }

    public long IncrementTick() => ++CurrentTick;

    public WorldStateSnapshotDto BuildProximitySnapshotFor(ConnectedClient observer)
    {
        float radiusSq = InterestRadiusMeters * InterestRadiusMeters;
        var nearby = new List<PlayerSnapshotDto>();
        var origin = observer.Snapshot.Position;

        foreach (var kv in Clients)
        {
            var p = kv.Value.Snapshot;
            if (p.PlayerId == observer.PlayerId) continue;
            float dx = p.Position.X - origin.X;
            float dz = p.Position.Z - origin.Z;
            if (dx * dx + dz * dz <= radiusSq)
            {
                nearby.Add(p);
            }
        }

        return new WorldStateSnapshotDto
        {
            ServerTick = CurrentTick,
            ServerUtcTicks = DateTime.UtcNow.Ticks,
            ConnectedPlayerCount = Clients.Count,
            Players = nearby,
            SelfDamageTotal = observer.DamageTaken
        };
    }
}
