using AddisEats.Api.Authorization;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

[Authorize]
public class OrderHub : Hub
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;

    public OrderHub(IOrderService orders, IAuthorizationService authorization)
    {
        _orders = orders;
        _authorization = authorization;
    }

    public async Task Watch(int orderId)
    {
        var order = _orders.GetById(orderId);
        if (!order.IsSuccess)
        {
            throw new HubException("Not permitted.");
        }

        var canRead = await _authorization.AuthorizeAsync(
            Context.User!, order.Value!, OrderOperations.Read);
        if (!canRead.Succeeded)
        {
            throw new HubException("Not permitted.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, OrderHubGroups.ForOrder(orderId));
    }
}

public static class OrderHubGroups
{
    public static string ForOrder(int orderId) => $"order-{orderId}";
}

public static class OrderHubMessages
{
    public const string StatusChanged = OrderEventNames.StatusChanged;
}

public record OrderStatusUpdate(int OrderId, string Status);
