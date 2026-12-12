using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AddisEats.Api.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[EnableRateLimiting("orders")]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IAuthorizationService _authorizationService;

    public OrdersController(IOrderService orderService, IAuthorizationService authorizationService)
    {
        _orderService = orderService;
        _authorizationService = authorizationService;
    }

    /// <summary>Get the details of a placed order.</summary>
    /// <param name="id">The order identifier.</param>
    /// <response code="200">Returns the order.</response>
    /// <response code="404">No order has this identifier.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> GetById(int id)
    {
        var result = _orderService.GetById(id);
        if (!result.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(result.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var order = result.Value!;
        var canRead = await _authorizationService.AuthorizeAsync(User, order, OrderOperations.Read);
        if (!canRead.Succeeded)
        {
            return Forbid();
        }

        var canViewPayment = await _authorizationService.AuthorizeAsync(User, order, OrderOperations.ViewPayment);
        return order.ToDto(canViewPayment.Succeeded);
    }

    /// <summary>Place a new order for delivery.</summary>
    /// <param name="request">The restaurant, delivery area, phone number, and items.</param>
    /// <response code="201">The order was placed and its location is returned.</response>
    /// <response code="400">The request fields failed validation.</response>
    /// <response code="404">The restaurant was not found.</response>
    /// <response code="409">The restaurant is closed.</response>
    /// <response code="422">The delivery area, menu selection, or calculated amount is not accepted.</response>
    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var customerId))
        {
            return Forbid();
        }

        var result = await _orderService.Place(request, customerId);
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
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        var order = _orderService.GetById(id);
        if (!order.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(order.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var canUpdate = await _authorizationService.AuthorizeAsync(
            User, order.Value!, OrderOperations.Update);
        if (!canUpdate.Succeeded)
        {
            return Forbid();
        }

        var result = await _orderService.UpdateStatus(id, request.Status);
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
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(int id)
    {
        var orderResult = _orderService.GetById(id);
        if (!orderResult.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(orderResult.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var canCancel = await _authorizationService.AuthorizeAsync(
            User, orderResult.Value!, OrderOperations.Cancel);
        if (!canCancel.Succeeded)
        {
            return Forbid();
        }

        var result = await _orderService.Delete(id);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }
        return NoContent();
    }
}
