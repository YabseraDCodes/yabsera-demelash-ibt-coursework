using AddisEats.Api.Models;
using AddisEats.Api.Common;
using AddisEats.Api.Models.Dtos;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    List<Restaurant> Search(RestaurantQuery query);
    Result<Restaurant> GetById(int id);
    Result<List<MenuItem>> GetMenu(int restaurantId, string? category);
    Result<MenuItem> GetMenuItem(int menuItemId);
    Result<MenuItem> AddMenuItem(int restaurantId, MenuItemRequest request);
    Result<MenuItem> UpdateMenuItem(int restaurantId, int menuItemId, MenuItemRequest request);
}
