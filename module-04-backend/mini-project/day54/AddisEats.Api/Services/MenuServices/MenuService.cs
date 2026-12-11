using AddisEats.Api.Models;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Services.MenuServices;

public class MenuService : IMenuService
{
    private static List<MenuItem> _menuItems = new List<MenuItem>
    {
        new MenuItem { Id = 1, Name = "Doro wot", Category = "Main", Price = 420m },
        new MenuItem { Id = 2, Name = "Shiro", Category = "Main", Price = 180m },
        new MenuItem { Id = 3, Name = "Tibs", Category = "Main", Price = 350m },
        new MenuItem { Id = 4, Name = "Coffee", Category = "Drink", Price = 45m }
    };

    private static int _nextId = 5;
    private readonly int _pageSize;

    public MenuService(IOptions<MenuOptions> options)
    {
        _pageSize = options.Value.DefaultPageSize;
    }

    public List<MenuItem> GetMenuItems(string? category)
    {
        var items = _menuItems
            .Where(item => string.IsNullOrWhiteSpace(category) ||
                           item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .Take(_pageSize)
            .ToList();

        return items;
    }

    public MenuItem? GetMenuItem(int id)
    {
        return _menuItems.FirstOrDefault(item => item.Id == id);
    }

    public MenuItem AddMenuItem(MenuItem menuItem)
    {
        menuItem.Id = _nextId;
        _nextId++;
        _menuItems.Add(menuItem);
        return menuItem;
    }
}
