using System.Text.Json;
using calvarina.Services.Settings;
using Calvarina.Contracts.Lobby;

namespace calvarina.Services.Cards;

/// <summary>Carte lette dal telefono nelle impostazioni, salvate in memoria permanente.</summary>
public sealed class SavedCardsStore
{
    private const string Key = "SavedCards";
    private readonly AppPreferences _preferences;
    private readonly object _lock = new();

    public SavedCardsStore(AppPreferences preferences) => _preferences = preferences;

    public event Action? Changed;

    public List<SavedCard> GetAll()
    {
        lock (_lock)
        {
            var json = _preferences.GetJson(Key);
            if (string.IsNullOrEmpty(json)) return new();
            try { return JsonSerializer.Deserialize<List<SavedCard>>(json) ?? new(); }
            catch (JsonException) { return new(); }
        }
    }

    /// <summary>Aggiunge la carta; ritorna false se era già salvata.</summary>
    public bool Add(string uid, string label)
    {
        uid = CardIds.Normalize(uid);
        if (uid.Length == 0) return false;
        lock (_lock)
        {
            var cards = GetAll();
            if (cards.Any(c => c.Uid == uid)) return false;
            cards.Add(new SavedCard(uid, label.Trim(), DateTime.Now));
            Save(cards);
        }
        Changed?.Invoke();
        return true;
    }

    public void Rename(string uid, string label) => Update(cards =>
    {
        int i = cards.FindIndex(c => c.Uid == uid);
        if (i >= 0) cards[i] = cards[i] with { Label = label.Trim() };
    });

    public void Remove(string uid) => Update(cards => cards.RemoveAll(c => c.Uid == uid));

    public void Clear() => Update(cards => cards.Clear());

    public List<CardDto> ToDtos() => GetAll().Select(c => new CardDto { Uid = c.Uid, Label = c.Label }).ToList();

    private void Update(Action<List<SavedCard>> change)
    {
        lock (_lock)
        {
            var cards = GetAll();
            change(cards);
            Save(cards);
        }
        Changed?.Invoke();
    }

    private void Save(List<SavedCard> cards) => _preferences.SetJson(Key, JsonSerializer.Serialize(cards));
}
