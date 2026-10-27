using Calvarina.Client.Session;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.State;

namespace calvarina.Components;

/// <summary>Letture comode dello snapshot per le pagine (squadre in gioco, la mia squadra, ecc.).</summary>
public sealed class SnapshotView
{
    private readonly GameSession _session;

    public SnapshotView(GameSnapshotDto snapshot, GameSession session)
    {
        Snapshot = snapshot;
        _session = session;
    }

    public GameSnapshotDto Snapshot { get; }

    public TeamDto? MyTeam => Snapshot.Teams.FirstOrDefault(t => t.Id == _session.TeamId);
    public DeviceDto? Me => Snapshot.Devices.FirstOrDefault(d => d.Id == _session.DeviceId);

    public TeamDto? Team(int? id) => id is int value ? Snapshot.Teams.FirstOrDefault(t => t.Id == value) : null;

    public string ColorOf(int? teamId) => Team(teamId)?.Color ?? "#6b7280";

    /// <summary>Squadre con almeno un dispositivo, con i loro dispositivi.</summary>
    public IEnumerable<(TeamDto Team, List<DeviceDto> Devices)> TeamsWithDevices(bool includeEmpty = false) =>
        Snapshot.Teams
            .Select(t => (t, Snapshot.Devices.Where(d => d.TeamId == t.Id).ToList()))
            .Where(x => includeEmpty || x.Item2.Count > 0);
}
