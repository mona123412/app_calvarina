using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Settings;
using FlagTypeKind = Calvarina.Contracts.Enums.FlagType;

namespace calvarina.Components.Shared;

/// <summary>Testi in italiano per i valori che arrivano dal server.</summary>
public static class Labels
{
    public static string Mode(GameMode mode) => mode switch
    {
        GameMode.Deathmatch => "Deathmatch",
        GameMode.CaptureFlag => "Cattura bandiera",
        GameMode.Domination => "Dominio",
        GameMode.Bomb => "Bomba",
        _ => mode.ToString()
    };

    public static string FlagType(FlagTypeKind type) => type switch
    {
        FlagTypeKind.Static => "statica",
        FlagTypeKind.Dynamic => "dinamica",
        FlagTypeKind.Scattered => "sparsa",
        _ => type.ToString()
    };

    public static IEnumerable<string> Describe(GameSettingsDto s)
    {
        yield return $"Durata: {s.DurationMinutes} minuti";
        switch (s.Mode)
        {
            case GameMode.CaptureFlag:
                yield return $"Bandiere {FlagType(s.CaptureFlag.FlagType)} con {(s.CaptureFlag.UseNfc ? "carte NFC" : "codici")}";
                if (s.CaptureFlag.StopOnCapture) yield return "La partita si ferma a ogni cattura";
                if (s.CaptureFlag.EndWhenAllCaptured) yield return "Finisce quando le bandiere sono finite";
                break;
            case GameMode.Domination:
                yield return s.Domination.Scoring == DominationScoring.Exponential
                    ? $"Punti esponenziali (raddoppio ogni {s.Domination.ExponentStepSeconds}s di possesso)"
                    : "Un punto per ogni secondo di possesso";
                if (s.Domination.DecayEnabled)
                    yield return $"Il punto torna libero {s.Domination.DecaySeconds}s dopo l'ultimo clic";
                break;
            case GameMode.Bomb:
                if (s.Bomb.Arm.Method != BombChallengeMethod.None) yield return "Per innescarla serve una prova sulla pagina di gioco";
                yield return s.Bomb.EndOnArm ? "La partita finisce all'innesco" : $"Esplosione {s.Bomb.FuseSeconds}s dopo l'innesco";
                break;
        }
    }

    public static string Reason(GameEndReason reason) => reason switch
    {
        GameEndReason.TimeUp => "Tempo scaduto",
        GameEndReason.AdminEnded => "Terminata dall'organizzatore",
        GameEndReason.EmergencyStop => "Arresto di emergenza",
        GameEndReason.AllFlagsCaptured => "Bandiere finite",
        GameEndReason.BombArmed => "Bomba innescata",
        GameEndReason.BombExploded => "Bomba esplosa",
        GameEndReason.BombDefused => "Bomba disinnescata",
        _ => reason.ToString()
    };

    public static string Time(double ms)
    {
        var total = (int)Math.Max(0, Math.Ceiling(ms / 1000));
        return total >= 3600
            ? $"{total / 3600}:{total % 3600 / 60:00}:{total % 60:00}"
            : $"{total / 60:00}:{total % 60:00}";
    }
}
