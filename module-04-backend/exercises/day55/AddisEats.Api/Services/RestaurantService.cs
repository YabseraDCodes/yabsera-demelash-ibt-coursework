using AddisEats.Api.Data;
using AddisEats.Api.Models;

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

    public Restaurant? GetById(int id)
    {
        return RestaurantData.Restaurants.FirstOrDefault(restaurant => restaurant.Id == id);
    }

    public List<MenuItem>? GetMenu(int restaurantId, string? category)
    {
        var restaurant = GetById(restaurantId);
        if (restaurant == null)
        {
            return null;
        }

        var menu = restaurant.Menu
            .Where(item => string.IsNullOrWhiteSpace(category) ||
                           item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return menu;
    }
}
