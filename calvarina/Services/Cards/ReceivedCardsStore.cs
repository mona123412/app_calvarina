using System.Text.Json;
using calvarina.Services.Settings;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Realtime.Messages;

namespace calvarina.Services.Cards;

/// <summary>
/// Carte accettate inviate dal server, salvate in locale: permettono di dire subito
/// se una carta letta è valida e di chi è, senza aspettare la risposta del server.
/// </summary>
public sealed class ReceivedCardsStore
{
    private const string Key = "ReceivedCards";
    private readonly AppPreferences _preferences;
    private CardsPushMessage _current;

    public ReceivedCardsStore(AppPreferences preferences)
    {
        _preferences = preferences;
        _current = Load();
    }

    public int Version => _current.Version;
    public IReadOnlyList<CardDto> Cards => _current.Cards;

    public void Replace(CardsPushMessage message)
    {
        _current = message;
        _preferences.SetJson(Key, JsonSerializer.Serialize(message));
    }

    public CardDto? Find(string uid)
    {
        var key = CardIds.Normalize(uid);
        return _current.Cards.FirstOrDefault(c => c.Uid == key);
    }

    private CardsPushMessage Load()
    {
        var json = _preferences.GetJson(Key);
        if (string.IsNullOrEmpty(json)) return new CardsPushMessage();
        try { return JsonSerializer.Deserialize<CardsPushMessage>(json) ?? new(); }
        catch (JsonException) { return new CardsPushMessage(); }
    }
}
