using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Services;

public class OrderService : IOrderService
{
    private readonly ILogger<OrderService> _logger;
    private readonly IOrderEventPublisher _orderEvents;
    private static readonly List<Order> Orders = new()
    {
        new Order
        {
            Id = 1, CustomerId = 1, RestaurantId = 1, CourierId = 3,
            Area = "Bole", Phone = "+251911000101",
            Items = new List<OrderItem> { new OrderItem { MenuItemId = 11, Name = "Doro wot", Qty = 1, PriceEtb = 420m } },
            SubtotalEtb = 420m, DeliveryFeeEtb = 35m, TotalEtb = 455m,
            Status = OrderStatus.Preparing
        },
        new Order
        {
            Id = 2, CustomerId = 4, RestaurantId = 2,
            Area = "Bole", Phone = "+251911000104",
            Items = new List<OrderItem> { new OrderItem { MenuItemId = 21, Name = "Doro wot", Qty = 1, PriceEtb = 420m } },
            SubtotalEtb = 420m, DeliveryFeeEtb = 45m, TotalEtb = 465m
        }
    };
    private static int _nextId = 3;

    public OrderService(ILogger<OrderService> logger, IOrderEventPublisher orderEvents)
    {
        _logger = logger;
        _orderEvents = orderEvents;
    }

    public async Task<Result<Order>> Place(CreateOrderRequest request, int customerId)
    {
        var restaurant = RestaurantData.Restaurants.FirstOrDefault(item => item.Id == request.RestaurantId);
        if (restaurant == null)
        {
            _logger.LogInformation("Order rejected because restaurant {RestaurantId} was not found",
                request.RestaurantId);
            return Result<Order>.Fail("RESTAURANT_NOT_FOUND", "The restaurant was not found.", 404);
        }

        if (!restaurant.IsOpen)
        {
            _logger.LogInformation("Order rejected because restaurant {RestaurantId} is closed",
                restaurant.Id);
            return Result<Order>.Fail("RESTAURANT_CLOSED", "This restaurant is closed.", 409);
        }

        var validAreas = new[] { "Bole", "Piassa", "Kazanchis", "Megenagna" };
        if (!validAreas.Contains(request.Area, StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Order rejected because area {Area} is not supported", request.Area);
            return Result<Order>.Fail("AREA_NOT_SUPPORTED", "Choose a supported delivery area.", 422);
        }

        var orderItems = new List<OrderItem>();
        foreach (var requestedItem in request.Items!)
        {
            var menuItem = restaurant.Menu.FirstOrDefault(item => item.Id == requestedItem.MenuItemId);
            if (menuItem == null)
            {
                _logger.LogInformation("Order rejected because menu item {MenuItemId} is not in restaurant {RestaurantId}",
                    requestedItem.MenuItemId, restaurant.Id);
                return Result<Order>.Fail("ITEM_NOT_IN_RESTAURANT", "A menu item does not belong to this restaurant.", 422);
            }

            orderItems.Add(new OrderItem
            {
                MenuItemId = menuItem.Id,
                Name = menuItem.Name,
                Qty = requestedItem.Qty,
                PriceEtb = menuItem.PriceEtb
            });
        }

        var subtotal = orderItems.Sum(item => item.PriceEtb * item.Qty);
        var total = subtotal + restaurant.DeliveryFeeEtb;
        if (!new EtbAmountAttribute().IsValid(total))
        {
            _logger.LogInformation("Order rejected because calculated amount for restaurant {RestaurantId} is invalid",
                restaurant.Id);
            return Result<Order>.Fail("AMOUNT_INVALID", "The order total must be positive and have at most two decimal places.", 422);
        }

        var order = new Order
        {
            Id = _nextId,
            CustomerId = customerId,
            RestaurantId = restaurant.Id,
            Area = request.Area!,
            Phone = request.Phone!,
            Items = orderItems,
            SubtotalEtb = subtotal,
            DeliveryFeeEtb = restaurant.DeliveryFeeEtb,
            TotalEtb = total,
            IsScheduled = request.IsScheduled,
            ScheduledFor = request.ScheduledFor
        };

        _nextId++;
        Orders.Add(order);

        _logger.LogInformation("Order {OrderId} placed for restaurant {RestaurantId} in {Area} with total {TotalEtb} ETB",
            order.Id, order.RestaurantId, order.Area, order.TotalEtb);

        await _orderEvents.PublishAsync(new OrderNotificationEvent("OrderPlaced", order));

        return Result<Order>.Ok(order);
    }

    public Result<Order> GetById(int id)
    {
        var order = Orders.FirstOrDefault(order => order.Id == id);
        return order == null
            ? Result<Order>.Fail("ORDER_NOT_FOUND", "The order was not found.", 404)
            : Result<Order>.Ok(order);
    }

    public async Task<Result<Order>> UpdateStatus(int id, OrderStatus status)
    {
        var order = GetById(id);
        if (!order.IsSuccess)
        {
            return Result<Order>.Fail(order.Error!.Code, order.Error.Message, order.Error.Status);
        }

        order.Value!.Status = status;
        _logger.LogInformation("Order {OrderId} status changed to {Status}", order.Value.Id, status);

        if (status == OrderStatus.Preparing)
        {
            await _orderEvents.PublishAsync(new OrderNotificationEvent("OrderAccepted", order.Value));
        }

        return Result<Order>.Ok(order.Value);
    }

    public async Task<Result<bool>> Delete(int id)
    {
        var order = GetById(id);
        if (!order.IsSuccess)
        {
            return Result<bool>.Fail(order.Error!.Code, order.Error.Message, order.Error.Status);
        }

        if (order.Value!.Status == OrderStatus.Delivered)
        {
            return Result<bool>.Fail("ORDER_ALREADY_DELIVERED", "This order can no longer be cancelled.", 409);
        }

        Orders.Remove(order.Value);
        _logger.LogInformation("Order {OrderId} cancelled", order.Value.Id);
        await _orderEvents.PublishAsync(new OrderNotificationEvent("OrderCancelled", order.Value));
        return Result<bool>.Ok(true);
    }
}
