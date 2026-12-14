using AddisEats.Api.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public class RestaurantOwnerHandler : AuthorizationHandler<RestaurantOwnerRequirement, Restaurant>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RestaurantOwnerRequirement requirement,
        Restaurant restaurant)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (context.User.IsInRole("Restaurant") &&
            int.TryParse(userId, out var restaurantUserId) &&
            restaurant.OwnerUserId == restaurantUserId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
