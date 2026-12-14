using AddisEats.Api.Hubs;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Services;

public class OrderStatusHubHandler : IOrderEventHandler
{
    private readonly IHubContext<OrderHub> _hub;
    private readonly ILogger<OrderStatusHubHandler> _logger;

    public OrderStatusHubHandler(IHubContext<OrderHub> hub, ILogger<OrderStatusHubHandler> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task HandleAsync(OrderNotificationEvent notificationEvent, CancellationToken cancellationToken)
    {
        if (notificationEvent.Name != OrderEventNames.StatusChanged)
        {
            return;
        }

        var update = new OrderStatusUpdate(
            notificationEvent.Order.Id,
            notificationEvent.Order.Status.ToString());

        try
        {
            await _hub.Clients.Group(OrderHubGroups.ForOrder(update.OrderId))
                .SendAsync(OrderHubMessages.StatusChanged, update, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not push a status update for order {OrderId}", update.OrderId);
        }
    }
}
