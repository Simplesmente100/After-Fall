using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Afterfall.Server.Models;
using Afterfall.Server.Services;

var builder = WebApplication.CreateBuilder(args);

string jwtSecret = builder.Configuration["JWT_SECRET"]
    ?? "AFTERFALL_DEV_SECRET_KEY_CHANGE_IN_PRODUCTION_2026_32CHARS";

builder.Services.ConfigureHttpJsonOptions(opts =>
{
    opts.SerializerOptions.IncludeFields = true;
    opts.SerializerOptions.PropertyNamingPolicy = null;
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "afterfall-server",
            ValidAudience = "afterfall-client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<ServerRegistryService>();
builder.Services.AddSingleton<CloudBackupService>();
builder.Services.AddHostedService<AuthoritativeGameLoopService>();

var app = builder.Build();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(20)
});
app.UseAuthentication();
app.UseAuthorization();

var wireJson = new JsonSerializerOptions
{
    IncludeFields = true,
    PropertyNamingPolicy = null
};

app.MapGet("/api/health", () => Results.Ok(new
{
    Status = "ok",
    Service = "Afterfall.Server",
    TickRateHz = ServerInstance.TickRateHz,
    MaxPlayersPerServer = ServerInstance.MaxPlayersCap,
    UtcNow = DateTime.UtcNow
}));

app.MapPost("/api/auth/register", async (AuthRequestDto req, AuthService auth, CancellationToken ct) =>
{
    var res = await auth.RegisterAsync(req, ct);
    return res.Success ? Results.Ok(res) : Results.BadRequest(res);
});

app.MapPost("/api/auth/login", async (AuthRequestDto req, AuthService auth, CancellationToken ct) =>
{
    var res = await auth.LoginAsync(req, ct);
    return res.Success ? Results.Ok(res) : Results.Unauthorized();
});

app.MapGet("/api/servers", (HttpContext ctx, ServerRegistryService registry) =>
{
    string publicUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    return Results.Ok(registry.GetServerList(publicUrl));
});

app.MapPost("/api/matchmaking/join", (GameMode mode, HttpContext ctx, ServerRegistryService registry) =>
{
    var srv = registry.FindBestAvailableServer(mode);
    if (srv == null) return Results.NotFound(new { Message = "Nenhum servidor disponível para este modo." });
    string publicUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    return Results.Ok(srv.ToInfoDto(publicUrl));
});

app.MapGet("/api/seasons/leaderboard", (ServerRegistryService registry) =>
    Results.Ok(registry.GetSeasonalLeaderboard()));

app.MapPost("/api/backups/solo", async (CloudBackupDto backup, ClaimsPrincipal user, CloudBackupService backups, CancellationToken ct) =>
{
    // The owner of a backup is always the authenticated user, never a value sent by the client.
    string? userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("sub")?.Value;
    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();
    backup.UserId = userId;

    bool ok = await backups.SaveBackupAsync(backup, ct);
    return ok ? Results.Ok(new { Success = true }) : Results.BadRequest(new { Success = false });
}).RequireAuthorization();

app.Map("/ws/game/{serverId}", async (HttpContext ctx, string serverId, ServerRegistryService registry) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var server = registry.GetServer(serverId);
    if (server == null)
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    string playerId = ctx.Request.Query["playerId"].FirstOrDefault() ?? ("survivor_" + Guid.NewGuid().ToString("N")[..8]);
    using var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    var client = new ConnectedClient { PlayerId = playerId, Socket = socket };

    if (!server.TryAddClient(client))
    {
        await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Servidor lotado (20/20)", ctx.RequestAborted);
        return;
    }

    byte[] buffer = new byte[8192];
    using var message = new MemoryStream();
    const int maxMessageBytes = 64 * 1024;
    try
    {
        while (socket.State == WebSocketState.Open && !ctx.RequestAborted.IsCancellationRequested)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ctx.RequestAborted);
            if (result.MessageType == WebSocketMessageType.Close) break;

            if (result.MessageType != WebSocketMessageType.Text) continue;

            // A message can arrive in several frames.
            message.Write(buffer, 0, result.Count);
            if (message.Length > maxMessageBytes) break;
            if (!result.EndOfMessage) continue;

            string json = Encoding.UTF8.GetString(message.ToArray());
            message.SetLength(0);
            try
            {
                var cmd = JsonSerializer.Deserialize<ActionCommandDto>(json, wireJson);
                if (cmd != null) server.ApplyCommand(playerId, cmd);
            }
            catch (JsonException) { }
        }
    }
    catch (OperationCanceledException) { }
    catch (WebSocketException) { }
    finally
    {
        server.RemoveClient(client);
    }
});

app.Run();
