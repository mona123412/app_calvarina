namespace Calvarina.Client.Connection;

/// <summary>Interpreta l'indirizzo scritto dall'utente ("192.168.1.10" oppure "192.168.1.10:5080").</summary>
public static class ServerAddress
{
    public const int DefaultPort = 5080;

    public static bool TryParse(string? input, out Uri baseUri, out string error)
    {
        baseUri = null!;
        error = "";
        var text = (input ?? "").Trim();
        if (text.Length == 0)
        {
            error = "Inserisci l'indirizzo del server.";
            return false;
        }

        if (!text.Contains("://")) text = "http://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var parsed) || string.IsNullOrEmpty(parsed.Host)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            error = "Indirizzo non valido.";
            return false;
        }

        // Porta scritta dall'utente? (la parte "host[:porta]" dopo lo schema)
        var hostPart = text[(text.IndexOf("://", StringComparison.Ordinal) + 3)..].Split('/')[0];
        var builder = new UriBuilder(parsed) { Path = "/" };
        if (!hostPart.Contains(':')) builder.Port = DefaultPort;
        baseUri = builder.Uri;
        return true;
    }

    public static Uri ToWebSocket(Uri baseUri)
    {
        var builder = new UriBuilder(baseUri)
        {
            Scheme = baseUri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
            Path = "/ws"
        };
        return builder.Uri;
    }
}
