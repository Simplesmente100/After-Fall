using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Afterfall.Server.Models;

namespace Afterfall.Server.Services;

public sealed class AuthService
{
    private readonly string _jwtSecret;
    private readonly string? _pgConnectionString;
    private readonly ConcurrentDictionary<string, (string UserId, string PasswordHash)> _memoryUsers = new(StringComparer.OrdinalIgnoreCase);

    public AuthService(IConfiguration config)
    {
        _jwtSecret = config["JWT_SECRET"] ?? "AFTERFALL_DEV_SECRET_KEY_CHANGE_IN_PRODUCTION_2026_32CHARS";
        _pgConnectionString = config.GetConnectionString("Postgres") ?? config["POSTGRES_CONNECTION"];
    }

    public async Task<AuthResponseDto> RegisterAsync(AuthRequestDto req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            return new AuthResponseDto { Success = false, Message = "Usuário inválido ou senha menor que 6 caracteres." };

        string userId = "usr_" + Guid.NewGuid().ToString("N")[..12];
        string hash = HashPassword(req.Password);

        if (!string.IsNullOrWhiteSpace(_pgConnectionString))
        {
            try
            {
                await using var conn = new NpgsqlConnection(_pgConnectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand(
                    "INSERT INTO users (user_id, username, password_hash) VALUES (@id, @u, @p)", conn);
                cmd.Parameters.AddWithValue("id", userId);
                cmd.Parameters.AddWithValue("u", req.Username.Trim());
                cmd.Parameters.AddWithValue("p", hash);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == "23505")
            {
                return new AuthResponseDto { Success = false, Message = "Nome de usuário já existe." };
            }
            catch
            {
                if (!_memoryUsers.TryAdd(req.Username.Trim(), (userId, hash)))
                    return new AuthResponseDto { Success = false, Message = "Nome de usuário já existe." };
            }
        }
        else
        {
            if (!_memoryUsers.TryAdd(req.Username.Trim(), (userId, hash)))
                return new AuthResponseDto { Success = false, Message = "Nome de usuário já existe." };
        }

        return new AuthResponseDto
        {
            Success = true,
            UserId = userId,
            Username = req.Username.Trim(),
            AccessToken = IssueJwt(userId, req.Username.Trim()),
            Message = "Conta criada com sucesso."
        };
    }

    public async Task<AuthResponseDto> LoginAsync(AuthRequestDto req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return new AuthResponseDto { Success = false, Message = "Credenciais obrigatórias." };

        string username = req.Username.Trim();
        string? userId = null;
        string? storedHash = null;

        if (!string.IsNullOrWhiteSpace(_pgConnectionString))
        {
            try
            {
                await using var conn = new NpgsqlConnection(_pgConnectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand(
                    "SELECT user_id, password_hash FROM users WHERE LOWER(username) = LOWER(@u) LIMIT 1", conn);
                cmd.Parameters.AddWithValue("u", username);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    userId = reader.GetString(0);
                    storedHash = reader.GetString(1);
                }
            }
            catch { }
        }

        if (userId == null && _memoryUsers.TryGetValue(username, out var entry))
        {
            userId = entry.UserId;
            storedHash = entry.PasswordHash;
        }

        if (userId == null || storedHash == null || !VerifyPassword(req.Password, storedHash))
            return new AuthResponseDto { Success = false, Message = "Usuário ou senha incorretos." };

        return new AuthResponseDto
        {
            Success = true,
            UserId = userId,
            Username = username,
            AccessToken = IssueJwt(userId, username),
            Message = "Autenticado."
        };
    }

    private string IssueJwt(string userId, string username)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "afterfall-server",
            audience: "afterfall-client",
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(JwtRegisteredClaimNames.UniqueName, username)
            },
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expected = Convert.FromBase64String(parts[1]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
