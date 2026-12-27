using System.Collections.Concurrent;
using Afterfall.Server.Models;

namespace Afterfall.Server.Services;

public sealed class ServerRegistryService
{
    private readonly ConcurrentDictionary<string, ServerInstance> _servers = new();

    public ServerRegistryService()
    {
        Register(new ServerInstance("sa-comp-01", "Lei da Sobrevivência #1", "SA-East", GameMode.CompetitiveLawOfSurvival));
        Register(new ServerInstance("sa-coop-01", "Nova Esperança #1", "SA-East", GameMode.CooperativeNewHope));
        Register(new ServerInstance("na-comp-01", "Law of Survival NA #1", "NA-East", GameMode.CompetitiveLawOfSurvival));
        Register(new ServerInstance("eu-coop-01", "New Hope EU #1", "EU-West", GameMode.CooperativeNewHope));
    }

    private void Register(ServerInstance instance) => _servers[instance.ServerId] = instance;

    public IEnumerable<ServerInstance> GetAllInstances() => _servers.Values;

    public ServerInstance? GetServer(string serverId) =>
        _servers.TryGetValue(serverId, out var inst) ? inst : null;

    public ServerListResponseDto GetServerList(string publicBaseUrl)
    {
        return new ServerListResponseDto
        {
            Servers = _servers.Values.Select(s => s.ToInfoDto(publicBaseUrl)).ToList()
        };
    }

    public ServerInstance? FindBestAvailableServer(GameMode mode)
    {
        return _servers.Values
            .Where(s => s.Mode == mode && s.Clients.Count < ServerInstance.MaxPlayersCap)
            .OrderByDescending(s => s.Clients.Count)
            .FirstOrDefault();
    }

    public List<LeaderboardEntryDto> GetSeasonalLeaderboard()
    {
        var entries = new List<LeaderboardEntryDto>();
        int rank = 1;
        foreach (var srv in _servers.Values)
        {
            foreach (var client in srv.Clients.Values.Take(5))
            {
                entries.Add(new LeaderboardEntryDto
                {
                    Rank = rank++,
                    PlayerId = client.PlayerId,
                    DisplayName = client.Snapshot.DisplayName,
                    DaysSurvived = Math.Max(1, (int)(srv.CurrentTick / 1200) + 1),
                    Score = (int)(client.Snapshot.Health * 10),
                    Mode = srv.Mode
                });
            }
        }
        return entries;
    }
}
