namespace Cervantes.Services.Images.Models;

/// <summary>An image ready to store, or why the file can't be used. Exactly one of the two is set.</summary>
public record PreparedImage(byte[]? Content, string? Reason = null)
{
    public static PreparedImage Refused(string reason) => new(null, reason);
}
