# AddisEats menu API

This mini-project adds a small menu API to the Day 53 menu service. The menu is stored in memory, so new items are lost when the app restarts.

Run the project with `dotnet run`, then open [Swagger](http://localhost:5282/swagger).

## Endpoints

| Method | Path | Success | Failure |
|---|---|---|---|
| GET | `/api/v1/menu?category=Main` | `200` with menu items; category is optional | — |
| GET | `/api/v1/menu/{id}` | `200` with one item | `404` when the ID does not exist |
| POST | `/api/v1/menu` | `201` with the new item and a `Location` header | `400` when the ETB price is zero or less |

The default page size comes from `MenuOptions` in `appsettings.json`. `Program.cs` binds that setting and registers `IMenuService` as scoped. The controller asks for the interface, and `MenuService` holds the in-memory menu.

## Files to understand

- `Controllers/MenuController.cs` handles the three routes and their status codes.
- `Services/MenuServices/IMenuService.cs` lists the menu operations; `MenuService.cs` filters, finds, and creates items.
- `Services/MenuServices/MenuOptions.cs` and `appsettings.json` hold the page-size setting.
- `Program.cs` connects the service, options, controllers, and Swagger.
