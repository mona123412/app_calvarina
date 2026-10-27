using Calvarina.Contracts.Enums;

namespace calvarina.Services.Ui;

/// <summary>Messaggi a comparsa mostrati in basso sullo schermo (scompaiono da soli).</summary>
public sealed class NoticeService
{
    private readonly List<Notice> _notices = new();
    private readonly object _lock = new();

    public event Action? Changed;

    public IReadOnlyList<Notice> Current
    {
        get { lock (_lock) return _notices.ToList(); }
    }

    public void Show(string text, NoticeLevel level = NoticeLevel.Info, int durationMs = 3500)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var notice = new Notice(Guid.NewGuid(), level, text);
        lock (_lock)
        {
            _notices.Add(notice);
            if (_notices.Count > 4) _notices.RemoveAt(0);
        }
        Changed?.Invoke();
        _ = Task.Delay(durationMs).ContinueWith(_ =>
        {
            lock (_lock) _notices.Remove(notice);
            Changed?.Invoke();
        });
    }
}
