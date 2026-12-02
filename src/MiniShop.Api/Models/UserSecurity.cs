namespace MiniShop.Api.Models;

public sealed class UserSecurity
{
    public int UserId { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public string? ProtectedTotpSecret { get; set; }
    public long? LastTotpStep { get; set; }
}
