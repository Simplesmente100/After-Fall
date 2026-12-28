using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Afterfall.Core;

namespace Afterfall.Multiplayer
{
    /// <summary>
    /// Authoritative client using standard UnityWebRequest (REST) + ClientWebSocket (20 Hz real-time sync).
    /// 100% IL2CPP & Android ARM64 compatible with main-thread ConcurrentQueue dispatch and exponential-backoff reconnect.
    /// </summary>
    public sealed class AuthoritativeMultiplayerService : IMultiplayerService
    {
        private readonly ConcurrentQueue<WorldStateSnapshotDto> _incomingSnapshots = new ConcurrentQueue<WorldStateSnapshotDto>();
        private readonly ConcurrentQueue<string> _outgoingJson = new ConcurrentQueue<string>();

        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;
        private string _wsUrl = string.Empty;
        private string _accessToken = string.Empty;
        private bool _disposed;

        public bool IsConnected => _socket != null && _socket.State == WebSocketState.Open;
        public bool IsAuthoritativeServer => false;
        public int MaxPlayers => MultiplayerRulesEngine.DefaultMaxPlayers;
        public int TargetTickRateHz => MultiplayerRulesEngine.DefaultTickRateHz;
        public GameMode ActiveMode { get; private set; } = GameMode.CompetitiveLawOfSurvival;
        public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
        public string LocalPlayerId { get; private set; } = "survivor_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        public string ActiveServerId { get; private set; } = "sa-comp-01";
        public string AllianceId { get; private set; } = string.Empty;

        public void SetCredentials(string playerId, string accessToken)
        {
            if (!string.IsNullOrWhiteSpace(playerId)) LocalPlayerId = playerId;
            _accessToken = accessToken ?? string.Empty;
        }

        public void Connect(GameMode mode, string serverAddress = null, ushort port = 7777)
        {
            Disconnect();
            ActiveMode = mode;

            if (mode == GameMode.SoloLastSurvivor)
            {
                State = ConnectionState.OfflineSolo;
                PublishConnection("Solo (Offline)");
                return;
            }

            string baseHost = string.IsNullOrWhiteSpace(serverAddress) ? $"ws://127.0.0.1:{port}" : serverAddress.TrimEnd('/');
            if (baseHost.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                baseHost = "ws://" + baseHost.Substring(7);
            else if (baseHost.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                baseHost = "wss://" + baseHost.Substring(8);

            ActiveServerId = mode == GameMode.CompetitiveLawOfSurvival ? "sa-comp-01" : "sa-coop-01";
            _wsUrl = $"{baseHost}/ws/game/{ActiveServerId}?playerId={Uri.EscapeDataString(LocalPlayerId)}&mode={(int)mode}";

            _cts = new CancellationTokenSource();
            State = ConnectionState.Connecting;
            PublishConnection("Conectando ao servidor...");
            _ = RunSocketLoopAsync(_cts.Token);
        }

        public void Disconnect()
        {
            try
            {
                _cts?.Cancel();
            }
            catch { }

            if (_socket != null)
            {
                try { _socket.Abort(); } catch { }
                try { _socket.Dispose(); } catch { }
                _socket = null;
            }

            _cts?.Dispose();
            _cts = null;

            while (_outgoingJson.TryDequeue(out _)) { }
            State = ConnectionState.Disconnected;
        }

        public void SendPlayerSnapshot(PlayerSnapshotDto snapshot)
        {
            if (!IsConnected || snapshot == null) return;
            var cmd = new ActionCommandDto
            {
                CommandType = "move",
                PlayerId = LocalPlayerId,
                Position = snapshot.Position,
                Yaw = snapshot.Yaw,
                Value = snapshot.Health,
                Payload = AllianceId,
                ClientTimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            SendActionCommand(cmd);
        }

        public void SendActionCommand(ActionCommandDto command)
        {
            if (!IsConnected || command == null) return;
            command.PlayerId = LocalPlayerId;
            if (_outgoingJson.Count < 64)
            {
                _outgoingJson.Enqueue(JsonUtility.ToJson(command));
            }
        }

        public bool TryDequeueWorldSnapshot(out WorldStateSnapshotDto snapshot)
        {
            return _incomingSnapshots.TryDequeue(out snapshot);
        }

        public void SetAlliance(string allianceId)
        {
            AllianceId = allianceId ?? string.Empty;
            if (IsConnected)
            {
                SendActionCommand(new ActionCommandDto
                {
                    CommandType = "alliance_join",
                    PlayerId = LocalPlayerId,
                    Payload = AllianceId,
                    ClientTimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
            }
        }

        public void FetchServerList(string apiBaseUrl, Action<List<ServerInfoDto>> onComplete)
        {
            if (string.IsNullOrWhiteSpace(apiBaseUrl))
            {
                onComplete?.Invoke(new List<ServerInfoDto>());
                return;
            }

            string url = apiBaseUrl.TrimEnd('/') + "/api/servers";
            var req = UnityWebRequest.Get(url);
            req.timeout = 5;
            var op = req.SendWebRequest();
            op.completed += _ =>
            {
                var list = new List<ServerInfoDto>();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var parsed = JsonUtility.FromJson<ServerListResponseDto>(req.downloadHandler.text);
                        if (parsed != null && parsed.Servers != null) list = parsed.Servers;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Afterfall] Server list parse error: {ex.Message}");
                    }
                }
                req.Dispose();
                onComplete?.Invoke(list);
            };
        }

        public void UploadSoloCloudBackup(string apiBaseUrl, CloudBackupDto backup, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(apiBaseUrl) || backup == null)
            {
                onComplete?.Invoke(false, "URL do servidor ou backup inválido.");
                return;
            }

            if (string.IsNullOrEmpty(_accessToken))
            {
                onComplete?.Invoke(false, "Backup em nuvem exige login (ainda não disponível).");
                return;
            }

            string url = apiBaseUrl.TrimEnd('/') + "/api/backups/solo";
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(backup));
            var req = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(body),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 8
            };
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(_accessToken))
                req.SetRequestHeader("Authorization", "Bearer " + _accessToken);

            var op = req.SendWebRequest();
            op.completed += _ =>
            {
                bool ok = req.result == UnityWebRequest.Result.Success;
                string msg = ok ? "Backup em nuvem enviado com sucesso!" : $"Falha no backup em nuvem: {req.error}";
                req.Dispose();
                onComplete?.Invoke(ok, msg);
            };
        }

        private async Task RunSocketLoopAsync(CancellationToken token)
        {
            int backoffSeconds = 2;

            while (!token.IsCancellationRequested && !_disposed)
            {
                try
                {
                    _socket = new ClientWebSocket();
                    if (!string.IsNullOrEmpty(_accessToken))
                        _socket.Options.SetRequestHeader("Authorization", "Bearer " + _accessToken);

                    await _socket.ConnectAsync(new Uri(_wsUrl), token);
                    backoffSeconds = 2;
                    State = ConnectionState.Connected;

                    var sendTask = PumpOutgoingAsync(_socket, token);
                    var recvTask = PumpIncomingAsync(_socket, token);
                    await Task.WhenAny(sendTask, recvTask);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    State = ConnectionState.Reconnecting;
                }
                finally
                {
                    if (_socket != null)
                    {
                        try { _socket.Dispose(); } catch { }
                        _socket = null;
                    }
                }

                if (token.IsCancellationRequested || _disposed) break;

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(backoffSeconds), token);
                    backoffSeconds = Math.Min(16, backoffSeconds * 2);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            State = ConnectionState.Disconnected;
        }

        private async Task PumpOutgoingAsync(ClientWebSocket ws, CancellationToken token)
        {
            while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                if (_outgoingJson.TryDequeue(out string json))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
                }
                else
                {
                    await Task.Delay(15, token);
                }
            }
        }

        private async Task PumpIncomingAsync(ClientWebSocket ws, CancellationToken token)
        {
            byte[] buffer = new byte[16384];
            var message = new System.IO.MemoryStream();
            while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                if (result.MessageType == WebSocketMessageType.Close) break;

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    // A snapshot can arrive in several frames.
                    message.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage) continue;
                    string json = Encoding.UTF8.GetString(message.ToArray());
                    message.SetLength(0);
                    try
                    {
                        var snapshot = JsonUtility.FromJson<WorldStateSnapshotDto>(json);
                        if (snapshot != null && snapshot.Players != null)
                        {
                            _incomingSnapshots.Enqueue(snapshot);
                        }
                    }
                    catch { }
                }
            }
        }

        private void PublishConnection(string text)
        {
            EventBus.Publish(new MultiplayerConnectionChangedEvent(State, ActiveMode, text));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Disconnect();
        }
    }
}
