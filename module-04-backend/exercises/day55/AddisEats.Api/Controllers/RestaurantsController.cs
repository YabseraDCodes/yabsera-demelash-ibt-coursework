using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.Filters;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantsController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    /// <summary>Find restaurants by area and delivery fee.</summary>
    /// <response code="200">Returns the requested page, which can have no matches.</response>
    /// <response code="400">The query values could not be read or the page values are invalid.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RestaurantSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<RestaurantSearchResponse> GetAll([FromQuery] RestaurantQuery query)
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
                HttpContext.Request.Path, errors, HttpContext.TraceIdentifier));
        }

        var restaurants = _restaurantService.Search(query)
            .Select(restaurant => restaurant.ToDto())
            .ToList();

        return Ok(new RestaurantSearchResponse
        {
            Data = restaurants,
            Page = query.Page,
            PageSize = query.Limit
        });
    }

    /// <summary>Find one restaurant by its identifier.</summary>
    /// <param name="id">The restaurant identifier.</param>
    /// <response code="200">Returns the restaurant.</response>
    /// <response code="404">No restaurant has this identifier.</response>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ServiceFilter(typeof(AuditActionFilter))]
    [ProducesResponseType(typeof(RestaurantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<RestaurantDto> GetById(int id)
    {
        var result = _restaurantService.GetById(id);
        if (!result.IsSuccess)
        {
            return NotFound(ApiProblemDetails.FromError(result.Error!, HttpContext.Request.Path,
                HttpContext.TraceIdentifier));
        }

        return result.Value!.ToDto();
    }
}
