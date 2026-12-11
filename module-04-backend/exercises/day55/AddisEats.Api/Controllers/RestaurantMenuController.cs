using AddisEats.Api.Models.Dtos;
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
            return NotFound();
        }

        var menuItems = menu.Select(item => item.ToDto()).ToList();
        return Ok(menuItems);
    }
}
