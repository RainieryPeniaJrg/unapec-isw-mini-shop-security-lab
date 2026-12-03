using System.Globalization;
using System.Security.Authentication;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniShop.Api.Data;
using MiniShop.Api.Middleware;
using MiniShop.Api.Services;

var enrollment = args is ["enroll-totp", _, _];
var builder = WebApplication.CreateBuilder(enrollment ? [] : args);
builder.Configuration.AddKeyPerFile("/run/minishop/config", optional: true);
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 64 * 1024;
    options.ConfigureHttpsDefaults(https => https.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13);
});
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddDbContext<ShopDbContext>((services, options) => options.UseNpgsql(
    services.GetRequiredService<IConfiguration>().GetConnectionString("Shop")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Shop.")));
builder.Services.AddShopServices();
builder.Services.AddScoped<ILabDataSeeder, LabDataSeeder>();
builder.Services.AddScoped<LegacySchemaValidator>();
builder.Services.AddScoped<IShopDatabaseInitializer, ShopDatabaseInitializer>();
builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ShopExceptionHandler>();
builder.Services.AddHealthChecks();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-LogicStore.Antiforgery";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.HeaderName = "X-CSRF-TOKEN";
});

var keyRingPath = builder.Configuration["Security:KeyRingPath"];
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("LogicStore.BlueTeam");
if (!string.IsNullOrEmpty(keyRingPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyRingPath));
}
if (builder.Configuration["Security:KeyEncryptionCertificatePath"] is { } certificatePath
    && builder.Configuration["Security:KeyEncryptionPrivateKeyPath"] is { } certificateKeyPath)
{
    dataProtection.ProtectKeysWithCertificate(X509Certificate2.CreateFromPemFile(certificatePath, certificateKeyPath));
}

builder.Services.AddAuthentication("SessionOrBearer")
    .AddPolicyScheme("SessionOrBearer", null, options => options.ForwardDefaultSelector = context =>
        context.Request.Headers.ContainsKey("Authorization")
            ? JwtBearerDefaults.AuthenticationScheme
            : CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-LogicStore.Session";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;
        options.LoginPath = "/Account/Login";
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            }
            else
            {
                context.Response.Redirect(context.RedirectUri);
            }

            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    })
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<AccessTokenIssuer>((options, issuer) =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = issuer.VerificationKey,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidTypes = [AccessTokenIssuer.TokenType],
            ValidateIssuer = true,
            ValidIssuer = issuer.Issuer,
            ValidateAudience = true,
            ValidAudience = issuer.Audience,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            NameClaimType = "unique_name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero
        };
        options.Events.OnTokenValidated = context =>
        {
            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            var subject = identity.FindFirst("sub")?.Value;
            if (!int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0
                || identity.FindFirst("role")?.Value is not ("Cliente" or "Vendedor" or "Admin"))
            {
                context.Fail("Invalid identity.");
            }
            else
            {
                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject));
            }

            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Administration", policy => policy.RequireRole("Admin"))
    .AddPolicy("Customer", policy => policy.RequireRole("Cliente"))
    .AddPolicy("ManageProducts", policy => policy.RequireRole("Vendedor", "Admin"));

var app = builder.Build();
if (!enrollment)
{
    _ = app.Services.GetRequiredService<AccessTokenIssuer>();
}
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IShopDatabaseInitializer>();
    await initializer.InitializeAsync();
    if (enrollment)
    {
        await scope.ServiceProvider.GetRequiredService<TotpEnrollment>().Enroll(args[1], args[2], CancellationToken.None);
    }
}
if (enrollment)
{
    await app.DisposeAsync();
    return;
}

app.UseMiddleware<SecurityHeaders>();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    if (!context.Request.IsHttps)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    await next(context);
});
app.UseStaticFiles();
app.UseRouting();
app.UseMiddleware<AuthenticationThrottle>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ApiAntiforgery>();
app.MapHealthChecks("/api/health");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.MapControllers();
app.MapControllerRoute("default", "{controller=Products}/{action=Index}/{id?}");
await app.RunAsync();

public partial class Program { }
