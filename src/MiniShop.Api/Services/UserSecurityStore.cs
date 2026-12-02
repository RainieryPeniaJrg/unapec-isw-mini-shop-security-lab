using Microsoft.EntityFrameworkCore;
using MiniShop.Api.Data;
using MiniShop.Api.Models;

namespace MiniShop.Api.Services;

public sealed class UserSecurityStore(ShopDbContext db)
{
    // Call under a transaction to serialize login, enrolment and refresh for this account.
    public async Task<UserSecurity> Lock(int userId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "UserSecurity" ("UserId", "FailedAttempts")
            VALUES ({userId}, 0)
            ON CONFLICT ("UserId") DO NOTHING
            """, ct);

        var records = await db.UserSecurity.FromSqlInterpolated($"""
            SELECT * FROM "UserSecurity" WHERE "UserId" = {userId} FOR UPDATE
            """).ToListAsync(ct);
        return records.Single();
    }
}
