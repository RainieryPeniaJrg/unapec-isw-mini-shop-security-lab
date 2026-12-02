using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniShop.Api.Data;
using MiniShop.Api.Models;

namespace MiniShop.Api.Services;

public sealed class ApiSessions
{
    private readonly ShopDbContext _db;
    private readonly UserSecurityStore _security;
    private readonly AccessTokenIssuer _issuer;
    private readonly TimeProvider _time;

    public ApiSessions(ShopDbContext db, UserSecurityStore security, AccessTokenIssuer issuer, TimeProvider time)
    {
        _db = db;
        _security = security;
        _issuer = issuer;
        _time = time;
    }

    public async Task<SessionResponse> Start(User user, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var response = Issue(user, Guid.NewGuid(), now, now.AddDays(7));
        await _db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<SessionResponse> Rotate(string token, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        var entry = await FindAndLock(token, ct) ?? throw Reject();
        var now = _time.GetUtcNow();
        if (entry.RevokedAt.HasValue || entry.ExpiresAt <= now)
        {
            throw Reject();
        }

        if (entry.ConsumedAt.HasValue)
        {
            await RevokeFamily(entry.FamilyId, now, ct);
            await transaction.CommitAsync(ct);
            throw Reject();
        }

        var user = await _db.Users.SingleAsync(x => x.Id == entry.UserId, ct);
        entry.ConsumedAt = now;
        var response = Issue(user, entry.FamilyId, now, entry.ExpiresAt);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    public async Task Revoke(string token, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        var entry = await FindAndLock(token, ct);
        if (entry is not null)
        {
            await RevokeFamily(entry.FamilyId, _time.GetUtcNow(), ct);
        }

        await transaction.CommitAsync(ct);
    }

    private async Task<RefreshToken?> FindAndLock(string token, CancellationToken ct)
    {
        var hash = Hash(token);
        var userId = await _db.RefreshTokens.Where(x => x.Hash == hash).Select(x => (int?)x.UserId).SingleOrDefaultAsync(ct);
        if (userId is null)
        {
            return null;
        }

        await _security.Lock(userId.Value, ct);
        return await _db.RefreshTokens.SingleOrDefaultAsync(x => x.Hash == hash, ct);
    }

    private Task RevokeFamily(Guid family, DateTimeOffset now, CancellationToken ct) =>
        _db.RefreshTokens.Where(x => x.FamilyId == family && x.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, now), ct);

    private SessionResponse Issue(User user, Guid family, DateTimeOffset now, DateTimeOffset expiresAt)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        _db.RefreshTokens.Add(new RefreshToken
        {
            Hash = Hash(token), UserId = user.Id, FamilyId = family, ExpiresAt = expiresAt
        });
        return new SessionResponse(_issuer.Issue(user, now), token, AccessTokenIssuer.LifetimeSeconds,
            new UserResponse(user.Id, user.Username, user.Role));
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token)));
    private static ShopException Reject() => new(401, "Sesión inválida.");
}
