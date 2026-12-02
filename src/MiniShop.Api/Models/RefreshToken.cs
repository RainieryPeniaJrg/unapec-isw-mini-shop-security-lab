namespace MiniShop.Api.Models;

public sealed class RefreshToken
{
    public required string Hash { get; init; }
    public int UserId { get; init; }
    public Guid FamilyId { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
