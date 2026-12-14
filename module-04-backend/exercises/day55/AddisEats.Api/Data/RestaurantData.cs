using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public static class RestaurantData
{
    public static List<Restaurant> Restaurants = new List<Restaurant>
    {
        new Restaurant { Id = 1, Name = "Kategna", Area = "Bole", DeliveryFeeEtb = 35m, OwnerPhone = "+251911000001", OwnerUserId = 2, CommissionRate = 0.12m, Menu = CreateMenu(1) },
        new Restaurant { Id = 2, Name = "Yod Abyssinia", Area = "Bole", DeliveryFeeEtb = 45m, OwnerPhone = "+251911000002", CommissionRate = 0.14m, Menu = CreateMenu(2) },
        new Restaurant { Id = 3, Name = "2000 Habesha", Area = "Bole", DeliveryFeeEtb = 30m, OwnerPhone = "+251911000003", CommissionRate = 0.11m, Menu = CreateMenu(3) },
        new Restaurant { Id = 4, Name = "Sishu", Area = "Bole", DeliveryFeeEtb = 40m, OwnerPhone = "+251911000004", CommissionRate = 0.13m, Menu = CreateMenu(4) },
        new Restaurant { Id = 5, Name = "Lucy Gazebo", Area = "Piassa", DeliveryFeeEtb = 25m, OwnerPhone = "+251911000005", CommissionRate = 0.10m, Menu = CreateMenu(5) },
        new Restaurant { Id = 6, Name = "Addis Ababa Restaurant", Area = "Piassa", DeliveryFeeEtb = 35m, OwnerPhone = "+251911000006", CommissionRate = 0.12m, Menu = CreateMenu(6) },
        new Restaurant { Id = 7, Name = "Five Loaves", Area = "Piassa", DeliveryFeeEtb = 30m, OwnerPhone = "+251911000007", CommissionRate = 0.11m, Menu = CreateMenu(7) },
        new Restaurant { Id = 8, Name = "Castelli", Area = "Kazanchis", DeliveryFeeEtb = 50m, OwnerPhone = "+251911000008", CommissionRate = 0.15m, Menu = CreateMenu(8) },
        new Restaurant { Id = 9, Name = "Effoi Pizza", Area = "Kazanchis", DeliveryFeeEtb = 40m, OwnerPhone = "+251911000009", CommissionRate = 0.13m, Menu = CreateMenu(9) },
        new Restaurant { Id = 10, Name = "Savor", Area = "Kazanchis", DeliveryFeeEtb = 35m, OwnerPhone = "+251911000010", CommissionRate = 0.12m, Menu = CreateMenu(10) },
        new Restaurant { Id = 11, Name = "Enrico Pastry", Area = "Megenagna", DeliveryFeeEtb = 25m, OwnerPhone = "+251911000011", CommissionRate = 0.10m, Menu = CreateMenu(11) },
        new Restaurant { Id = 12, Name = "Kaffa Coffee", Area = "Megenagna", DeliveryFeeEtb = 20m, OwnerPhone = "+251911000012", CommissionRate = 0.09m, IsOpen = false, Menu = CreateMenu(12) }
    };

    private static List<MenuItem> CreateMenu(int restaurantId)
    {
        return new List<MenuItem>
        {
            new MenuItem { Id = restaurantId * 10 + 1, RestaurantId = restaurantId, Name = "Doro wot", Category = "Main", PriceEtb = 420m },
            new MenuItem { Id = restaurantId * 10 + 2, RestaurantId = restaurantId, Name = "Tibs", Category = "Main", PriceEtb = 350m },
            new MenuItem { Id = restaurantId * 10 + 3, RestaurantId = restaurantId, Name = "Shiro", Category = "Main", PriceEtb = 180m },
            new MenuItem { Id = restaurantId * 10 + 4, RestaurantId = restaurantId, Name = "Kitfo", Category = "Main", PriceEtb = 480m },
            new MenuItem { Id = restaurantId * 10 + 5, RestaurantId = restaurantId, Name = "Sambusa", Category = "Starter", PriceEtb = 80m },
            new MenuItem { Id = restaurantId * 10 + 6, RestaurantId = restaurantId, Name = "Coffee", Category = "Drink", PriceEtb = 45m }
        };
    }
}
