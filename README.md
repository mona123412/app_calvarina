# Calvarina, app Android

App dei giocatori per le partite di softair, gratis e open source (GPL-3.0).

Il telefono si collega al server di Calvarina sulla stessa Wi-Fi, o all'hotspot di un telefono, e la partita parte
per tutti nello stesso istante. Modalità: Deathmatch, Cattura la bandiera, Dominio e Bomba.
Serve Android 7.0 o superiore, a 64 bit. L'NFC è facoltativo: senza si usano i codici numerici.

**Sito, guida e download:** https://mona123412.github.io/calvarina-sito/

Da sola l'app non basta: serve anche il server, che è in [calvarina_server](https://github.com/mona123412/calvarina_server).

Fatto dai Muddy Fighters, Vicenza.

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

Serve anche il repository del server, perché due progetti sono condivisi. Le cartelle devono stare così:

```
cartella/
├── calvarina_server/
└── app_calvarina_1.0/app_calvarina/
```

```bash
dotnet build calvarina/calvarina.csproj -c Release
```

L'APK esce firmato con la chiave di prova del tuo PC. Per distribuirlo serve una chiave propria, da tenere fuori dal
repository: si passa con `-p:CalvarinaFirma=percorso/firma.props` (vedi i commenti in `calvarina.csproj`).

## Licenza

GPL-3.0, vedi [LICENSE](LICENSE). Puoi usare, modificare e ridistribuire l'app; se distribuisci una versione modificata
devi pubblicarne il codice con la stessa licenza.
Le librerie usate sono elencate in [LICENZE-DI-TERZI.txt](LICENZE-DI-TERZI.txt), i suoni in [SUONI.md](SUONI.md).
