using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;

namespace AddisEats.Api.Services;

public class OrderService : IOrderService
{
    private static readonly List<Order> Orders = new();
    private static int _nextId = 1;

    public Order Place(CreateOrderRequest request)
    {
        var order = new Order
        {
            Id = _nextId,
            RestaurantId = request.RestaurantId,
            Area = request.Area,
            Qty = request.Qty
        };

        _nextId++;
        Orders.Add(order);

        return order;
    }

    public Order? GetById(int id)
    {
        return Orders.FirstOrDefault(order => order.Id == id);
    }

    public Order? UpdateStatus(int id, OrderStatus status)
    {
        var order = GetById(id);
        if (order == null)
        {
            return null;
        }

        order.Status = status;
        return order;
    }

    public bool Delete(int id)
    {
        var order = GetById(id);
        if (order == null)
        {
            return false;
        }

        Orders.Remove(order);
        return true;
    }
}
