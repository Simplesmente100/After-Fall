using System.Collections.Concurrent;
using Npgsql;
using Afterfall.Server.Models;

namespace Afterfall.Server.Services;

public sealed class CloudBackupService
{
    private readonly string? _pgConnectionString;
    private readonly ConcurrentDictionary<string, CloudBackupDto> _memoryBackups = new();

    public CloudBackupService(IConfiguration config)
    {
        _pgConnectionString = config.GetConnectionString("Postgres") ?? config["POSTGRES_CONNECTION"];
    }

    public async Task<bool> SaveBackupAsync(CloudBackupDto backup, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(backup.UserId) || string.IsNullOrWhiteSpace(backup.SaveJson))
            return false;

        _memoryBackups[backup.UserId] = backup;

        if (!string.IsNullOrWhiteSpace(_pgConnectionString))
        {
            try
            {
                await using var conn = new NpgsqlConnection(_pgConnectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand(
                    @"INSERT INTO solo_cloud_backups (user_id, world_seed, save_json, uploaded_at_utc)
                      VALUES (@uid, @seed, @json::jsonb, NOW())
                      ON CONFLICT (user_id) DO UPDATE
                      SET world_seed = EXCLUDED.world_seed,
                          save_json = EXCLUDED.save_json,
                          uploaded_at_utc = NOW()", conn);
                cmd.Parameters.AddWithValue("uid", backup.UserId);
                cmd.Parameters.AddWithValue("seed", backup.WorldSeed);
                cmd.Parameters.AddWithValue("json", backup.SaveJson);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            catch { }
        }

        return true;
    }

    public CloudBackupDto? GetLatestBackup(string userId) =>
        _memoryBackups.TryGetValue(userId, out var b) ? b : null;
}
