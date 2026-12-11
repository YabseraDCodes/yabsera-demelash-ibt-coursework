using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("{id:int}")]
    public ActionResult<OrderDto> GetById(int id)
    {
        var order = _orderService.GetById(id);
        if (order == null)
        {
            return NotFound(ApiProblemDetails.Create(
                "ORDER_NOT_FOUND", 404, "Order not found",
                $"Order {id} was not found.", HttpContext.Request.Path));
        }

        return order.ToDto();
    }

    [HttpPost]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderRequest request)
    {
        var order = _orderService.Place(request);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order.ToDto());
    }

    [HttpPatch("{id:int}/status")]
    public ActionResult<OrderDto> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        var order = _orderService.UpdateStatus(id, request.Status);
        if (order == null)
        {
            return NotFound(ApiProblemDetails.Create(
                "ORDER_NOT_FOUND", 404, "Order not found",
                $"Order {id} was not found.", HttpContext.Request.Path));
        }

        return order.ToDto();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var order = _orderService.GetById(id);
        if (order == null)
        {
            return NotFound(ApiProblemDetails.Create(
                "ORDER_NOT_FOUND", 404, "Order not found",
                $"Order {id} was not found.", HttpContext.Request.Path));
        }

        if (order.Status == AddisEats.Api.Models.OrderStatus.Delivered)
        {
            return Conflict(ApiProblemDetails.Create(
                "ORDER_ALREADY_DELIVERED", 409, "Order already delivered",
                "This order can no longer be cancelled.", HttpContext.Request.Path));
        }

        _orderService.Delete(id);
        return NoContent();
    }
}
