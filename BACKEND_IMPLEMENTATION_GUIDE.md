# 🎮 Implementazione Backend - Kick Player & Pull Cards

## ✅ Cosa è Stato Implementato

### 1. **Nuovo Progetto: CalvarinServer** (ASP.NET Core API)
- Server che ascolta i comandi di gioco
- Gestisce espulsioni di giocatori e richieste di carte

### 2. **GameController** (CalvarinServer/Controllers/GameController.cs)
Endpoint implementati:

| Metodo | Endpoint | Scopo |
|--------|----------|-------|
| `POST` | `/api/players/kick` | Espelli un giocatore |
| `GET` | `/api/players/{id}/cards` | Ottieni le carte di un giocatore |
| `GET` | `/api/players/{id}/commands` | Verifica comandi pendenti |
| `POST` | `/api/players/{id}/cards` | Ricevi le carte dal giocatore |
| `POST` | `/api/players/{id}/cards/request` | Richiedi le carte di un giocatore |
| `GET` | `/api/health` | Health check |

### 3. **Program.cs Aggiornato** (CalvarinServer/Program.cs)
```csharp
// Registrazione del servizio
builder.Services.AddSingleton<GameCommandService>();
```

### 4. **MauiProgram.cs Aggiornato** (calvarina/MauiProgram.cs)
```csharp
// Registrazione dei servizi client
builder.Services.AddSingleton<ApiClientService>();
builder.Services.AddSingleton<GameCommandHandler>();
builder.Services.AddSingleton<PlayerCommandListener>();
```

---

## 🚀 Come Avviare

### **1. Avvia il Server**
```bash
cd CalvarinServer
dotnet run
```
Il server ascolterà su `http://localhost:5000` (HTTP) o `https://localhost:5001` (HTTPS)

### **2. Aggiorna l'URL nel Client**
Modifica in `calvarina/MauiProgram.cs`:
```csharp
var apiConfig = new ApiConfig
{
	BaseUrl = "http://localhost:5000",  // ← Aggiorna con il tuo server
	TimeoutSeconds = 30,
	PollingIntervalMs = 2000
};
```

### **3. Avvia l'App MAUI**
```bash
cd calvarina
dotnet run -f net10.0-android  # per Android
```

---

## 📋 Flusso di Utilizzo

### **Scenario 1: Espellere un Giocatore**

#### Lato Admin/Server:
```bash
curl -X POST http://localhost:5000/api/players/kick \
  -H "Content-Type: application/json" \
  -d '{"player_id": 123}'
```

#### Lato Client (Telefono):
1. Il client fa polling a `/api/players/123/commands`
2. Riceve: `{ ShouldKick: true }`
3. Event `OnKickPlayerCommand` scatta
4. UI mostra: "Sei stato espulso!"

---

### **Scenario 2: Richiedere le Carte**

#### Lato Admin/Server:
```bash
curl -X POST http://localhost:5000/api/players/123/cards/request
```

#### Lato Client (Telefono):
1. Client fa polling a `/api/players/123/commands`
2. Riceve: `{ CardsRequested: true }`
3. Event `OnCardsRequested` scatta
4. Client legge carte dalle Preferences (SettingsService)
5. Client invia: `POST /api/players/123/cards` con la lista

#### Lato Admin/Server (Recupera Carte):
```bash
curl http://localhost:5000/api/players/123/cards
```
Risposta:
```json
{
  "success": true,
  "cards": [
	{ "id": "card_001", "name": "Carta A", "team": 1 },
	{ "id": "card_002", "name": "Carta B", "team": 2 }
  ]
}
```

---

## 🛠️ Utilizzo Programmatico

### **Nel Controller Admin (esempio)**
```csharp
[ApiController]
[Route("admin")]
public class AdminController : ControllerBase
{
	private readonly GameCommandService _commands;

	// Endpoint admin per espellere un giocatore
	[HttpPost("kick-player/{playerId}")]
	public IActionResult KickPlayer(int playerId)
	{
		_commands.KickPlayer(playerId);
		return Ok(new { message = "Player kicked" });
	}

	// Endpoint admin per ottenere le carte
	[HttpGet("player/{playerId}/cards")]
	public IActionResult GetPlayerCards(int playerId)
	{
		var cards = _commands.GetPlayerCards(playerId);
		return Ok(new { cards });
	}
}
```

### **Nel Client MAUI (Razor Page / Component)**
```csharp
@inject GameCommandHandler CommandHandler
@inject NavigationManager Nav

<div>
	<p>Stato: @status</p>
	<button @onclick="OnPlayerKicked">Test Kick</button>
</div>

@code {
	private string status = "Connesso";

	protected override void OnInitialized()
	{
		CommandHandler.SetCurrentPlayerId(MyPlayerId);

		CommandHandler.OnPlayerKicked += msg =>
		{
			status = msg;
			InvokeAsync(StateHasChanged);
		};

		CommandHandler.OnCardsProvided += cards =>
		{
			status = $"Fornite {cards.Count} carte";
			InvokeAsync(StateHasChanged);
		};
	}

	private void OnPlayerKicked()
	{
		// Test: simula un kick dal server
		CommandHandler.SimulateKickCommand(MyPlayerId);
	}
}
```

---

## 🔐 Considerazioni di Sicurezza

1. **Autenticazione**: Aggiungi JWT o Cookie auth
2. **Autorizzazione**: Solo admin può kickare giocatori
3. **Validazione**: Verifica che i giocatori esistono
4. **Rate Limiting**: Limita le richieste per evitare spam

Esempio con autenticazione:
```csharp
[Authorize(Roles = "Admin")]
[HttpPost("players/kick")]
public IActionResult KickPlayer([FromBody] KickPlayerRequest req)
{
	// ... solo admin
}
```

---

## 📡 Opzioni Avanzate

### **Usare SignalR per Real-Time (anziché Polling)**
Se vuoi notifiche istantanee invece del polling:

```csharp
builder.Services.AddSignalR();
app.MapHub<GameHub>("/hub/game");
```

Questo elimina il polling e notifica in real-time i client.

---

## ✅ Checklist di Completamento

- [x] Nuovo progetto CalvarinServer creato
- [x] GameCommandService implementato
- [x] GameController con tutti gli endpoint
- [x] MauiProgram.cs aggiornato con i servizi
- [x] Tutto compila senza errori
- [ ] Server avviato (`dotnet run` in CalvarinServer)
- [ ] Client aggiornato con l'URL corretto
- [ ] Test manuale: espellere un giocatore
- [ ] Test manuale: richiedere carte

---

## 🐛 Troubleshooting

**Errore**: "Connection refused"
- Assicurati che il server è in esecuzione
- Verifica l'URL in MauiProgram.cs

**Errore**: "HTTPS certificate"
- In sviluppo, usa `http://` invece di `https://`
- Oppure accetta il certificato auto-firmato

**Errore**: "Timeout durante il polling"
- Aumenta `TimeoutSeconds` in ApiConfig
- Verifica la connessione di rete

