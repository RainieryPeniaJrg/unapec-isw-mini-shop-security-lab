using MiniShop.Api.Models;

namespace MiniShop.Api.Services;

public interface IShopAuthenticationService
{
    Task<User> Login(LoginRequest request, CancellationToken ct);
}
