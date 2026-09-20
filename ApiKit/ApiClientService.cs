using System.Net.Http.Json;
using System.Text.Json;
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

        public async Task<GameStatus?> GetStatusAsync()
        {
            try
            {
                return await _http.GetFromJsonAsync<GameStatus>("/api/status", JsonOpts);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return null;
            }
        }

        public async Task<List<Player>?> GetPlayersAsync()
        {
            try
            {
                var resp = await _http.GetFromJsonAsync<PlayersResponse>("/api/players", JsonOpts);
                return resp?.Players;
            }
            catch (Exception ex)
            {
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
                return new RegisterResult { Success = false, Error = ex.Message };
            }
        }

        public async Task<bool> ToggleReadyAsync(int playerId)
        {
            try
            {
                var req = new PlayerActionRequest { PlayerId = playerId };
                var resp = await _http.PostAsJsonAsync("/api/ready", req, JsonOpts);
                var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                return body?.Success ?? false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<bool> SendHeartbeatAsync(int playerId)
        {
            try
            {
                var req = new PlayerActionRequest { PlayerId = playerId };
                var resp = await _http.PostAsJsonAsync("/api/heartbeat", req, JsonOpts);
                var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                return body?.Success ?? false;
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
                var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                return body?.Success ?? false;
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

        public async Task<bool> ReportScoreAsync(int playerId, int amount)
        {
            try
            {
                var req = new ScoreRequest { PlayerId = playerId, Amount = amount };
                var resp = await _http.PostAsJsonAsync("/api/score", req, JsonOpts);
                var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                return body?.Success ?? false;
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
                var resp = await _http.PostAsJsonAsync("/api/dominio/claim", req, JsonOpts);
                var body = await resp.Content.ReadFromJsonAsync<ApiResponse>(JsonOpts);
                return body?.Success ?? false;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        public async Task<DefuseResponse> DefuseBombAsync(int playerId, string code)
        {
            var result = new DefuseResponse { Success = false, Reason = "not_active" };
            try
            {
                var req = new DefuseRequest { PlayerId = playerId, Code = code };
                var resp = await _http.PostAsJsonAsync("/api/bomb/defuse", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    result.Success = true;
                    return result;
                }
                try { result = await resp.Content.ReadFromJsonAsync<DefuseResponse>(JsonOpts) ?? result; }
                catch { }
                return result;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                result.Reason = "network";
                return result;
            }
        }

        public async Task<bool> EmergencyStopAsync()
        {
            try
            {
                await _http.PostAsync("/api/admin/stop", null);
                return true;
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
                await _http.PostAsync("/api/admin/results_ok", null);
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex);
                return false;
            }
        }

        // ── Card Management ──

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

        public async Task<FlagScanResponse?> ScanFlagAsync(int playerId, string cardId)
        {
            try
            {
                var req = new { player_id = playerId, card_id = cardId };
                var resp = await _http.PostAsJsonAsync("/api/flag/scan", req, JsonOpts);
                if (resp.IsSuccessStatusCode)
                {
                    return await resp.Content.ReadFromJsonAsync<FlagScanResponse>(JsonOpts);
                }
                return null;
            }
            catch (Exception ex)
            {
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
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        OnError?.Invoke(ex);
                    }

                    try
                    {
                        await Task.Delay(_config.PollingIntervalMs, token);
                    }
                    catch (TaskCanceledException) { break; }
                }
            }, token);
        }

        public void StopPolling()
        {
            _pollingCts?.Cancel();
            _pollingCts = null;
        }

        public void Dispose()
        {
            StopPolling();
            _http.Dispose();
        }
    }
}
