namespace calvarina.Services.Game;

/// <summary>
/// Scelte locali dell'utente nel flusso di gioco, legate alla partita (GameId):
/// ha premuto "Procedi" dopo la carta squadra? ha chiuso la schermata dei risultati?
/// </summary>
public sealed class GameFlowState
{
    public int? CheckInConfirmedGameId { get; private set; }
    public int? ResultsClosedGameId { get; private set; }
    /// <summary>Motivo dell'ultima uscita forzata dal server (espulsione), da mostrare nella home.</summary>
    public string? ExitMessage { get; set; }

    public event Action? Changed;

    public void ConfirmCheckIn(int gameId)
    {
        CheckInConfirmedGameId = gameId;
        Changed?.Invoke();
    }

    public void CloseResults(int gameId)
    {
        ResultsClosedGameId = gameId;
        Changed?.Invoke();
    }
}
