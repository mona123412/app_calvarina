using Calvarina.Client.Session;
using Calvarina.Contracts.Enums;

namespace calvarina.Services.Game;

/// <summary>Decide in quale schermata deve stare il telefono in base allo stato della partita.</summary>
public static class FlowRoutes
{
    public const string Home = "/";
    public const string Lobby = "/lobby";
    public const string CheckIn = "/checkin";
    public const string PreGame = "/pregame";
    public const string Play = "/play";
    public const string EndGame = "/endgame";

    /// <summary>Schermate del flusso di gioco: si raggiungono solo automaticamente, mai a mano.</summary>
    public static readonly string[] FlowPages = { Lobby, CheckIn, PreGame, Play, EndGame };

    /// <summary>Schermata richiesta; null = il telefono non è nel server.</summary>
    public static string? For(GameSession session, GameFlowState flow, GameSignals signals)
    {
        var snapshot = session.Snapshot;
        if (!session.IsJoined || snapshot == null) return null;

        return snapshot.Phase switch
        {
            GamePhase.Lobby => Lobby,
            GamePhase.PreGame => NeedsCheckIn(session, flow) ? CheckIn : PreGame,
            // allo scoccare dell'istante di inizio il telefono passa al gioco da solo, senza aspettare il server
            GamePhase.Countdown => signals.HasLocallyStarted(snapshot) ? Play : PreGame,
            GamePhase.InGame => Play,
            GamePhase.Results => flow.ResultsClosedGameId == snapshot.GameId ? Lobby : EndGame,
            _ => Lobby
        };
    }

    private static bool NeedsCheckIn(GameSession session, GameFlowState flow) =>
        session.Snapshot!.TeamCheckInRequired && flow.CheckInConfirmedGameId != session.Snapshot.GameId;
}
