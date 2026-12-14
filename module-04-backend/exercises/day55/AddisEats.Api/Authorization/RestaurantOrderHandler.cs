using AddisEats.Api.Data;
using AddisEats.Api.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public class RestaurantOrderHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var restaurant = RestaurantData.Restaurants.FirstOrDefault(
            item => item.Id == order.RestaurantId);
        var canRead = requirement.Name == OrderOperations.Read.Name;
        var canUpdate = requirement.Name == OrderOperations.Update.Name;
        var canCancel = requirement.Name == OrderOperations.Cancel.Name;
        var canViewPayment = requirement.Name == OrderOperations.ViewPayment.Name;

        if (context.User.IsInRole("Restaurant") &&
            int.TryParse(userId, out var restaurantUserId) &&
            restaurant?.OwnerUserId == restaurantUserId &&
            (canRead || canUpdate || canCancel || canViewPayment))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
