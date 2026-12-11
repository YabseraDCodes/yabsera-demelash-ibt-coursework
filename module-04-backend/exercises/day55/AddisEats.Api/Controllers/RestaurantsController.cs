using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantsController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? area, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        if (page < 1 || limit < 1 || limit > 100)
        {
            return BadRequest("Page must be at least 1 and limit must be between 1 and 100.");
        }

        var restaurants = _restaurantService.Search(area, page, limit)
            .Select(restaurant => restaurant.ToDto())
            .ToList();

        return Ok(new { data = restaurants, page, pageSize = limit });
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var restaurant = _restaurantService.GetById(id);
        if (restaurant == null)
        {
            return NotFound();
        }

        return Ok(restaurant.ToDto());
    }
}
