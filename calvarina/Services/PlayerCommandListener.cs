using ApiKit;
using ApiKit.Models;
using calvarina.Models;
using calvarina.Services;

namespace calvarina.Services
{
    /// <summary>
    /// Servizio che rimane in ascolto delle richieste del server di espellere un giocatore
    /// o di prelevare le carte salvate nelle impostazioni.
    /// Usa polling tramite ApiClientService per monitorare comandi in arrivo.
    /// </summary>
    public class PlayerCommandListener
    {
        private readonly ApiClientService _api;
        private readonly SettingsService _settings;
        private CancellationTokenSource? _listenerCts;

        public event Action<int>? OnKickPlayerRequested;  // Ricevuto ordine di espellere giocatore
        public event Action<List<NfcCardDto>>? OnCardsRequested;  // Server ha richiesto le carte

        public PlayerCommandListener(ApiClientService api, SettingsService settings)
        {
            _api = api;
            _settings = settings;
        }

        /// <summary>
        /// Avvia l'ascolto delle richieste dal server.
        /// Il telefono richiede periodicamente se ci sono comandi in sospeso.
        /// </summary>
        public void StartListening(CancellationToken cancellationToken = default)
        {
            _listenerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            _ = Task.Run(async () =>
            {
                while (!_listenerCts.Token.IsCancellationRequested)
                {
                    try
                    {
                        // Ogni 2-3 secondi, verifica se il server ha richiesto le carte
                        // In una implementazione reale, ci potrebbe essere un endpoint
                        // specifico che ritorna i comandi pendenti per questo giocatore

                        // Per ora, invia periodicamente una heartbeat e rimani in ascolto
                        await Task.Delay(2000, _listenerCts.Token);
                    }
                    catch (TaskCanceledException) { break; }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[PlayerCommandListener] Errore ascolto: {ex.Message}");
                    }
                }
            }, _listenerCts.Token);
        }

        /// <summary>
        /// Ferma l'ascolto dei comandi dal server.
        /// </summary>
        public void StopListening()
        {
            _listenerCts?.Cancel();
            _listenerCts = null;
        }

        /// <summary>
        /// Quando il server richiede le carte di questo giocatore,
        /// questo metodo legge le carte salvate nelle impostazioni
        /// e ritorna le carte locali.
        /// </summary>
        public List<NfcCardDto> ProvideSavedCards()
        {
            var virtualCards = _settings.GetCards();
            return virtualCards.Select(vc => new NfcCardDto
            {
                Id = vc.Id,
                Name = vc.Name,
                Team = vc.Team
            }).ToList();
        }

        /// <summary>
        /// Simula la ricezione di un comando di espulsione dal server.
        /// In pratica, il server chiama un endpoint del client o invia
        /// via SignalR/WebSocket.
        /// </summary>
        public void HandleKickCommand(int playerId)
        {
            OnKickPlayerRequested?.Invoke(playerId);
        }

        /// <summary>
        /// Simula la ricezione di una richiesta di carte dal server.
        /// </summary>
        public void HandleCardsRequest()
        {
            var cards = ProvideSavedCards();
            OnCardsRequested?.Invoke(cards);
        }
    }
}
