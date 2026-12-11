using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Services;

public class OrderService : IOrderService
{
    private static readonly List<Order> Orders = new();
    private static int _nextId = 1;

    public Result<Order> Place(CreateOrderRequest request)
    {
        var restaurant = RestaurantData.Restaurants.FirstOrDefault(item => item.Id == request.RestaurantId);
        if (restaurant == null)
        {
            return Result<Order>.Fail("RESTAURANT_NOT_FOUND", "The restaurant was not found.", 404);
        }

        if (!restaurant.IsOpen)
        {
            return Result<Order>.Fail("RESTAURANT_CLOSED", "This restaurant is closed.", 409);
        }

        var validAreas = new[] { "Bole", "Piassa", "Kazanchis", "Megenagna" };
        if (!validAreas.Contains(request.Area, StringComparer.OrdinalIgnoreCase))
        {
            return Result<Order>.Fail("AREA_NOT_SUPPORTED", "Choose a supported delivery area.", 422);
        }

        var orderItems = new List<OrderItem>();
        foreach (var requestedItem in request.Items!)
        {
            var menuItem = restaurant.Menu.FirstOrDefault(item => item.Id == requestedItem.MenuItemId);
            if (menuItem == null)
            {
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
            return Result<Order>.Fail("AMOUNT_INVALID", "The order total must be positive and have at most two decimal places.", 422);
        }

        var order = new Order
        {
            Id = _nextId,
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

        return Result<Order>.Ok(order);
    }

    public Result<Order> GetById(int id)
    {
        var order = Orders.FirstOrDefault(order => order.Id == id);
        return order == null
            ? Result<Order>.Fail("ORDER_NOT_FOUND", "The order was not found.", 404)
            : Result<Order>.Ok(order);
    }

    public Result<Order> UpdateStatus(int id, OrderStatus status)
    {
        var order = GetById(id);
        if (!order.IsSuccess)
        {
            return Result<Order>.Fail(order.Error!.Code, order.Error.Message, order.Error.Status);
        }

        order.Value!.Status = status;
        return Result<Order>.Ok(order.Value);
    }

    public Result<bool> Delete(int id)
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
        return Result<bool>.Ok(true);
    }
}
