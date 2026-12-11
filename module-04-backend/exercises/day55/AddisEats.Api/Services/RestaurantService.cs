using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class RestaurantService : IRestaurantService
{
    public List<Restaurant> Search(string? area, int page, int limit)
    {
        var restaurants = RestaurantData.Restaurants
            .Where(restaurant => restaurant.IsActive)
            .Where(restaurant => string.IsNullOrWhiteSpace(area) ||
                                 restaurant.Area.Equals(area, StringComparison.OrdinalIgnoreCase))
            .OrderBy(restaurant => restaurant.Name)
            .Skip((page - 1) * limit)
            .Take(limit)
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
