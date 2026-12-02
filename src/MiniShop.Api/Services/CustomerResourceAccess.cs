using System.Security.Claims;

namespace MiniShop.Api.Services;

internal sealed class CustomerResourceAccess : ICustomerResourceAccess
{
    public void CheckClient(ClaimsPrincipal actor)
    {
        if (!actor.IsInRole("Cliente"))
        {
            throw ShopErrors.Denied();
        }
    }

    public void CheckClientOwner(int owner, ClaimsPrincipal actor)
    {
        CheckClient(actor);
        if (owner != actor.UserId())
        {
            throw ShopErrors.Denied();
        }
    }
}
