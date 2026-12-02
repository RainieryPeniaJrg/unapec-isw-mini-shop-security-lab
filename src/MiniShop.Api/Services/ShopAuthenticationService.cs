using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniShop.Api.Data;
using MiniShop.Api.Models;

namespace MiniShop.Api.Services;

internal sealed class ShopAuthenticationService(
    ShopDbContext db,
    UserSecurityStore security,
    TotpEnrollment totp,
    ShopPasswordHasher passwordHasher,
    TimeProvider time,
    ILogger<ShopAuthenticationService> logger) : IShopAuthenticationService
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public async Task<User> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Username == request.Username, ct);
        if (user is null)
        {
            passwordHasher.SimulateVerification(request.Password);
            throw Reject();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var account = await security.Lock(user.Id, ct);
        var now = time.GetUtcNow();
        if (account.LockedUntil > now)
        {
            passwordHasher.SimulateVerification(request.Password);
            throw Reject();
        }

        if (account.LockedUntil.HasValue)
        {
            account.LockedUntil = null;
            account.FailedAttempts = 0;
        }

        // A concurrent login may have upgraded this account's hash before releasing its lock.
        await db.Entry(user).ReloadAsync(ct);
        var password = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (!ShopPasswordHasher.IsCurrent(user.PasswordHash))
        {
            passwordHasher.SimulateVerification(request.Password);
        }

        if (password == PasswordVerificationResult.Failed
            || account.ProtectedTotpSecret is null
            || request.Totp is null
            || !totp.TryVerify(account.ProtectedTotpSecret, request.Totp, now, out var step)
            || step <= account.LastTotpStep)
        {
            if (++account.FailedAttempts >= MaxFailures)
            {
                account.LockedUntil = now + LockDuration;
                logger.LogInformation("Account locked after repeated failed sign-ins; actor={Actor}", user.Id);
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            throw Reject();
        }

        account.FailedAttempts = 0;
        account.LastTotpStep = step;
        if (password == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return user;
    }

    private static ShopException Reject() => new(401, "Credenciales incorrectas.");
}
