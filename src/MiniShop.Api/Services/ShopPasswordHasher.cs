using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using MiniShop.Api.Models;
using BcryptAlgorithm = BCrypt.Net.BCrypt;

namespace MiniShop.Api.Services;

internal sealed class ShopPasswordHasher : IPasswordHasher<User>
{
    internal const int WorkFactor = 12;
    private const string Version = "bcrypt-sha384:";
    private readonly PasswordHasher<User> _legacy = new();
    private readonly string _dummyHash = BcryptAlgorithm.HashPassword(
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)), WorkFactor);

    // A fixed-length, domain-separated input preserves the full password beyond bcrypt's byte limit.
    private static string Prehash(string password) => Convert.ToBase64String(
        SHA384.HashData(Encoding.UTF8.GetBytes("LogicStore password v1\0" + password)));

    public string HashPassword(User user, string password) =>
        Version + BcryptAlgorithm.HashPassword(Prehash(password), WorkFactor);

    public static bool IsCurrent(string hash) => hash.StartsWith(Version, StringComparison.Ordinal);

    public void SimulateVerification(string password) => BcryptAlgorithm.Verify(Prehash(password), _dummyHash);

    public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
    {
        if (!IsCurrent(hashedPassword))
        {
            return _legacy.VerifyHashedPassword(user, hashedPassword, providedPassword) == PasswordVerificationResult.Failed
                ? PasswordVerificationResult.Failed : PasswordVerificationResult.SuccessRehashNeeded;
        }

        return BcryptAlgorithm.Verify(Prehash(providedPassword), hashedPassword[Version.Length..])
            ? PasswordVerificationResult.Success : PasswordVerificationResult.Failed;
    }
}
