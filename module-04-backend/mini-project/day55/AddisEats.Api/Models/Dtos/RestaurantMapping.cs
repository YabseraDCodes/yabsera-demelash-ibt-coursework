using AddisEats.Api.Models;

namespace AddisEats.Api.Models.Dtos;

public static class RestaurantMapping
{
    public static RestaurantDto ToDto(this Restaurant restaurant)
    {
        return new RestaurantDto(
            restaurant.Id,
            restaurant.Name,
            restaurant.Area,
            restaurant.DeliveryFeeEtb);
    }

    public static MenuItemDto ToDto(this MenuItem menuItem)
    {
        return new MenuItemDto(
            menuItem.Id,
            menuItem.Name,
            menuItem.Category,
            menuItem.PriceEtb);
    }
}
