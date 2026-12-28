using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Afterfall.Server.Models;

namespace Afterfall.Server.Services;

/// <summary>
/// Deterministic 20 Hz server-authoritative tick loop broadcasting proximity-filtered world snapshots.
/// </summary>
public sealed class AuthoritativeGameLoopService : BackgroundService
{
    private readonly ServerRegistryService _registry;
    private readonly ILogger<AuthoritativeGameLoopService> _logger;
    private static readonly JsonSerializerOptions WireJson = new()
    {
        IncludeFields = true,
        PropertyNamingPolicy = null
    };

    public AuthoritativeGameLoopService(ServerRegistryService registry, ILogger<AuthoritativeGameLoopService> logger)
    {
        _registry = registry;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1000.0 / ServerInstance.TickRateHz));
        _logger.LogInformation("Afterfall Authoritative 20 Hz Game Loop started.");

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var server in _registry.GetAllInstances())
            {
                if (server.Clients.IsEmpty) continue;
                server.IncrementTick();

                foreach (var kv in server.Clients)
                {
                    var client = kv.Value;
                    if (client.Socket.State != WebSocketState.Open) continue;

                    var snapshot = server.BuildProximitySnapshotFor(client);
                    byte[] payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(snapshot, WireJson));

                    try
                    {
                        // A slow or stuck client must not stall the tick for everyone else.
                        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        timeout.CancelAfter(TimeSpan.FromMilliseconds(250));
                        await client.SendLock.WaitAsync(timeout.Token);
                        try
                        {
                            if (client.Socket.State == WebSocketState.Open)
                            {
                                await client.Socket.SendAsync(
                                    new ArraySegment<byte>(payload),
                                    WebSocketMessageType.Text,
                                    true,
                                    timeout.Token);
                            }
                        }
                        finally
                        {
                            client.SendLock.Release();
                        }
                    }
                    catch
                    {
                        server.RemoveClient(client);
                        client.Socket.Abort();
                    }
                }
            }
        }
    }
}
