using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MiniShop.Api.Data;
using OtpNet;

namespace MiniShop.Api.Services;

internal sealed class TotpEnrollment(ShopDbContext db, UserSecurityStore security, IDataProtectionProvider protection)
{
    private readonly IDataProtector _protector = protection.CreateProtector("LogicStore.Totp.v1");

    public bool TryVerify(string protectedSecret, string code, DateTimeOffset now, out long step) =>
        new Totp(Base32Encoding.ToBytes(_protector.Unprotect(protectedSecret)))
            .VerifyTotp(now.UtcDateTime, code, out step);

    public async Task Enroll(string username, string destination, CancellationToken ct)
    {
        var userId = await db.Users.Where(user => user.Username == username)
            .Select(user => user.Id).SingleOrDefaultAsync(ct);
        if (userId == 0)
        {
            throw new InvalidOperationException("La cuenta indicada para el enrolamiento no existe.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var account = await security.Lock(userId, ct);
        if (account.ProtectedTotpSecret is not null)
        {
            throw new InvalidOperationException("La cuenta ya tiene un segundo factor.");
        }

        var secret = Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
        var label = Uri.EscapeDataString(username);
        var uri = $"otpauth://totp/LogicStore:{label}?secret={secret}&issuer=LogicStore";
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        var created = false;
        try
        {
            await using (var stream = new FileStream(destination, options))
            {
                created = true;
                await using var writer = new StreamWriter(stream);
                await writer.WriteLineAsync(uri.AsMemory(), ct);
            }

            account.ProtectedTotpSecret = _protector.Protect(secret);
            account.FailedAttempts = 0;
            account.LockedUntil = null;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            if (created)
            {
                File.Delete(destination);
            }

            throw;
        }
    }
}
