using System.Net.Http.Json;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Realtime;

namespace Calvarina.Client.Connection;

/// <summary>Unica chiamata HTTP del telefono: verifica che all'indirizzo ci sia davvero un server Calvarina.</summary>
public sealed class LobbyApiClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public async Task<LobbyInfoDto?> GetLobbyAsync(Uri baseUri, CancellationToken ct = default)
    {
        try
        {
            return await Http.GetFromJsonAsync<LobbyInfoDto>(new Uri(baseUri, "/api/lobby"), RealtimeJson.Options, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
