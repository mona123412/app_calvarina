# Calvarina — app telefono (Android)

App MAUI Blazor per i giocatori. Si collega all'app-server (`../../calvarina_server`).

## Progetti

| Progetto | Cosa fa |
|---|---|
| `calvarina` | L'app: pagine, servizi, integrazione Android (splash, blocco app, schermo acceso, suoni) |
| `Calvarina.Client` | Comunicazione con il server: WebSocket con riconnessione, orologio sincronizzato, sessione di gioco |
| `NfcKit` | Lettura carte NFC ed emulazione di carta (HCE) |
| `Calvarina.Contracts`, `Calvarina.Nfc.Protocol` | Condivisi con il server (stanno in `calvarina_server/src`) |

## Comportamento

- Schermo sempre acceso; "indietro" (tasto e gesto) disattivato; l'app viene **fissata** con il
  blocco app di Android, così home e app recenti non portano fuori. Si esce solo con "Esci dall'app".
  Su un telefono normale Android chiede conferma del blocco la prima volta; su telefoni del club
  configurati come *device owner* il blocco è totale.
- Suoni disattivabili dalle impostazioni, tranne i fischi di inizio e fine partita.
- "Telefono come carta NFC": l'emulazione resta attiva anche con l'app in background (servizio in
  primo piano con notifica, schermo tenuto acceso perché l'NFC funziona solo a schermo acceso).
- Flusso di gioco automatico: lobby → carta squadra (se serve) → pre-game → conto alla rovescia →
  gioco → risultati. Nessun pulsante per tornare indietro durante il flusso.

## Compilazione

```bash
dotnet build calvarina/calvarina.csproj -c Release
```
