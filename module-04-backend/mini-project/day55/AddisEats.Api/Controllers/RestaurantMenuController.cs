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

    [HttpGet("{id:int}/menu")]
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
