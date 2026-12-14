using AddisEats.Api.Models;

namespace AddisEats.Api.Models.Dtos;

public static class RestaurantMapping
{
    public static RestaurantDto ToDto(this Restaurant restaurant)
    {
        return new RestaurantDto
        {
            Id = restaurant.Id,
            Name = restaurant.Name,
            Area = restaurant.Area,
            DeliveryFeeEtb = restaurant.DeliveryFeeEtb
        };
    }

    public static MenuItemDto ToDto(this MenuItem menuItem)
    {
        return new MenuItemDto
        {
            Id = menuItem.Id,
            Name = menuItem.Name,
            Category = menuItem.Category,
            PriceEtb = menuItem.PriceEtb,
            PhotoUrl = menuItem.PhotoStoredName == null
                ? null
                : $"/api/v1/menu-items/{menuItem.Id}/photo"
        };
    }
}
