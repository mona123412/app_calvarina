namespace ApiKit
{
    public class ApiConfig
    {
        public string BaseUrl { get; set; } = "http://192.168.4.1";

        public int PollingIntervalMs { get; set; } = 3000;
        public int HeartbeatIntervalMs { get; set; } = 5000;
        public int TimeoutSeconds { get; set; } = 5;
    }
}
