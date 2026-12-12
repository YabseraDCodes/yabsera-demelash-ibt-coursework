using AddisEats.Api.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public class OrderOwnerHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var canRead = requirement.Name == OrderOperations.Read.Name;
        var canCancel = requirement.Name == OrderOperations.Cancel.Name;
        var canViewPayment = requirement.Name == OrderOperations.ViewPayment.Name;

        if (context.User.IsInRole("Customer") &&
            int.TryParse(userId, out var customerId) &&
            order.CustomerId == customerId &&
            (canRead || canCancel || canViewPayment))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
