using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniShop.Api.Services;

namespace MiniShop.Api.Controllers;

[ApiController, Authorize(Policy = "Administration"), Route("api/admin")]
public sealed class AdminApiController(IAdminService administration) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await administration.Admin(ct));
}
