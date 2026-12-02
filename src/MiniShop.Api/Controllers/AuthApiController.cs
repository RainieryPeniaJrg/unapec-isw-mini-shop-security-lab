using Microsoft.AspNetCore.Mvc;
using MiniShop.Api.Middleware;
using MiniShop.Api.Models;
using MiniShop.Api.Services;

namespace MiniShop.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthApiController(IShopAuthenticationService authentication, ApiSessions sessions) : ControllerBase
{
    [HttpPost("login"), ThrottleAuthentication]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await authentication.Login(request, ct);
        return Ok(await sessions.Start(user, ct));
    }

    [HttpPost("refresh"), ThrottleAuthentication]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct) =>
        Ok(await sessions.Rotate(request.RefreshToken, ct));

    [HttpPost("logout"), ThrottleAuthentication]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await sessions.Revoke(request.RefreshToken, ct);
        return NoContent();
    }
}
