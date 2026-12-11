using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    List<Restaurant> Search(string? area, int page, int limit);
    Restaurant? GetById(int id);
    List<MenuItem>? GetMenu(int restaurantId, string? category);
}
