namespace ApiKit.Models
{
    /// <summary>
    /// Esempio di "forma" del dato scambiato con il server.
    /// Modificalo/rinominalo/duplicalo in base a cosa dovete davvero
    /// mandare (es. PlayerAction, ScoreUpdate, SensorReading...).
    /// I nomi dei campi devono combaciare con quelli usati dal backend
    /// del tuo compagno (o essere mappati in fase di deserializzazione).
    /// </summary>
    public class GameData
    {
        public string? DeviceId { get; set; }
        public string? Tipo { get; set; }      // es. "azione", "stato", "punteggio"
        public string? Valore { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
