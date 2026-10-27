using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;
using Calvarina.Contracts.Realtime;

namespace Calvarina.Client.Realtime;

/// <summary>
/// Connessione WebSocket al server con riconnessione automatica (0,5 → 5 s).
/// I messaggi in uscita passano da una coda: ogni elemento è una funzione che produce il testo
/// al momento dell'invio, così il ping contiene l'ora esatta di spedizione.
/// </summary>
public sealed class RealtimeClient : IAsyncDisposable
{
    private CancellationTokenSource? _cts;
    private Channel<Func<string>>? _outbox;
    private Task? _loop;

    public bool IsConnected { get; private set; }

    public event Action? Connected;
    public event Action? Disconnected;
    /// <summary>Messaggio ricevuto, con l'istante locale (ms monotoni) di ricezione.</summary>
    public event Action<RealtimeEnvelope, double>? MessageReceived;

    public void Start(Uri webSocketUri)
    {
        if (_loop != null) return;
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(webSocketUri, _cts.Token));
    }

    public async Task StopAsync()
    {
        if (_cts == null) return;
        _cts.Cancel();
        try { if (_loop != null) await _loop; } catch { /* chiusura */ }
        _cts.Dispose();
        _cts = null;
        _loop = null;
    }

    public void Send(string type, object? data) => SendLazy(() => RealtimeJson.Serialize(type, data));

    public void SendLazy(Func<string> payload)
    {
        if (IsConnected) _outbox?.Writer.TryWrite(payload);
    }

    private async Task RunAsync(Uri uri, CancellationToken ct)
    {
        int attempt = 0;
        while (!ct.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();
            socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(10);
            using var session = CancellationTokenSource.CreateLinkedTokenSource(ct);
            try
            {
                using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    connectTimeout.CancelAfter(TimeSpan.FromSeconds(5));
                    await socket.ConnectAsync(uri, connectTimeout.Token);
                }

                attempt = 0;
                _outbox = Channel.CreateBounded<Func<string>>(new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });
                IsConnected = true;
                Connected?.Invoke();

                var sending = SendLoopAsync(socket, _outbox.Reader, session.Token);
                await ReceiveLoopAsync(socket, session.Token);
                session.Cancel();
                await sending;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // rete assente o server spento: si riprova
            }
            catch (OperationCanceledException)
            {
                break;
            }
            finally
            {
                if (IsConnected)
                {
                    IsConnected = false;
                    _outbox?.Writer.TryComplete();
                    Disconnected?.Invoke();
                }
            }

            if (ct.IsCancellationRequested) break;
            try { await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(5000, 500 * Math.Pow(2, attempt++))), ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private static async Task SendLoopAsync(ClientWebSocket socket, ChannelReader<Func<string>> reader, CancellationToken ct)
    {
        try
        {
            await foreach (var payload in reader.ReadAllAsync(ct))
            {
                if (socket.State != WebSocketState.Open) break;
                await socket.SendAsync(Encoding.UTF8.GetBytes(payload()), WebSocketMessageType.Text, true, ct);
            }
        }
        catch (Exception) { /* connessione chiusa */ }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[32 * 1024];
        using var message = new MemoryStream();
        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            var result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close) break;
            message.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage) continue;

            double receivedAt = MonotonicClock.NowMs;
            var envelope = RealtimeJson.Parse(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
            message.SetLength(0);
            if (envelope != null) MessageReceived?.Invoke(envelope, receivedAt);
        }
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
