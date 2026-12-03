using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniShop.Api.Data;
using MiniShop.Api.Models;
using MiniShop.Api.Services;
using Xunit;

namespace MiniShop.Api.Tests;

[Trait("Category", "Integration")]
public sealed class BlueTeamTests
{
    [Fact]
    public async Task SearchMatchesLiteralTextAndRejectsExcessiveInput()
    {
        await using var lab = new RunningLab();
        using var seller = await lab.Start();
        await LabHttp.Bearer(seller, lab.Factory, "vendedor-lab", "LabSeller2026!");
        const string name = "Pack d'été al 50%";
        using var created = await seller.PostAsJsonAsync("/api/products", new ProductRequest(name, "Prueba", 100));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var result = await seller.GetFromJsonAsync<ProductResponse[]>("/api/products/search?q=" + Uri.EscapeDataString(name));
        Assert.Equal(name, Assert.Single(result!).Name);
        Assert.Empty((await seller.GetFromJsonAsync<ProductResponse[]>("/api/products/search?q=producto-desconocido"))!);
        Assert.Equal(HttpStatusCode.BadRequest, (await seller.GetAsync("/api/products/search?q=" + new string('a', 121))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await seller.GetAsync("/Products/Index?q=%0Atexto")).StatusCode);
        var markup = await seller.GetStringAsync("/Products?q=" + Uri.EscapeDataString("<em>texto</em>"));
        Assert.Contains("value=\"&lt;em&gt;texto&lt;/em&gt;\"", markup);
        Assert.Equal(HttpStatusCode.OK, (await seller.GetAsync("/api/health")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await seller.DeleteAsync(created.Headers.Location)).StatusCode);
    }

    [Fact]
    public async Task CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders()
    {
        await using var lab = new RunningLab();
        using var browser = await lab.Start();
        using var api = lab.Factory.NewClient();
        await LabHttp.Bearer(api, lab.Factory, "cliente-b", "LabClienteB2026!");
        const string comment = "<em>Texto de prueba</em>";
        using var posted = await api.PostAsJsonAsync("/api/products/1/comments", new CommentRequest(comment));
        Assert.Equal(HttpStatusCode.Created, posted.StatusCode);
        using var page = await browser.GetAsync("/Products/Details/1");
        var markup = await page.Content.ReadAsStringAsync();
        Assert.Contains("&lt;em&gt;Texto de prueba&lt;/em&gt;", markup);
        Assert.DoesNotContain(comment, markup);
        var csp = Assert.Single(page.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'none'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Equal("DENY", Assert.Single(page.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("nosniff", Assert.Single(page.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(page.Headers.Contains("Strict-Transport-Security"));
        Assert.True(page.Headers.CacheControl?.NoStore);

        var totp = await lab.Factory.Enroll("cliente-a");
        using var login = await LabHttp.Cookie(browser, "cliente-a", "LabClienteA2026!", totp.ComputeTotp(lab.Factory.Clock.GetUtcNow().UtcDateTime));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-LogicStore.Session="));
        foreach (var flag in new[] { "httponly", "secure", "samesite=strict", "path=/" })
        {
            Assert.Contains(flag, cookie, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/Account/Profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync("/api/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/products/1/comments", new CommentRequest("Sin token CSRF"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/lab/collect")).StatusCode);
    }

    [Fact]
    public async Task OwnersAndRolePoliciesCoverReadsWritesAndCheckout()
    {
        await using var lab = new RunningLab();
        using var customer = await lab.Start();
        using var admin = lab.Factory.NewClient();
        using var seller = lab.Factory.NewClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await customer.GetAsync("/api/admin")).StatusCode);
        await LabHttp.Bearer(customer, lab.Factory);
        await LabHttp.Bearer(admin, lab.Factory, "admin-lab", "LabAdmin2026!");
        await LabHttp.Bearer(seller, lab.Factory, "vendedor-lab", "LabSeller2026!");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.GetAsync("/api/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/cart/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.GetAsync("/api/orders/me")).StatusCode);

        HttpResponseMessage[] responses =
        [
            await customer.GetAsync("/api/cart/2"),
            await customer.PostAsJsonAsync("/api/cart/2/items", new AddItemRequest(1, 2)),
            await customer.PutAsJsonAsync("/api/cart/2/items/2", new QuantityRequest(4)),
            await customer.DeleteAsync("/api/cart/2/items/2"),
            await customer.GetAsync("/api/orders/2"),
            await customer.GetAsync("/Orders/Details/2"),
            await customer.PutAsJsonAsync("/api/orders/2", new QuantityRequest(4)),
            await customer.PostAsJsonAsync("/api/orders", new CheckoutRequest(2))
        ];
        foreach (var response in responses)
        {
            using (response)
            {
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await customer.PutAsJsonAsync("/api/cart/1/items/1", new QuantityRequest(100))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await customer.PutAsJsonAsync("/api/cart/1/items/1", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await customer.PutAsJsonAsync("/api/cart/1/items/1", new QuantityRequest(3))).StatusCode);
        using var checkout = await customer.PostAsJsonAsync("/api/orders", new CheckoutRequest(1));
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);
        var order = await checkout.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(3, Assert.Single(order!.Items).Quantity);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync(checkout.Headers.Location)).StatusCode);
        var ownCart = await customer.GetFromJsonAsync<CartResponse>("/api/cart/me");
        Assert.Empty(ownCart!.Items);

        using var product = await admin.PostAsJsonAsync("/api/products", new ProductRequest("De admin", null, 100));
        Assert.Equal(HttpStatusCode.Created, product.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.PutAsJsonAsync(product.Headers.Location, new ProductRequest("Edición", null, 100))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await seller.DeleteAsync(product.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(product.Headers.Location)).StatusCode);
    }

    [Fact]
    public async Task LoginIsUniformAndLocksOnTheFifthFailure()
    {
        await using var lab = new RunningLab();
        using var api = await lab.Start();
        var totp = await lab.Factory.Enroll("cliente-a");
        var now = lab.Factory.Clock.GetUtcNow();
        using var unknown = await LabHttp.SignIn(api, "cuenta-desconocida", "Incorrecta!", null);
        using var wrong = await LabHttp.SignIn(api, "cliente-a", "Incorrecta!", null);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(unknown.StatusCode, wrong.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await wrong.Content.ReadAsStringAsync());
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LabHttp.SignIn(api, "cliente-a", "LabClienteA2026!", null)).StatusCode);
        }

        await using var scope = lab.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var state = await db.UserSecurity.AsNoTracking().SingleAsync();
        Assert.Equal(5, state.FailedAttempts);
        Assert.Equal(now.AddMinutes(15).ToUnixTimeSeconds(), state.LockedUntil!.Value.ToUnixTimeSeconds());
        Assert.Equal(HttpStatusCode.Unauthorized, (await LabHttp.SignIn(api, "cliente-a", "LabClienteA2026!", totp.ComputeTotp(now.UtcDateTime))).StatusCode);
        lab.Factory.Clock.Advance(TimeSpan.FromMinutes(16));
        var code = totp.ComputeTotp(lab.Factory.Clock.GetUtcNow().UtcDateTime);
        Assert.Equal(HttpStatusCode.OK, (await LabHttp.SignIn(api, "cliente-a", "LabClienteA2026!", code)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LabHttp.SignIn(api, "cliente-a", "LabClienteA2026!", code)).StatusCode);
        var hash = await db.Users.Where(user => user.Username == "cliente-a").Select(user => user.PasswordHash).SingleAsync();
        Assert.StartsWith("bcrypt-sha384:$2", hash);
        Assert.Equal("12", hash.Split('$')[2]);
        Assert.NotNull(state.ProtectedTotpSecret);
        Assert.DoesNotContain("otpauth", state.ProtectedTotpSecret);
    }

    [Fact]
    public async Task LoginMigratesLegacyHashOnlyAfterBothFactors()
    {
        await using var lab = new RunningLab();
        using var api = await lab.Start();
        var totp = await lab.Factory.Enroll("cliente-a");
        await using var scope = lab.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var user = await db.Users.SingleAsync(user => user.Username == "cliente-a");
        var legacy = new Microsoft.AspNetCore.Identity.PasswordHasher<User>().HashPassword(user, "LabClienteA2026!");
        user.PasswordHash = legacy;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await LabHttp.SignIn(api, user.Username, "LabClienteA2026!", null)).StatusCode);
        await db.Entry(user).ReloadAsync();
        Assert.Equal(legacy, user.PasswordHash);
        var code = totp.ComputeTotp(lab.Factory.Clock.GetUtcNow().UtcDateTime);
        Assert.Equal(HttpStatusCode.OK, (await LabHttp.SignIn(api, user.Username, "LabClienteA2026!", code)).StatusCode);
        await db.Entry(user).ReloadAsync();
        Assert.StartsWith("bcrypt-sha384:$2", user.PasswordHash);
    }

    [Fact]
    public async Task RedisSharesAuthenticationLimitAcrossHostsAndEntryPoints()
    {
        await using var lab = new RunningLab();
        using var first = await lab.Start(limit: 2);
        using var second = lab.WithLimit(2);
        using var firstTry = await LabHttp.SignIn(first, "cuenta-desconocida", "Incorrecta!", null);
        using var secondTry = await LabHttp.Cookie(second, "cuenta-desconocida", "Incorrecta!", "123456");
        using var limited = await LabHttp.SignIn(first, "cuenta-desconocida", "Incorrecta!", null);
        Assert.Equal(HttpStatusCode.Unauthorized, firstTry.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondTry.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/health")).StatusCode);
    }

    [Fact]
    public async Task JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations()
    {
        await using var lab = new RunningLab();
        using var api = await lab.Start();
        var session = await LabHttp.Bearer(api, lab.Factory);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(session.Token);
        Assert.Equal("RS256", jwt.Header.Alg);
        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.IssuedAt);
        Assert.Equal(900, session.ExpiresIn);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/cart/me")).StatusCode);
        lab.Factory.Clock.Advance(TimeSpan.FromMinutes(-20));

        var actor = new User { Id = session.User.Id, Username = session.User.Username, Role = session.User.Role, PasswordHash = "" };
        var expired = lab.Factory.Services.GetRequiredService<AccessTokenIssuer>().Issue(actor, lab.Factory.Clock.GetUtcNow());
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expired);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/cart/me")).StatusCode);

        using var rsa = RSA.Create(2048);
        using var otherIssuer = new AccessTokenIssuer(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Jwt:PrivateKeyPem"] = rsa.ExportPkcs8PrivateKeyPem() }).Build());
        var untrusted = otherIssuer.Issue(actor, DateTimeOffset.UtcNow.AddSeconds(-5));
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", untrusted);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/cart/me")).StatusCode);

        var pem = lab.Factory.Services.GetRequiredService<IConfiguration>()["Jwt:PrivateKeyPem"];
        foreach (var setting in new[] { "Jwt:Issuer", "Jwt:Audience" })
        {
            using var signer = new AccessTokenIssuer(new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["Jwt:PrivateKeyPem"] = pem, [setting] = "Otra aplicación" }).Build());
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer", signer.Issue(actor, DateTimeOffset.UtcNow.AddSeconds(-5)));
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/cart/me")).StatusCode);
        }
    }

    [Fact]
    public async Task RefreshRotatesAtomicallyAndReplayRevokesTheFamily()
    {
        await using var lab = new RunningLab();
        using var api = await lab.Start();
        var session = await LabHttp.Bearer(api, lab.Factory);
        var request = new RefreshRequest(session.RefreshToken);
        var results = await Task.WhenAll(
            api.PostAsJsonAsync("/api/auth/refresh", request),
            api.PostAsJsonAsync("/api/auth/refresh", request));
        using var rotated = Assert.Single(results, response => response.StatusCode == HttpStatusCode.OK);
        using var reused = Assert.Single(results, response => response.StatusCode == HttpStatusCode.Unauthorized);
        var next = await LabHttp.ReadSession(rotated);
        Assert.NotEqual(session.RefreshToken, next.RefreshToken);
        Assert.NotEqual(session.Token, next.Token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(next.RefreshToken))).StatusCode);

        await using var scope = lab.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var rows = await db.RefreshTokens.AsNoTracking().ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Single(rows.Select(row => row.FamilyId).Distinct());
        Assert.All(rows, row =>
        {
            Assert.Matches("^[A-F0-9]{64}$", row.Hash);
            Assert.NotNull(row.RevokedAt);
        });
    }

    [Fact]
    public async Task RefreshHonorsAbsoluteExpirationAndLogout()
    {
        await using var lab = new RunningLab();
        using var api = await lab.Start();
        var session = await LabHttp.Bearer(api, lab.Factory);
        var request = new RefreshRequest(session.RefreshToken);
        Assert.Equal(HttpStatusCode.NoContent, (await api.PostAsJsonAsync("/api/auth/logout", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.PostAsJsonAsync("/api/auth/refresh", request)).StatusCode);

        var expiring = await LabHttp.Bearer(api, lab.Factory, "cliente-b", "LabClienteB2026!");
        lab.Factory.Clock.Advance(TimeSpan.FromDays(6));
        using var renewed = await api.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(expiring.RefreshToken));
        var next = await LabHttp.ReadSession(renewed);
        lab.Factory.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await api.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(next.RefreshToken))).StatusCode);
    }

    private sealed class RunningLab : IAsyncDisposable
    {
        private readonly List<IAsyncDisposable> _hosts = [];
        public LabFactory Factory { get; } = new();

        public async Task<HttpClient> Start(int? limit = null)
        {
            await Factory.InitializeAsync();
            return limit.HasValue ? WithLimit(limit.Value) : Factory.NewClient();
        }

        public HttpClient WithLimit(int limit)
        {
            var host = Factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:RequestsPerMinute"] = limit.ToString() })));
            _hosts.Add(host);
            return host.CreateClient(LabFactory.HttpsClientOptions);
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var host in _hosts)
            {
                await host.DisposeAsync();
            }
            await ((IAsyncLifetime)Factory).DisposeAsync();
        }
    }
}
