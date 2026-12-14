using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Common;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Validation;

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

    public Result<MenuItem> GetMenuItem(int menuItemId)
    {
        var menuItem = RestaurantData.Restaurants
            .SelectMany(restaurant => restaurant.Menu)
            .FirstOrDefault(item => item.Id == menuItemId);

        return menuItem == null
            ? Result<MenuItem>.Fail("MENU_ITEM_NOT_FOUND", "The menu item was not found.", 404)
            : Result<MenuItem>.Ok(menuItem);
    }

    public Result<MenuItem> AddMenuItem(int restaurantId, MenuItemRequest request)
    {
        var restaurant = GetById(restaurantId);
        if (!restaurant.IsSuccess)
        {
            return Result<MenuItem>.Fail(restaurant.Error!.Code, restaurant.Error.Message, restaurant.Error.Status);
        }

        if (!new EtbAmountAttribute().IsValid(request.PriceEtb))
        {
            return Result<MenuItem>.Fail("AMOUNT_INVALID", "The menu price must be positive and have at most two decimal places.", 422);
        }

        var menu = restaurant.Value!.Menu;
        var nextId = menu.Count == 0 ? restaurantId * 10 + 1 : menu.Max(item => item.Id) + 1;
        var menuItem = new MenuItem
        {
            Id = nextId,
            RestaurantId = restaurantId,
            Name = request.Name!,
            Category = request.Category!,
            PriceEtb = request.PriceEtb
        };

        menu.Add(menuItem);
        return Result<MenuItem>.Ok(menuItem);
    }

    public Result<MenuItem> UpdateMenuItem(int restaurantId, int menuItemId, MenuItemRequest request)
    {
        var restaurant = GetById(restaurantId);
        if (!restaurant.IsSuccess)
        {
            return Result<MenuItem>.Fail(restaurant.Error!.Code, restaurant.Error.Message, restaurant.Error.Status);
        }

        var menuItem = restaurant.Value!.Menu.FirstOrDefault(item => item.Id == menuItemId);
        if (menuItem is null)
        {
            return Result<MenuItem>.Fail("MENU_ITEM_NOT_FOUND", "The menu item was not found.", 404);
        }

        if (!new EtbAmountAttribute().IsValid(request.PriceEtb))
        {
            return Result<MenuItem>.Fail("AMOUNT_INVALID", "The menu price must be positive and have at most two decimal places.", 422);
        }

        menuItem.Name = request.Name!;
        menuItem.Category = request.Category!;
        menuItem.PriceEtb = request.PriceEtb;
        return Result<MenuItem>.Ok(menuItem);
    }
}
