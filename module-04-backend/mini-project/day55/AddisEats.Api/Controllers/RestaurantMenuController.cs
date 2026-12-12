using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/restaurants")]
public class RestaurantMenuController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;
    private readonly IAuthorizationService _authorizationService;

    public RestaurantMenuController(
        IRestaurantService restaurantService,
        IAuthorizationService authorizationService)
    {
        _restaurantService = restaurantService;
        _authorizationService = authorizationService;
    }

    /// <summary>Get menu items for a restaurant, optionally filtered by category.</summary>
    /// <param name="id">The restaurant identifier.</param>
    /// <param name="category">An optional menu category, such as Main.</param>
    /// <response code="200">Returns matching menu items, or an empty list.</response>
    /// <response code="404">No restaurant has this identifier.</response>
    [HttpGet("{id:int}/menu")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<MenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult GetMenu(int id, [FromQuery] string? category)
    {
        var result = _restaurantService.GetMenu(id, category);
        if (!result.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(result.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var menuItems = result.Value!.Select(item => item.ToDto()).ToList();
        return Ok(menuItems);
    }

    /// <summary>Add a menu item to a restaurant owned by the caller.</summary>
    [HttpPost("{id:int}/menu")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateMenuItem(int id, MenuItemRequest request)
    {
        var restaurant = _restaurantService.GetById(id);
        if (!restaurant.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(restaurant.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var ownerCheck = await _authorizationService.AuthorizeAsync(
            User, restaurant.Value!, new RestaurantOwnerRequirement());
        if (!ownerCheck.Succeeded)
        {
            return Forbid();
        }

        var result = _restaurantService.AddMenuItem(id, request);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }

        return CreatedAtAction(nameof(GetMenu), new { id }, result.Value!.ToDto());
    }

    /// <summary>Update a menu item owned by the caller's restaurant.</summary>
    [HttpPut("{id:int}/menu/{menuItemId:int}")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MenuItemDto>> UpdateMenuItem(
        int id, int menuItemId, MenuItemRequest request)
    {
        var restaurant = _restaurantService.GetById(id);
        if (!restaurant.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(restaurant.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        var ownerCheck = await _authorizationService.AuthorizeAsync(
            User, restaurant.Value!, new RestaurantOwnerRequirement());
        if (!ownerCheck.Succeeded)
        {
            return Forbid();
        }

        var result = _restaurantService.UpdateMenuItem(id, menuItemId, request);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status,
                ApiProblemDetails.FromError(result.Error, HttpContext.Request.Path, HttpContext.TraceIdentifier));
        }

        return Ok(result.Value!.ToDto());
    }
}
