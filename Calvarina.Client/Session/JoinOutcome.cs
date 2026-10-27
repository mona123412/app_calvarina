namespace Calvarina.Client.Session;

public sealed record JoinOutcome(bool Ok, string Error)
{
    public static readonly JoinOutcome Success = new(true, "");
    public static JoinOutcome Fail(string error) => new(false, error);
}
