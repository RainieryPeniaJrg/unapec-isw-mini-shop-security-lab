using Microsoft.AspNetCore.Identity;
using MiniShop.Api.Models;
using StackExchange.Redis;

namespace MiniShop.Api.Services;

public static class ShopServiceCollectionExtensions
{
    public static IServiceCollection AddShopServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ShopPasswordHasher>();
        services.AddSingleton<IPasswordHasher<User>>(provider => provider.GetRequiredService<ShopPasswordHasher>());
        services.AddScoped<IShopAuthenticationService, ShopAuthenticationService>();
        services.AddScoped<UserSecurityStore>();
        services.AddScoped<TotpEnrollment>();
        services.AddScoped<ApiSessions>();
        services.AddSingleton<AccessTokenIssuer>();
        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var connectionString = config.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:Redis.");
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICustomerResourceAccess, CustomerResourceAccess>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IAdminService, AdminService>();
        return services;
    }
}
