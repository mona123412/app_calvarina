namespace ApiKit
{
    /// <summary>
    /// Tutti i parametri "modificabili" delle chiamate API in un unico posto.
    /// Modifica questi valori (o passali nel costruttore) quando cambiano
    /// indirizzo del server, nomi delle rotte o codice di autenticazione.
    /// </summary>
    public class ApiConfig
    {
        /// <summary>Indirizzo del dispositivo centrale (server), es. http://192.168.1.10:5000</summary>
        public string BaseUrl { get; set; } = "http://192.168.1.10:5000";

        /// <summary>Rotta usata per MANDARE dati al server (POST)</summary>
        public string SendEndpoint { get; set; } = "/api/data";

        /// <summary>Rotta usata per CHIEDERE se ci sono novità/comandi dal server (GET)</summary>
        public string ReceiveEndpoint { get; set; } = "/api/data";

        /// <summary>Eventuale codice/chiave di autenticazione (se il server la richiede)</summary>
        public string? ApiKey { get; set; } = null;

        /// <summary>Nome dell'header dove va messa la chiave, se serve (es. "X-Api-Key")</summary>
        public string ApiKeyHeaderName { get; set; } = "X-Api-Key";

        /// <summary>Ogni quanti millisecondi controllare se ci sono novità dal server</summary>
        public int PollingIntervalMs { get; set; } = 2000;

        /// <summary>Timeout per ogni chiamata, in secondi</summary>
        public int TimeoutSeconds { get; set; } = 10;
    }
}
