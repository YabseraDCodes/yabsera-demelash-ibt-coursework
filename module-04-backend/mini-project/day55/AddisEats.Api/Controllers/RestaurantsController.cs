using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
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
    public IActionResult GetAll([FromQuery] RestaurantQuery query)
    {
        if (query.Page < 1 || query.Limit < 1 || query.Limit > 100)
        {
            return BadRequest("Page must be at least 1 and limit must be between 1 and 100.");
        }

        var restaurants = _restaurantService.Search(query)
            .Select(restaurant => restaurant.ToDto())
            .ToList();

        return Ok(new { data = restaurants, page = query.Page, pageSize = query.Limit });
    }

    [HttpGet("{id:int}")]
    public ActionResult<RestaurantDto> GetById(int id)
    {
        var restaurant = _restaurantService.GetById(id);
        if (restaurant == null)
        {
            return NotFound();
        }

        return restaurant.ToDto();
    }
}
