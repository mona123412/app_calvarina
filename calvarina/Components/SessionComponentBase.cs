using calvarina.Services.Game;
using calvarina.Services.Ui;
using Calvarina.Client.Session;
using Microsoft.AspNetCore.Components;

namespace calvarina.Components;

/// <summary>
/// Base delle pagine che mostrano lo stato del server: si ridisegnano da sole quando arriva
/// un nuovo snapshot o cambia la connessione. Con <see cref="RefreshIntervalMs"/> &gt; 0 si
/// ridisegnano anche a intervalli (timer e conti alla rovescia).
/// </summary>
public abstract class SessionComponentBase : ComponentBase, IDisposable
{
    private Timer? _timer;

    [Inject] protected GameSession Session { get; set; } = default!;
    [Inject] protected NoticeService Notices { get; set; } = default!;
    [Inject] protected GameFlowState Flow { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

    protected virtual int RefreshIntervalMs => 0;

    protected SnapshotView? View => Session.Snapshot is { } s ? new SnapshotView(s, Session) : null;

    protected override void OnInitialized()
    {
        Session.SnapshotChanged += Refresh;
        Session.ConnectionChanged += Refresh;
        if (RefreshIntervalMs > 0)
            _timer = new Timer(_ => Refresh(), null, RefreshIntervalMs, RefreshIntervalMs);
    }

    protected void Refresh() => _ = InvokeAsync(StateHasChanged);

    public virtual void Dispose()
    {
        Session.SnapshotChanged -= Refresh;
        Session.ConnectionChanged -= Refresh;
        _timer?.Dispose();
        GC.SuppressFinalize(this);
    }
}
