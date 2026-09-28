using System.Linq;
using System.Diagnostics;
using ApiKit;
using ApiKit.Models;
using calvarina.Models;
using calvarina.Services;

namespace calvarina.Services
{
    public class GameManagementService : IDisposable
    {
        private readonly ApiConfig _config;
        private readonly SettingsService _settings;
        private ApiClientService? _api;
        private System.Timers.Timer? _heartbeatTimer;

        public int PlayerId { get; private set; } = -1;
        public string PlayerName { get; private set; } = "";
        public int PlayerTeam { get; private set; }
        public bool IsConnected { get; private set; }
        public bool IsRegistered => PlayerId >= 0;

        public GameStatus? CurrentStatus { get; private set; }
        public List<Player> CurrentPlayers { get; private set; } = new();

        public event Action? OnStateChanged;
        public event Action<GameStatus>? OnStatusUpdated;
        public event Action<List<Player>>? OnPlayersUpdated;
        public event Action<string>? OnError;
        public event Action? OnDisconnected;
        public event Action? OnGameStarted;
        public event Action? OnResultsReady;

        private int _lastCardVersion = -1;
        private int _lastFetchCardsVersion = -1;

public GameManagementService(SettingsService settings)
    {
        _settings = settings;
        _config = new ApiConfig();
#if DEBUG
        DebugLog.Info(nameof(GameManagementService), "Initialized");
#endif
    }

    public async Task<bool> ConnectAsync(string serverIp)
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(ConnectAsync), $"serverIp={serverIp}");
#endif
        _api?.Dispose();
        _config.BaseUrl = BuildBaseUrl(serverIp);
        _api = new ApiClientService(_config);

        _api.OnStatusReceived += HandleStatus;
        _api.OnPlayersReceived += HandlePlayers;
        _api.OnError += HandleError;
        _api.OnConnectionLost += HandleConnectionLost;

        IsConnected = await _api.TestConnectionAsync();
#if DEBUG
        DebugLog.Info(nameof(ConnectAsync), $"TestConnectionAsync => {IsConnected}");
#endif
        OnStateChanged?.Invoke();

        // Try restore session first
        if (TryRestoreSession())
        {
#if DEBUG
            DebugLog.Info(nameof(ConnectAsync), $"TryRestoreSession => true (PlayerId={PlayerId})");
#endif
            // Validate saved player ID with server
            if (await ValidateSavedPlayerAsync())
            {
                _api.StartPolling();
                StartHeartbeat();
                OnStateChanged?.Invoke();
#if DEBUG
                DebugLog.Info(nameof(ConnectAsync), "Session restored and validated");
#endif
                return true;
            }
            // Invalid player ID, fall through to fresh registration
#if DEBUG
            DebugLog.Warn(nameof(ConnectAsync), "Session invalid, will need fresh registration");
#endif
        }
        else
        {
#if DEBUG
            DebugLog.Info(nameof(ConnectAsync), "TryRestoreSession => false, fresh registration needed");
#endif
        }

#if DEBUG
        DebugLog.Info(nameof(ConnectAsync), $"Returning IsConnected={IsConnected}");
#endif
        return IsConnected;
    }

        // Normalizza l'indirizzo immesso dall'utente in una URL base completa.
        // Se l'utente inserisce solo l'IP senza porta, usa la porta di default del server (5000).
        private static string BuildBaseUrl(string serverIp)
        {
            var ip = serverIp?.Trim() ?? "";

            if (ip.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                ip.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return ip;
            }

            // Ignora eventuale / finale
            ip = ip.TrimEnd('/');

            // Se contiene già una porta (es. 192.168.1.93:5000), non aggiungerne un'altra
            if (ip.Contains(':'))
            {
                return $"http://{ip}";
            }

            return $"http://{ip}:5000";
        }

        public async Task<RegisterResult> RegisterAsync(string name, int team)
        {
            var result = new RegisterResult { Success = false, Error = "Server non connesso." };
            if (_api == null) return result;

            result = await _api.RegisterAsync(name, team);
            if (result.Success)
            {
                PlayerId = result.Id;
                PlayerName = name;
                PlayerTeam = team;

                Preferences.Set("player_id", PlayerId);
                Preferences.Set("player_name", PlayerName);
                Preferences.Set("player_team", PlayerTeam);
                Preferences.Set("server_ip", _config.BaseUrl);

                _api.StartPolling();
                StartHeartbeat();
                OnStateChanged?.Invoke();
            }
            return result;
        }

        public bool TryRestoreSession()
        {
            var savedId = Preferences.Get("player_id", -1);
            var savedName = Preferences.Get("player_name", "");
            var savedTeam = Preferences.Get("player_team", 0);
            var savedIp = Preferences.Get("server_ip", "");

            if (savedId >= 0 && !string.IsNullOrEmpty(savedIp))
            {
                PlayerId = savedId;
                PlayerName = savedName;
                PlayerTeam = savedTeam;
                return true;
            }
            return false;
        }

        public async Task<bool> ReconnectAsync()
        {
            var savedIp = Preferences.Get("server_ip", "");
            if (string.IsNullOrEmpty(savedIp)) return false;

            return await ConnectAsync(savedIp);
        }

        private async Task<bool> ValidateSavedPlayerAsync()
        {
#if DEBUG
            using var _ = DebugLog.Scope(nameof(ValidateSavedPlayerAsync), $"PlayerId={PlayerId}");
#endif
            if (!IsRegistered || _api == null)
            {
#if DEBUG
                DebugLog.Warn(nameof(ValidateSavedPlayerAsync), "Not registered or API null");
#endif
                return false;
            }

            var result = await _api.ValidatePlayerAsync(PlayerId);
#if DEBUG
            DebugLog.Info(nameof(ValidateSavedPlayerAsync), $"ValidatePlayerAsync => valid={result?.Valid}, name={result?.Name}");
#endif
            if (result == null || !result.Valid)
            {
                // Player ID not valid on server, clear and re-register
#if DEBUG
                DebugLog.Warn(nameof(ValidateSavedPlayerAsync), "Player not valid on server, clearing preferences");
#endif
                Preferences.Remove("player_id");
                Preferences.Remove("player_name");
                Preferences.Remove("player_team");
                PlayerId = -1;
                PlayerName = "";
                PlayerTeam = 0;
                return false;
            }
            return true;
        }

        public async Task<bool> ToggleReadyAsync()
        {
            if (_api == null || !IsRegistered) return false;
            return await _api.ToggleReadyAsync(PlayerId);
        }

        public async Task<bool> ReportScoreAsync(int amount)
        {
            if (_api == null || !IsRegistered) return false;
            return await _api.ReportScoreAsync(PlayerId, amount);
        }

        public async Task<GameResultsResponse?> GetResultsAsync()
        {
            if (_api == null) return null;
            return await _api.GetResultsAsync();
        }

        public async Task<bool> ClaimDominioAsync(int team)
        {
            if (_api == null || !IsRegistered) return false;
            return await _api.ClaimDominioAsync(PlayerId, team);
        }

        public async Task<DefuseResponse> DefuseBombAsync(string code)
        {
            if (_api == null || !IsRegistered) return new DefuseResponse { Success = false, Reason = "not_connected" };
            return await _api.DefuseBombAsync(PlayerId, code);
        }

        public async Task<CardRegisterResponse?> RegisterScannedCardAsync(int playerId, string playerName, string uid)
        {
            if (_api == null || !IsRegistered) return null;
            return await _api.RegisterScannedCardAsync(playerId, playerName, uid);
        }

        public async Task<bool> EmergencyStopAsync()
        {
            if (_api == null) return false;
            return await _api.EmergencyStopAsync();
        }

        public async Task<bool> ConfirmResultsOkAsync()
        {
            if (_api == null) return false;
            return await _api.ConfirmResultsOkAsync();
        }

        public async Task LeaveAsync()
        {
            if (_api != null && IsRegistered)
            {
                try { await _api.LeaveAsync(PlayerId); } catch { }
            }

            StopHeartbeat();
            _api?.StopPolling();

            Preferences.Remove("player_id");
            Preferences.Remove("player_name");
            Preferences.Remove("player_team");

            PlayerId = -1;
            PlayerName = "";
            PlayerTeam = 0;
            CurrentStatus = null;
            CurrentPlayers.Clear();
            OnStateChanged?.Invoke();
        }

        private void StartHeartbeat()
        {
            StopHeartbeat();
            _heartbeatTimer = new System.Timers.Timer(_config.HeartbeatIntervalMs);
            _heartbeatTimer.Elapsed += async (s, e) =>
            {
                if (_api != null && IsRegistered)
                    await _api.SendHeartbeatAsync(PlayerId);
            };
            _heartbeatTimer.Start();
        }

        private void StopHeartbeat()
        {
            _heartbeatTimer?.Stop();
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;
        }

        private async void HandleStatus(GameStatus status)
        {
            CurrentStatus = status;
            OnStatusUpdated?.Invoke(status);

            // Sync cards if version changed
            if (status.CardVersion > 0 && status.CardVersion != _lastCardVersion)
            {
                _lastCardVersion = status.CardVersion;
                if (_api != null)
                {
                    try
                    {
                        var cardsResponse = await _api.GetCardsAsync();
                        if (cardsResponse?.Cards != null)
                        {
                            var virtualCards = cardsResponse.Cards.Select(c => new VirtualCard
                            {
                                Name = c.Name,
                                Id = c.Id,
                                Team = c.Team
                            }).ToList();
                            _settings.SaveCards(virtualCards);
                        }
                    }
                    catch { }
                }
            }

            // Sync local cards to server if requested
            if (status.FetchCardsVersion > 0 && status.FetchCardsVersion != _lastFetchCardsVersion)
            {
                _lastFetchCardsVersion = status.FetchCardsVersion;
                if (_api != null && PlayerId >= 0)
                {
                    try
                    {
                        var localCards = _settings.GetCards();
                        var dtos = localCards.Select(c => new NfcCardDto
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Team = c.Team
                        }).ToList();
                        
                        _ = _api.SyncPlayerCardsAsync(PlayerId, dtos);
                    }
                    catch { }
                }
            }

            if (status.Status == "in_game")
                OnGameStarted?.Invoke();
            else if (status.Status == "results")
                OnResultsReady?.Invoke();
        }

        private void HandlePlayers(List<Player> players)
        {
            CurrentPlayers = players;
            OnPlayersUpdated?.Invoke(players);
        }

        private void HandleError(Exception ex)
        {
            OnError?.Invoke(ex.Message);
        }

        private void HandleConnectionLost()
        {
            IsConnected = false;
            OnDisconnected?.Invoke();
            OnStateChanged?.Invoke();
        }

        public void Dispose()
        {
            StopHeartbeat();
            _api?.Dispose();
        }
    }
}
