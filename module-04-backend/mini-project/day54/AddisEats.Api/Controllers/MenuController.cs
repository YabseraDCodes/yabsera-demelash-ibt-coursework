using AddisEats.Api.Models;
using AddisEats.Api.Services.MenuServices;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/menu")]
public class MenuController : ControllerBase
{
    private readonly IMenuService _menuService;

    public MenuController(IMenuService menuService)
    {
        _menuService = menuService;
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? category)
    {
        var menuItems = _menuService.GetMenuItems(category);
        return Ok(menuItems);
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var menuItem = _menuService.GetMenuItem(id);
        if (menuItem == null)
        {
            return NotFound();
        }

        return Ok(menuItem);
    }

    [HttpPost]
    public IActionResult Create([FromBody] MenuItem menuItem)
    {
        if (menuItem.Price <= 0)
        {
            return BadRequest(new { message = "Price must be greater than zero ETB." });
        }

        var createdItem = _menuService.AddMenuItem(menuItem);
        return CreatedAtAction(nameof(GetById), new { id = createdItem.Id }, createdItem);
    }
}
