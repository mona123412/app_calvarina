using ApiKit.Models;
using ApiKit.Services;
using Microsoft.AspNetCore.Mvc;

namespace CalvarinServer.Controllers
{
    [ApiController]
    [Route("api")]
    public class GameController : ControllerBase
    {
        private readonly GameCommandService _commandService;
        private readonly ILogger<GameController> _logger;

        public GameController(GameCommandService commandService, ILogger<GameController> logger)
        {
            _commandService = commandService;
            _logger = logger;
        }

        /// <summary>
        /// Espelle un giocatore dalla partita.
        /// Il giocatore riceverà il comando la prossima volta che fa il polling.
        /// </summary>
        [HttpPost("players/kick")]
        public IActionResult KickPlayer([FromBody] KickPlayerRequest req)
        {
            if (req?.PlayerId <= 0)
            {
                return BadRequest(new ApiResponse { Success = false });
            }

            _commandService.KickPlayer(req.PlayerId);
            _logger.LogInformation($"Kick command registered for player {req.PlayerId}");

            return Ok(new ApiResponse { Success = true });
        }

        /// <summary>
        /// Ottiene le carte salvate di un giocatore.
        /// </summary>
        [HttpGet("players/{playerId}/cards")]
        public IActionResult GetPlayerCards(int playerId)
        {
            if (playerId <= 0)
            {
                return BadRequest(new PlayerCardsResponse { Success = false, Cards = new() });
            }

            var cards = _commandService.GetPlayerCards(playerId);
            _logger.LogInformation($"Retrieved {cards.Count} cards for player {playerId}");

            return Ok(new PlayerCardsResponse { Success = true, Cards = cards });
        }

        /// <summary>
        /// Verifica se ci sono comandi pendenti per un giocatore.
        /// Ritorna i comandi e li rimuove dalla coda.
        /// </summary>
        [HttpGet("players/{playerId}/commands")]
        public IActionResult GetPendingCommands(int playerId)
        {
            if (playerId <= 0)
            {
                return BadRequest();
            }

            var state = _commandService.GetAndClearCommands(playerId);

            if (state != null)
            {
                _logger.LogInformation($"Pending commands for player {playerId}: kick={state.ShouldKick}, cardsRequested={state.CardsRequested}");
            }

            return Ok(state ?? new GameCommandService.PlayerCommandState { PlayerId = playerId });
        }

        /// <summary>
        /// Riceve le carte da un giocatore e le salva nel servizio.
        /// </summary>
        [HttpPost("players/{playerId}/cards")]
        public IActionResult ReceivePlayerCards(int playerId, [FromBody] List<NfcCardDto>? cards)
        {
            if (playerId <= 0)
            {
                return BadRequest(new ApiResponse { Success = false });
            }

            if (cards == null) cards = new();

            _commandService.SavePlayerCards(playerId, cards);
            _logger.LogInformation($"Received {cards.Count} cards from player {playerId}");

            return Ok(new ApiResponse { Success = true });
        }

        /// <summary>
        /// Richiede le carte a un giocatore.
        /// Il giocatore le invierà al successivo polling.
        /// </summary>
        [HttpPost("players/{playerId}/cards/request")]
        public IActionResult RequestPlayerCards(int playerId)
        {
            if (playerId <= 0)
            {
                return BadRequest(new ApiResponse { Success = false });
            }

            _commandService.RequestPlayerCards(playerId);
            _logger.LogInformation($"Cards request registered for player {playerId}");

            return Ok(new ApiResponse { Success = true });
        }

        /// <summary>
        /// Endpoint per admin: ottiene le carte salvate di un giocatore.
        /// Utilizzato dalla pagina web admin per visualizzare le carte scansionate.
        /// </summary>
        [HttpGet("admin/cards/player/{playerId}")]
        public IActionResult GetPlayerCardsAdmin(int playerId)
        {
            if (playerId <= 0)
            {
                return BadRequest(new { cards = new List<NfcCardDto>() });
            }

            var cards = _commandService.GetPlayerCards(playerId);
            _logger.LogInformation($"Admin retrieved {cards.Count} cards for player {playerId}");

            return Ok(new { cards });
        }

        /// <summary>
        /// Verifica lo stato della connessione del server (health check).
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { status = "ok", timestamp = DateTime.UtcNow });
        }
    }
}
