using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>Get the details of a placed order.</summary>
    /// <param name="id">The order identifier.</param>
    /// <response code="200">Returns the order.</response>
    /// <response code="404">No order has this identifier.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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

    /// <summary>Place a new order for delivery.</summary>
    /// <param name="request">The restaurant, delivery area, phone number, and items.</param>
    /// <response code="201">The order was placed and its location is returned.</response>
    /// <response code="400">The request fields failed validation.</response>
    /// <response code="404">The restaurant was not found.</response>
    /// <response code="409">The restaurant is closed.</response>
    /// <response code="422">The delivery area, menu selection, or calculated amount is not accepted.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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

    /// <summary>Change the status of an order.</summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="request">The new order status.</param>
    /// <response code="200">The order status was updated.</response>
    /// <response code="400">The requested status is invalid.</response>
    /// <response code="404">No order has this identifier.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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

    /// <summary>Cancel an order that has not been delivered.</summary>
    /// <param name="id">The order identifier.</param>
    /// <response code="204">The order was cancelled.</response>
    /// <response code="404">No order has this identifier.</response>
    /// <response code="409">A delivered order cannot be cancelled.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
