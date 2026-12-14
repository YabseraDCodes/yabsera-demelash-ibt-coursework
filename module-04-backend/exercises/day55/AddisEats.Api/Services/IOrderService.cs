using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Common;

namespace AddisEats.Api.Services;

public interface IOrderService
{
    Task<Result<Order>> Place(CreateOrderRequest request, int customerId);
    Result<Order> GetById(int id);
    Task<Result<Order>> UpdateStatus(int id, OrderStatus status);
    Task<Result<bool>> Delete(int id);
}
