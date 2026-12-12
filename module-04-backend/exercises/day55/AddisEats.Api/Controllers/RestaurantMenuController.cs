using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantMenuController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantMenuController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    /// <summary>Get menu items for a restaurant, optionally filtered by category.</summary>
    /// <param name="id">The restaurant identifier.</param>
    /// <param name="category">An optional menu category, such as Main.</param>
    /// <response code="200">Returns matching menu items, or an empty list.</response>
    /// <response code="404">No restaurant has this identifier.</response>
    [HttpGet("{id:int}/menu")]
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
}
