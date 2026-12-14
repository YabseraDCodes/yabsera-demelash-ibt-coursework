using AddisEats.Api.Models;

namespace AddisEats.Api.Services.MenuServices;

public interface IMenuService
{
    List<MenuItem> GetMenuItems(string? category);
    MenuItem? GetMenuItem(int id);
    MenuItem AddMenuItem(MenuItem menuItem);
}
