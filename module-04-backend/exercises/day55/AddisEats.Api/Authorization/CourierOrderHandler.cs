using AddisEats.Api.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public class CourierOrderHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canRead = requirement.Name == OrderOperations.Read.Name;
        var canUpdate = requirement.Name == OrderOperations.Update.Name;

        if (context.User.IsInRole("Courier") &&
            int.TryParse(userId, out var courierId) &&
            order.CourierId == courierId &&
            (canRead || canUpdate))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
