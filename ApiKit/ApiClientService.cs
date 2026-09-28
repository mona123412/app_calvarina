using System.Net.Http.Json;
using System.Text.Json;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using ApiKit.Models;

namespace ApiKit
{
    public class ApiClientService : IDisposable
    {
        private readonly HttpClient _http;
        private readonly ApiConfig _config;
        private CancellationTokenSource? _pollingCts;

        public event Action<GameStatus>? OnStatusReceived;
        public event Action<List<Player>>? OnPlayersReceived;
        public event Action<Exception>? OnError;
        public event Action? OnConnectionLost;

        // Player command events (kick & cards pull)
        public event Action<int>? OnKickPlayerCommand;
        public event Action<List<NfcCardDto>>? OnCardsRequested;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiClientService(ApiConfig config)
        {
            _config = config;
            _http = new HttpClient
            {
                BaseAddress = new Uri(config.BaseUrl),
                Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds)
            };
        }

        public void UpdateBaseUrl(string baseUrl)
        {
            _http.BaseAddress = new Uri(baseUrl);
        }

        [Conditional("DEBUG")]
        private static void DLog(string level, string method, string message)
        {
            Debug.WriteLine($"[{level}] {method} | {message}");
        }

        [Conditional("DEBUG")]
        private static void DError(string method, string message, Exception ex)
        {
            Debug.WriteLine($"[ERROR] {method} | {message} | EX: {ex.Message}");
        }

        public async Task<GameStatus?> GetStatusAsync()
        {
            LogDebug(nameof(GetStatusAsync), "request");
            try
            {
                var result = await _http.GetFromJsonAsync<GameStatus>("/api/status", JsonOpts);
                LogDebug(nameof(GetStatusAsync), result != null ? $"status={result.Status}, mode={result.Mode}, card_version={result.CardVersion}" : "NULL response");
                return result;
            }
            catch (Exception ex)
            {
                LogError(nameof(GetStatusAsync), "Exception", ex);
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<List<Player>?> GetPlayersAsync()
        {
            LogDebug(nameof(GetPlayersAsync), "request");
            try
            {
                var resp = await _http.GetFromJsonAsync<PlayersResponse>("/api/players", JsonOpts);
                var players = resp?.Players;
                LogDebug(nameof(GetPlayersAsync), $"players={players?.Count ?? 0}");
                return players;
            }
            catch (Exception ex)
            {
                LogError(nameof(GetPlayersAsync), "Exception", ex);
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<RegisterResult> RegisterAsync(string name, int team)
        {
            try
            {
                var req = new RegisterRequest { Name = name, Team = team };
                var resp = await _http.PostAsJsonAsync("/api/register", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadFromJsonAsync<RegisterResponse>(JsonOpts);
                    return new RegisterResult { Success = true, Id = body?.Id ?? 0 };
                }
                try
                {
                    var err = await resp.Content.ReadFromJsonAsync<RegisterErrResponse>(JsonOpts);
                    return new RegisterResult { Success = false, Error = err?.Error ?? "Registrazione rifiutata dal server." };
                }
                catch
                {
                    return new RegisterResult { Success = false, Error = "Registrazione rifiutata dal server." };
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return new RegisterResult { Success = false, Error = "Errore di connessione." };
            }
        }

        public async Task<bool> ToggleReadyAsync(int playerId)
        {
            try
            {
                var req = new PlayerActionRequest { PlayerId = playerId };
                var resp = await _http.PostAsJsonAsync("/api/ready", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                    return body?.Success ?? false;
                }
                return false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<bool> ReportScoreAsync(int playerId, int amount)
        {
            try
            {
                var req = new ScoreRequest { PlayerId = playerId, Amount = amount };
                var resp = await _http.PostAsJsonAsync("/api/score", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                    return body?.Success ?? false;
                }
                return false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<GameResultsResponse?> GetResultsAsync()
        {
            try
            {
                return await _http.GetFromJsonAsync<GameResultsResponse>("/api/results", JsonOpts);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<bool> ClaimDominioAsync(int playerId, int team)
        {
            try
            {
                var req = new ClaimDominioRequest { PlayerId = playerId, Team = team };
                var resp = await _http.PostAsJsonAsync("/api/dominio", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                    return body?.Success ?? false;
                }
                return false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<DefuseResponse> DefuseBombAsync(int playerId, string code)
        {
            try
            {
                var req = new DefuseRequest { PlayerId = playerId, Code = code };
                var resp = await _http.PostAsJsonAsync("/api/defuse", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    return await resp.Content.ReadFromJsonAsync<DefuseResponse>(JsonOpts);
                }
                return new DefuseResponse { Success = false, Reason = "not_active" };
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return new DefuseResponse { Success = false, Reason = "error" };
            }
        }

        public async Task<bool> EmergencyStopAsync()
        {
            try
            {
                var resp = await _http.PostAsJsonAsync("/api/admin/stop", new { });
                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<bool> ConfirmResultsOkAsync()
        {
            try
            {
                var resp = await _http.PostAsJsonAsync("/api/admin/results_ok", new { });
                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<bool> LeaveAsync(int playerId)
        {
            try
            {
                var req = new PlayerActionRequest { PlayerId = playerId };
                var resp = await _http.PostAsJsonAsync("/api/leave", req, JsonOpts);
                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<CardsResponse?> GetCardsAsync()
        {
            try
            {
                return await _http.GetFromJsonAsync<CardsResponse>("/api/admin/cards", JsonOpts);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<bool> ValidateNfcCardAsync(string uid, int team)
        {
            try
            {
                var req = new { uid, team };
                var resp = await _http.PostAsJsonAsync("/api/nfc/validate", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadFromJsonAsync<NfcValidateResponse>(JsonOpts);
                    return body?.Valid ?? false;
                }
                return false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<CardRegisterResponse?> RegisterScannedCardAsync(int playerId, string playerName, string uid)
        {
            LogDebug(nameof(RegisterScannedCardAsync), $"playerId={playerId}, uid={uid}");
            try
            {
                var req = new { player_id = playerId, player_name = playerName, uid = uid };
                var resp = await _http.PostAsJsonAsync("/api/cards/scan", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var result = await resp.Content.ReadFromJsonAsync<CardRegisterResponse>(JsonOpts);
                    LogDebug(nameof(RegisterScannedCardAsync), $"result: success={result?.Success}, msg={result?.Message}");
                    return result;
                }
                LogWarn(nameof(RegisterScannedCardAsync), $"HTTP {(int)resp.StatusCode}");
                return null;
            }
            catch (Exception ex)
            {
                LogError(nameof(RegisterScannedCardAsync), "Exception", ex);
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<PlayerValidateResponse?> ValidatePlayerAsync(int playerId)
        {
            LogDebug(nameof(ValidatePlayerAsync), $"playerId={playerId}");
            try
            {
                var req = new { player_id = playerId };
                var resp = await _http.PostAsJsonAsync("/api/player/validate", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    var result = await resp.Content.ReadFromJsonAsync<PlayerValidateResponse>(JsonOpts);
                    LogDebug(nameof(ValidatePlayerAsync), $"result: valid={result?.Valid}, name={result?.Name}");
                    return result;
                }
                LogWarn(nameof(ValidatePlayerAsync), $"HTTP {(int)resp.StatusCode}");
                return null;
            }
            catch (Exception ex)
            {
                LogError(nameof(ValidatePlayerAsync), "Exception", ex);
                OnError?.Invoke(ex);
                return null;
            }
        }

        public void StartPolling()
        {
            if (_pollingCts != null) return;
            _pollingCts = new CancellationTokenSource();
            var token = _pollingCts.Token;

            _ = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var status = await GetStatusAsync();
                        if (status != null)
                            OnStatusReceived?.Invoke(status);
                        else
                            OnConnectionLost?.Invoke();

                        var players = await GetPlayersAsync();
                        if (players != null)
                            OnPlayersReceived?.Invoke(players);

                        await Task.Delay(2000, token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        OnError?.Invoke(ex);
                        await Task.Delay(2000, token);
                    }
                }
            }, token);
        }

        public void StopPolling()
        {
            _pollingCts?.Cancel();
            _pollingCts?.Dispose();
            _pollingCts = null;
        }

        public async Task<bool> SendHeartbeatAsync(int playerId)
        {
            try
            {
                var req = new PlayerActionRequest { PlayerId = playerId };
                var resp = await _http.PostAsJsonAsync("/api/heartbeat", req, JsonOpts);
                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                var resp = await _http.GetAsync("/api/status");
                return resp.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<PlayerCardsResponse?> GetPlayerCardsAsync(int playerId)
        {
            try
            {
                var resp = await _http.GetAsync($"/api/players/{playerId}/cards");
                if (resp.IsSuccessStatusCode)
                {
                    return await resp.Content.ReadFromJsonAsync<PlayerCardsResponse>(JsonOpts);
                }
                return new PlayerCardsResponse { Success = false, Cards = new() };
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return new PlayerCardsResponse { Success = false, Cards = new() };
            }
        }

        public async Task<bool> SyncPlayerCardsAsync(int playerId, List<NfcCardDto> cards)
        {
            try
            {
                var req = new { player_id = playerId, cards = cards };
                var resp = await _http.PostAsJsonAsync("/api/cards/sync", req, JsonOpts);
                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        internal void TriggerKickPlayerCommand(int playerId)
        {
            OnKickPlayerCommand?.Invoke(playerId);
        }

        internal void TriggerCardsRequestCommand(List<NfcCardDto> cards)
        {
            OnCardsRequested?.Invoke(cards);
        }

        public void Dispose()
        {
            StopPolling();
            _http.Dispose();
        }

        // ── Debug helpers (zero overhead in Release via [Conditional]) ──

        [Conditional("DEBUG")]
        private static void LogDebug(string method, string message)
        {
            Debug.WriteLine($"[DEBUG] {method} | {message}");
        }

        [Conditional("DEBUG")]
        private static void LogWarn(string method, string message)
        {
            Debug.WriteLine($"[WARN]  {method} | {message}");
        }

        [Conditional("DEBUG")]
        private static void LogError(string method, string message, Exception? ex = null)
        {
            Debug.WriteLine($"[ERROR] {method} | {message}{(ex != null ? $" | EX: {ex.Message}" : "")}");
        }
    }
}