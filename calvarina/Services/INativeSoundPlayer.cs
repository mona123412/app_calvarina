namespace calvarina.Services
{
    /// <summary>
    /// Riproduce suoni tramite l'audio nativo della piattaforma.
    /// Necessario perché il WebView Android blocca l'autoplay (audio
    /// mp3 via JS non parte su molti telefoni quando non c'è un tap).
    /// </summary>
    public interface INativeSoundPlayer
    {
        /// <summary>Fischio di inizio partita (mp3).</summary>
        void PlayWhistleStart();

        /// <summary>Triplice fischio di fine partita (mp3).</summary>
        void PlayWhistleEnd();

        /// <summary>Suono bandiera catturata (bip nativi, es. via NFC senza gesto utente).</summary>
        void PlayFlagCaptured();
    }

    /// <summary>Implementazione "vuota" per piattaforme non Android.</summary>
    public sealed class NullNativeSoundPlayer : INativeSoundPlayer
    {
        public void PlayWhistleStart() { }
        public void PlayWhistleEnd() { }
        public void PlayFlagCaptured() { }
    }
}