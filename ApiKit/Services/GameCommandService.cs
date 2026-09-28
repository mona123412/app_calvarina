using ApiKit.Models;

namespace ApiKit.Services
{
    /// <summary>
    /// Servizio che gestisce i comandi di gioco lato server:
    /// - Espulsione di giocatori
    /// - Richiesta delle carte da un giocatore
    /// Fornisce metodi per interagire con i client connessi.
    /// </summary>
    public class GameCommandService
    {
        private readonly Dictionary<int, PlayerCommandState> _playerCommands = new();

        public class PlayerCommandState
        {
            public int PlayerId { get; set; }
            public bool ShouldKick { get; set; }
            public bool CardsRequested { get; set; }
            public List<NfcCardDto> ReceivedCards { get; set; } = new();
        }

        /// <summary>
        /// Registra l'ordine di espellere un giocatore.
        /// Il giocatore riceverà il comando la prossima volta che fa il polling.
        /// </summary>
        public void KickPlayer(int playerId)
        {
            if (!_playerCommands.ContainsKey(playerId))
            {
                _playerCommands[playerId] = new PlayerCommandState { PlayerId = playerId };
            }
            _playerCommands[playerId].ShouldKick = true;
        }

        /// <summary>
        /// Richiede le carte a un giocatore.
        /// Il giocatore invierà le sue carte salvate la prossima volta che fa il polling.
        /// </summary>
        public void RequestPlayerCards(int playerId)
        {
            if (!_playerCommands.ContainsKey(playerId))
            {
                _playerCommands[playerId] = new PlayerCommandState { PlayerId = playerId };
            }
            _playerCommands[playerId].CardsRequested = true;
        }

        /// <summary>
        /// Recupera lo stato dei comandi per un giocatore e li resetta.
        /// </summary>
        public PlayerCommandState? GetAndClearCommands(int playerId)
        {
            if (_playerCommands.TryGetValue(playerId, out var state))
            {
                _playerCommands.Remove(playerId);
                return state;
            }
            return null;
        }

        /// <summary>
        /// Salva le carte ricevute da un giocatore.
        /// </summary>
        public void SavePlayerCards(int playerId, List<NfcCardDto> cards)
        {
            if (!_playerCommands.ContainsKey(playerId))
            {
                _playerCommands[playerId] = new PlayerCommandState { PlayerId = playerId };
            }
            _playerCommands[playerId].ReceivedCards = cards ?? new();
        }

        /// <summary>
        /// Recupera le carte ricevute da un giocatore.
        /// </summary>
        public List<NfcCardDto> GetPlayerCards(int playerId)
        {
            if (_playerCommands.TryGetValue(playerId, out var state))
            {
                return state.ReceivedCards;
            }
            return new();
        }

        /// <summary>
        /// Verifica se un giocatore ha comandi in sospeso.
        /// </summary>
        public bool HasPendingCommands(int playerId)
        {
            if (_playerCommands.TryGetValue(playerId, out var state))
            {
                return state.ShouldKick || state.CardsRequested;
            }
            return false;
        }

        /// <summary>
        /// Pulisce lo stato di tutti i giocatori.
        /// </summary>
        public void ClearAll()
        {
            _playerCommands.Clear();
        }
    }
}
