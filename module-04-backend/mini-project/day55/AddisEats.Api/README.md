# AddisEats API capstone

This is the separate Day 55 capstone mini-project. It has its own in-memory restaurant data and service; it does not reference the exercise project. The seed contains twelve restaurants across four areas, with six menu items per restaurant.

Run it with `dotnet run`. The HTTP profile uses `http://localhost:5260`; Swagger is at [http://localhost:5260/swagger](http://localhost:5260/swagger).

## Routes

| Method and path | Query | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | Optional `area`; `page` defaults to 1; `limit` defaults to 20 | `200` with `data`, `page`, and `pageSize` | `400` for invalid page or limit |
| `GET /api/v1/restaurants/{id}` | — | `200` with a restaurant DTO | `404` when it does not exist |
| `GET /api/v1/restaurants/{id}/menu` | Optional `category` | `200` with menu DTOs; `200 []` if the category has no matches | `404` when the restaurant does not exist |

Each restaurant DTO leaves out `OwnerPhone` and `CommissionRate`. A restaurant with six menu items can still return `200 []` for a category with no matches; a missing restaurant returns `404`.

## Project files

- `Controllers` handles HTTP requests and status codes.
- `Services` filters and looks up the in-memory restaurant and menu data.
- `Models` contains entities and DTO mapping methods.
- `Data` contains the twelve restaurants and their menus.
- `Program.cs` registers the service and Swagger.
