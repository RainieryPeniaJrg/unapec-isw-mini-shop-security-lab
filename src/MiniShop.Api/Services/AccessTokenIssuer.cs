using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using MiniShop.Api.Models;

namespace MiniShop.Api.Services;

public sealed class AccessTokenIssuer : IDisposable
{
    internal const string TokenType = "at+jwt";
    internal const int LifetimeSeconds = 15 * 60;
    private readonly RSA _rsa;
    private readonly RsaSecurityKey _signingKey;

    public AccessTokenIssuer(IConfiguration config)
    {
        Issuer = config["Jwt:Issuer"] ?? "LogicStore";
        Audience = config["Jwt:Audience"] ?? "LogicStore.Api";
        var pem = config["Jwt:PrivateKeyPem"]
            ?? File.ReadAllText(config["Jwt:PrivateKeyPath"]
                ?? throw new InvalidOperationException("Configure a private RSA signing key."));
        if (!PemEncoding.TryFind(pem, out var fields)
            || pem.AsSpan()[fields.Label] is not ("PRIVATE KEY" or "RSA PRIVATE KEY"))
        {
            throw new InvalidOperationException("Configure an RSA private key in PEM format.");
        }

        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            if (rsa.KeySize < 2048)
            {
                throw new InvalidOperationException("The RSA signing key must have at least 2048 bits.");
            }

            var keyId = Base64UrlEncoder.Encode(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()));
            _rsa = rsa;
            _signingKey = new RsaSecurityKey(rsa) { KeyId = keyId };
            VerificationKey = new RsaSecurityKey(rsa.ExportParameters(false)) { KeyId = keyId };
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }

    public string Issuer { get; }
    public string Audience { get; }
    public SecurityKey VerificationKey { get; }

    public string Issue(User user, DateTimeOffset now)
    {
        var handler = new JwtSecurityTokenHandler();
        return handler.CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            TokenType = TokenType,
            Subject = new ClaimsIdentity([
                new Claim("sub", user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim("unique_name", user.Username),
                new Claim("role", user.Role),
                new Claim("jti", Guid.NewGuid().ToString("N"))
            ]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.UtcDateTime.AddSeconds(LifetimeSeconds),
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256)
        });
    }

    public void Dispose() => _rsa.Dispose();
}
