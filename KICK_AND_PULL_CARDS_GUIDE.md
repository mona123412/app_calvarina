# Guida Integrazione: Kick Player & Pull Cards

## Panoramica
Questo sistema permette al server di:
1. **Espellere un giocatore** (kick)
2. **Richiedere le carte salvate** nel telefono di un giocatore

Il telefono rimane in ascolto e risponde automaticamente agli ordini del server.

---

## Componenti Implementati

### Lato Client (MAUI - calvarina)

#### 1. `GameCommandHandler` (calvarina/Services/GameCommandHandler.cs)
- Gestisce i comandi ricevuti dal server
- Eventi:
  - `OnPlayerKicked`: Scattato quando il giocatore corrente è stato espulso
  - `OnCardsProvided`: Scattato quando le carte sono fornite al server
- Legge automaticamente le carte dalle **Preferences** tramite `SettingsService`

**Uso:**
```csharp
var handler = new GameCommandHandler(_api, _settings);
handler.SetCurrentPlayerId(playerId);
handler.OnPlayerKicked += msg => MainThread.BeginInvokeOnMainThread(() => 
	DisplayAlert("Expulso", msg, "OK")
);
```

#### 2. `PlayerCommandListener` (calvarina/Services/PlayerCommandListener.cs)
- Servizio di ascolto continuo per comandi dal server
- Metodi:
  - `StartListening()`: Avvia il polling/ascolto
  - `StopListening()`: Ferma l'ascolto
  - `ProvideSavedCards()`: Ritorna le carte salvate

---

### Lato Server/API (ApiKit)

#### 1. `GameCommandService` (ApiKit/Services/GameCommandService.cs)
- Gestisce i comandi in sospeso per i giocatori
- Metodi principali:
  - `KickPlayer(int playerId)`: Ordina l'espulsione
  - `RequestPlayerCards(int playerId)`: Richiede le carte
  - `GetAndClearCommands(int playerId)`: Recupera comandi e li resetta
  - `SavePlayerCards(int playerId, cards)`: Salva carte ricevute

#### 2. Nuovi Metodi in `ApiClientService` (ApiKit/ApiClientService.cs)
```csharp
// Invia ordine di espulsione al server
public async Task<bool> KickPlayerAsync(int playerId)

// Recupera le carte di un giocatore dal server
public async Task<PlayerCardsResponse?> GetPlayerCardsAsync(int playerId)
```

#### 3. Nuovi Modelli (ApiKit/Models/)
- `KickPlayerRequest`: Richiesta di espulsione
- `PlayerCardsResponse`: Risposta con carte

---

## Flusso di Esecuzione

### Scenario 1: Espulsione Giocatore

```
[Server/Admin UI]
  ↓
[kickPlayer(id)]
  ↓
[Chiama GameCommandService.KickPlayer(id)]
  ↓
[Memorizza comando in sospeso]
  ↓
[Client Polling → /api/players/{id}/commands]
  ↓
[Server Risponde: ShouldKick = true]
  ↓
[Client Riceve → OnKickPlayerCommand event]
  ↓
[GameCommandHandler.HandleKickPlayer()]
  ↓
[OnPlayerKicked?.Invoke() → UI notificata]
```

### Scenario 2: Richiesta Carte

```
[Server]
  ↓
[Chiama GameCommandService.RequestPlayerCards(id)]
  ↓
[Client Polling → /api/players/{id}/cards]
  ↓
[Client Legge Preferences (SettingsService.GetCards())]
  ↓
[Client Invia POST /api/players/{id}/cards con lista carte]
  ↓
[Server Salva carte con GameCommandService.SavePlayerCards()]
  ↓
[Amministratore recupera con GameCommandService.GetPlayerCards(id)]
```

---

## Integrazione negli Endpoint Existenti

Se stai costruendo un backend ASP.NET Core, ecco l'esempio:

```csharp
[ApiController]
[Route("api")]
public class GameController : ControllerBase
{
	private readonly GameCommandService _commandService;

	public GameController(GameCommandService commandService)
	{
		_commandService = commandService;
	}

	// Endpoint per espellere un giocatore
	[HttpPost("players/kick")]
	public IActionResult KickPlayer([FromBody] KickPlayerRequest req)
	{
		_commandService.KickPlayer(req.PlayerId);
		return Ok(new ApiResponse { Success = true });
	}

	// Endpoint per ottenere le carte di un giocatore
	[HttpGet("players/{playerId}/cards")]
	public IActionResult GetPlayerCards(int playerId)
	{
		var cards = _commandService.GetPlayerCards(playerId);
		return Ok(new PlayerCardsResponse 
		{ 
			Success = true, 
			Cards = cards 
		});
	}

	// Endpoint per controllare i comandi pendenti
	[HttpGet("players/{playerId}/commands")]
	public IActionResult GetPendingCommands(int playerId)
	{
		var commands = _commandService.GetAndClearCommands(playerId);
		return Ok(commands ?? new());
	}
}
```

---

## Esempio di Utilizzo Completo nel MAUI

```csharp
// Nella pagina principale o MainViewModel
public partial class GamePage : ContentPage
{
	private ApiClientService _api;
	private SettingsService _settings;
	private GameCommandHandler _commandHandler;

	public GamePage()
	{
		InitializeComponent();

		_api = App.Current?.Handler?.MauiContext?.Services.GetService<ApiClientService>();
		_settings = App.Current?.Handler?.MauiContext?.Services.GetService<SettingsService>();

		_commandHandler = new GameCommandHandler(_api, _settings);
		_commandHandler.SetCurrentPlayerId(MyPlayerId); // Imposta il tuo ID

		// Sottoscrivi gli eventi
		_commandHandler.OnPlayerKicked += async msg => 
			await DisplayAlert("Espulsione", msg, "OK");

		_commandHandler.OnCardsProvided += cards => 
			System.Diagnostics.Debug.WriteLine($"Carte fornite: {cards.Count}");
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		// Avvia l'ascolto dei comandi dal server
		// (opzionale se già fatto altrove)
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_commandHandler?.Dispose();
	}
}
```

---

## Considerazioni di Sicurezza

1. **Validazione Autorizzazione**: Verifica sempre che chi richiede il kick o le carte sia autorizzato (admin/moderatore)
2. **Escape Input**: In JS, usa `esc()` per evitare XSS
3. **Rate Limiting**: Limita il numero di richieste per prevenire spam
4. **Autenticazione**: Usa token JWT o session per verificare l'identità del client

---

## Note di Implementazione

- Le carte sono salvate in **MAUI Preferences** tramite `SettingsService.GetCards()`
- Il polling avviene automaticamente nel `ApiClientService` ogni 2-3 secondi
- I comandi rimangono in sospeso finché non sono consumati da `GetAndClearCommands()`
- Per **real-time puro**, considera di usare **SignalR** al posto del polling

