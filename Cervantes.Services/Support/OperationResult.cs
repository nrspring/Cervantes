namespace Cervantes.Services.Support;

/// <summary>Whether something was done, and if not, why, in words that can be shown to the user.</summary>
public record OperationResult(bool Succeeded, string? Reason = null)
{
    public static OperationResult Success() => new(true);

    public static OperationResult Refused(string reason) => new(false, reason);
}
