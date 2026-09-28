using ApiKit;
using ApiKit.Models;
using calvarina.Services;

namespace calvarina.Services
{
    /// <summary>
    /// Gestisce i comandi di gioco ricevuti dal server:
    /// - Espulsione di un giocatore
    /// - Richiesta di prelevare le carte dal telefono
    /// </summary>
    public class GameCommandHandler
    {
        private readonly ApiClientService _api;
        private readonly SettingsService _settings;
        private int _currentPlayerId = 0;

        public event Action<string>? OnPlayerKicked;  // Giocatore è stato espulso
        public event Action<List<NfcCardDto>>? OnCardsProvided;  // Carte fornite al server

        public GameCommandHandler(ApiClientService api, SettingsService settings)
        {
            _api = api;
            _settings = settings;

            // Registra i listener per i comandi dal server
            _api.OnKickPlayerCommand += HandleKickPlayer;
            _api.OnCardsRequested += HandleCardsRequest;
        }

        /// <summary>
        /// Imposta l'ID del giocatore corrente (salva localmente).
        /// </summary>
        public void SetCurrentPlayerId(int playerId)
        {
            _currentPlayerId = playerId;
        }

        /// <summary>
        /// Gestisce il comando di espulsione ricevuto dal server.
        /// Se il giocatore corrente è quello espulso, notifica l'UI.
        /// </summary>
        private void HandleKickPlayer(int playerId)
        {
            if (playerId == _currentPlayerId)
            {
                OnPlayerKicked?.Invoke($"Sei stato espulso dalla partita!");
            }
        }

        /// <summary>
        /// Gestisce la richiesta del server di prelevare le carte.
        /// Legge le carte salvate nelle impostazioni e le fornisce.
        /// </summary>
        private void HandleCardsRequest(List<NfcCardDto> requestedCards)
        {
            // Recupera le carte salvate dal telefono
            var savedCards = _settings.GetCards();
            var cardsToSend = savedCards.Select(vc => new NfcCardDto
            {
                Id = vc.Id,
                Name = vc.Name,
                Team = vc.Team
            }).ToList();

            // Notifica che le carte sono state fornite
            OnCardsProvided?.Invoke(cardsToSend);

            System.Diagnostics.Debug.WriteLine($"[GameCommandHandler] Fornite {cardsToSend.Count} carte al server.");
        }

        /// <summary>
        /// Simula l'arrivo di un comando di espulsione (per test/demo).
        /// </summary>
        public void SimulateKickCommand(int playerId)
        {
            // Accede al metodo internal di ApiClientService
            var method = _api.GetType().GetMethod("TriggerKickPlayerCommand", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method?.Invoke(_api, new object[] { playerId });
        }

        /// <summary>
        /// Simula l'arrivo di una richiesta di carte (per test/demo).
        /// </summary>
        public void SimulateCardsRequest()
        {
            // Accede al metodo internal di ApiClientService
            var method = _api.GetType().GetMethod("TriggerCardsRequestCommand", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method?.Invoke(_api, new object[] { new List<NfcCardDto>() });
        }

        public void Dispose()
        {
            _api.OnKickPlayerCommand -= HandleKickPlayer;
            _api.OnCardsRequested -= HandleCardsRequest;
        }
    }
}
