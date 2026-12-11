using AddisEats.Api.Models;
using AddisEats.Api.Common;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    List<Restaurant> Search(RestaurantQuery query);
    Result<Restaurant> GetById(int id);
    Result<List<MenuItem>> GetMenu(int restaurantId, string? category);
}
