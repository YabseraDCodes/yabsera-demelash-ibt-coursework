using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Common;

namespace AddisEats.Api.Services;

public class RestaurantService : IRestaurantService
{
    public List<Restaurant> Search(RestaurantQuery query)
    {
        var restaurants = RestaurantData.Restaurants
            .Where(restaurant => restaurant.IsActive)
            .Where(restaurant => string.IsNullOrWhiteSpace(query.Area) ||
                                 restaurant.Area.Equals(query.Area, StringComparison.OrdinalIgnoreCase))
            .Where(restaurant => query.Areas.Count == 0 ||
                                 query.Areas.Any(area => restaurant.Area.Equals(area, StringComparison.OrdinalIgnoreCase)))
            .Where(restaurant => query.MaxFeeEtb == null || restaurant.DeliveryFeeEtb <= query.MaxFeeEtb)
            .OrderBy(restaurant => restaurant.Name)
            .Skip((query.Page - 1) * query.Limit)
            .Take(query.Limit)
            .ToList();

        return restaurants;
    }

    public Result<Restaurant> GetById(int id)
    {
        var restaurant = RestaurantData.Restaurants.FirstOrDefault(restaurant => restaurant.Id == id);
        return restaurant == null
            ? Result<Restaurant>.Fail("RESTAURANT_NOT_FOUND", "The restaurant was not found.", 404)
            : Result<Restaurant>.Ok(restaurant);
    }

    public Result<List<MenuItem>> GetMenu(int restaurantId, string? category)
    {
        var restaurant = GetById(restaurantId);
        if (!restaurant.IsSuccess)
        {
            return Result<List<MenuItem>>.Fail(restaurant.Error!.Code, restaurant.Error.Message, restaurant.Error.Status);
        }

        var menu = restaurant.Value!.Menu
            .Where(item => string.IsNullOrWhiteSpace(category) ||
                           item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Result<List<MenuItem>>.Ok(menu);
    }
}
