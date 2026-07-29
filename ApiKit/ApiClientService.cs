using System.Net.Http.Json;

namespace ApiKit
{
    /// <summary>
    /// Classe principale della libreria. Espone metodi semplici:
    /// - SendDataAsync(dato)      -> manda un dato al server
    /// - GetDataAsync&lt;T&gt;()        -> chiede un dato una tantum al server
    /// - StartListening()/Stop..  -> ascolto continuo di novità/comandi (polling)
    /// </summary>
    public class ApiClientService : IDisposable
    {
        private readonly HttpClient _http;
        private readonly ApiConfig _config;
        private CancellationTokenSource? _pollingCts;

        /// <summary>Evento scatenato ogni volta che arriva un nuovo dato/comando dal server</summary>
        public event Action<string>? OnDataReceived;

        /// <summary>Evento scatenato se una chiamata fallisce (utile per mostrare errori a video)</summary>
        public event Action<Exception>? OnError;

        public ApiClientService(ApiConfig config)
        {
            _config = config;
            _http = new HttpClient
            {
                BaseAddress = new Uri(config.BaseUrl),
                Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds)
            };

            if (!string.IsNullOrWhiteSpace(config.ApiKey))
                _http.DefaultRequestHeaders.Add(config.ApiKeyHeaderName, config.ApiKey);
        }

        /// <summary>
        /// Manda un dato al server. Basta chiamare questo metodo passando
        /// l'oggetto che vuoi inviare (es. new GameData { ... }).
        /// </summary>
        public async Task<bool> SendDataAsync<T>(T dato)
        {
            try
            {
                var response = await _http.PostAsJsonAsync(_config.SendEndpoint, dato);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        /// <summary>
        /// Chiede al server un dato specifico, una sola volta (non continuo).
        /// </summary>
        public async Task<T?> GetDataAsync<T>(string? endpointOverride = null)
        {
            try
            {
                var endpoint = endpointOverride ?? _config.ReceiveEndpoint;
                return await _http.GetFromJsonAsync<T>(endpoint);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return default;
            }
        }

        /// <summary>
        /// Avvia l'ascolto continuo: ogni PollingIntervalMs controlla il server
        /// e, se trova qualcosa di nuovo, scatena OnDataReceived.
        /// Chiamalo una volta all'avvio della pagina/app.
        /// </summary>
        public void StartListening()
        {
            if (_pollingCts != null) return; // già in ascolto

            _pollingCts = new CancellationTokenSource();
            var token = _pollingCts.Token;

            _ = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var raw = await _http.GetStringAsync(_config.ReceiveEndpoint, token);
                        if (!string.IsNullOrWhiteSpace(raw))
                            OnDataReceived?.Invoke(raw);
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        OnError?.Invoke(ex);
                    }

                    await Task.Delay(_config.PollingIntervalMs, token).ContinueWith(_ => { });
                }
            }, token);
        }

        /// <summary>Ferma l'ascolto continuo.</summary>
        public void StopListening()
        {
            _pollingCts?.Cancel();
            _pollingCts = null;
        }

        public void Dispose()
        {
            StopListening();
            _http.Dispose();
        }
    }
}
