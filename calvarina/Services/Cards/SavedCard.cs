namespace calvarina.Services.Cards;

/// <summary>Carta letta dalle impostazioni del telefono (da far prelevare al server).</summary>
public sealed record SavedCard(string Uid, string Label, DateTime SavedAt);
