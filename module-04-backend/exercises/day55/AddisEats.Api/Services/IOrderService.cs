using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Common;

namespace AddisEats.Api.Services;

public interface IOrderService
{
    Result<Order> Place(CreateOrderRequest request, int customerId);
    Result<Order> GetById(int id);
    Result<bool> Delete(int id);
}
