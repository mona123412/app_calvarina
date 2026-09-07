namespace calvarina.Services
{
    public class GameState
    {
        public string Mode { get; set; } = "deathmatch";
        public int ModeInt { get; set; } = 1;
        public string TeamName { get; set; } = "Squadra 1";
        public int Score { get; set; } = 0;
        public int RemainingTimeSeconds { get; set; } = 0;
        public bool IsGameRunning { get; set; } = false;
        public int TotalTimeMinutes { get; set; } = 10;

        // Cattura Bandiera settings (sincronizzate dallo status del server)
        public bool NfcFlags { get; set; } = true;
        public int FlagTarget { get; set; } = 1;
        public int FlagsCaptured { get; set; }
        public bool StopOnFlag { get; set; }
        public bool EndOnAll { get; set; } = true;

        public event Action? OnChange;
        public event Action? OnTimeUp;

        private System.Timers.Timer? _timer;

        public void StartGame(int minutes)
        {
            TotalTimeMinutes = minutes;
            RemainingTimeSeconds = minutes * 60;
            Score = 0;
            StartTimerLoop();
        }

        public void StartGameFromRemainingSeconds(int seconds)
        {
            RemainingTimeSeconds = seconds > 0 ? seconds : 1;
            StartTimerLoop();
        }

        private void StartTimerLoop()
        {
            IsGameRunning = true;

            _timer?.Dispose();
            _timer = new System.Timers.Timer(1000);
            _timer.Elapsed += (s, e) =>
            {
                if (RemainingTimeSeconds > 0)
                {
                    RemainingTimeSeconds--;
                    OnChange?.Invoke();
                }
                else
                {
                    StopGame();
                    OnTimeUp?.Invoke();
                }
            };
            _timer.Start();
            OnChange?.Invoke();
        }

        public void StopGame()
        {
            IsGameRunning = false;
            _timer?.Stop();
            OnChange?.Invoke();
        }

        public void PauseTimer()
        {
            IsGameRunning = false;
            _timer?.Stop();
            OnChange?.Invoke();
        }

        public void ResumeTimer()
        {
            IsGameRunning = true;
            _timer?.Start();
            OnChange?.Invoke();
        }

        public void AddScore()
        {
            Score++;
            OnChange?.Invoke();
        }
    }
}
