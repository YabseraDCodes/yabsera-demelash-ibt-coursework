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
            var errors = new Dictionary<string, string[]>();
            if (query.Page < 1)
            {
                errors["page"] = new[] { "Page must be at least 1." };
            }

            if (query.Limit < 1 || query.Limit > 100)
            {
                errors["limit"] = new[] { "Limit must be between 1 and 100." };
            }

            return BadRequest(ApiProblemDetails.Create(
                "VALIDATION_FAILED", 400, "Invalid restaurant query",
                "The page or limit value is outside the allowed range.",
                HttpContext.Request.Path, errors));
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
            return NotFound(ApiProblemDetails.Create(
                "RESTAURANT_NOT_FOUND", 404, "Restaurant not found",
                $"Restaurant {id} was not found.", HttpContext.Request.Path));
        }

        return restaurant.ToDto();
    }
}
