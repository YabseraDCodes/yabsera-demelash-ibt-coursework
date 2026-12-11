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
        var menu = _restaurantService.GetMenu(id, category);
        if (menu == null)
        {
            return NotFound(ApiProblemDetails.Create(
                "RESTAURANT_NOT_FOUND", 404, "Restaurant not found",
                $"Restaurant {id} was not found.", HttpContext.Request.Path));
        }

        var menuItems = menu.Select(item => item.ToDto()).ToList();
        return Ok(menuItems);
    }
}
