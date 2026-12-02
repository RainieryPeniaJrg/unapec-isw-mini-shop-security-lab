using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniShop.Api.Services;
using Npgsql;
using OtpNet;
using Xunit;

namespace MiniShop.Api.Tests;

public sealed class LabFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _database = "minishop_tests_" + Guid.NewGuid().ToString("N");
    private readonly string _keyRing = Directory.CreateTempSubdirectory("minishop-test-").FullName;
    private string _adminConnection = "";
    private string _pem = "";
    private string _redis = "";
    public string ShopConnection { get; private set; } = "";
    public string RedisPrefix => _database + ":auth:";
    public TestClock Clock { get; } = new();

    public async Task InitializeAsync()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ConnectionStrings__Shop")
            ?? throw new InvalidOperationException("Configure a disposable loopback PostgreSQL via ConnectionStrings__Shop."));
        if (connection.Host is not ("localhost" or "127.0.0.1" or "::1"))
        {
            throw new InvalidOperationException("Integration tests require a loopback PostgreSQL host.");
        }
        _redis = Environment.GetEnvironmentVariable("ConnectionStrings__Redis")
            ?? throw new InvalidOperationException("Configure a disposable Redis via ConnectionStrings__Redis.");

        using var rsa = RSA.Create(2048);
        _pem = rsa.ExportPkcs8PrivateKeyPem();
        connection.Database = "postgres";
        _adminConnection = connection.ConnectionString;
        await using var admin = new NpgsqlConnection(_adminConnection);
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{_database}\"", admin);
        await create.ExecuteNonQueryAsync();
        connection.Database = _database;
        ShopConnection = connection.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Shop"] = ShopConnection,
                ["ConnectionStrings:Redis"] = _redis,
                ["Jwt:PrivateKeyPem"] = _pem,
                ["Security:KeyRingPath"] = _keyRing,
                ["Demo:Seed"] = "true",
                ["Authentication:RedisPrefix"] = RedisPrefix
            }))
            .ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    public HttpClient NewClient() => CreateClient(HttpsClientOptions);

    public static WebApplicationFactoryClientOptions HttpsClientOptions => new()
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    };

    public async Task<Totp> Enroll(string username)
    {
        await using var scope = Services.CreateAsyncScope();
        var destination = Path.Combine(_keyRing, Guid.NewGuid().ToString("N"));
        await scope.ServiceProvider.GetRequiredService<TotpEnrollment>().Enroll(username, destination, CancellationToken.None);
        var uri = await File.ReadAllTextAsync(destination);
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(destination));
        }
        File.Delete(destination);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(uri.Trim()).Query);
        return new Totp(Base32Encoding.ToBytes(query["secret"].ToString()));
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(_keyRing, recursive: true);
        if (_adminConnection.Length == 0)
        {
            return;
        }

        await using var admin = new NpgsqlConnection(_adminConnection);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }
}

public sealed class TestClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow.AddMinutes(-2);
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan interval) => _now += interval;
}
