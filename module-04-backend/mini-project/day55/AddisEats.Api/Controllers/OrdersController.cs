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
        var result = _orderService.GetById(id);
        if (!result.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(result.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        return result.Value!.ToDto();
    }

    [HttpPost]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderRequest request)
    {
        var result = _orderService.Place(request);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }

        var order = result.Value!;
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order.ToDto());
    }

    [HttpPatch("{id:int}/status")]
    public ActionResult<OrderDto> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        var result = _orderService.UpdateStatus(id, request.Status);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }

        return result.Value!.ToDto();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var result = _orderService.Delete(id);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }
        return NoContent();
    }
}
