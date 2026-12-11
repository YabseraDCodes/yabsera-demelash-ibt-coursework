# AddisEats API

This is the Day 55 restaurant API exercise. It keeps restaurant data in memory and returns DTOs so owner phone numbers and commission rates stay private.

Run it with `dotnet run`. The HTTP launch profile uses `http://localhost:5045`; Swagger is at [http://localhost:5045/swagger](http://localhost:5045/swagger).

## Routes

| Method and path | Query | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | Optional `area`; `page` defaults to 1; `limit` defaults to 20 | `200` with `data`, `page`, and `pageSize` | `400` for invalid page or limit |
| `GET /api/v1/restaurants/{id}` | — | `200` with a restaurant DTO | `404` when it does not exist |
| `GET /api/v1/restaurants/{id}/menu` | Optional `category` | `200` with menu DTOs; `200 []` when the category has no matches | `404` when the restaurant does not exist |

The data has twelve restaurants spread unevenly across Bole, Piassa, Kazanchis, and Megenagna. Each has six menu items. Use `limit=5` to see page 2 differ from page 1.

## Project files

- `Controllers` handles HTTP requests and status codes.
- `Services` searches the data and looks up restaurants and menus.
- `Models` contains the entities and DTOs; the mapping methods leave private restaurant fields out of responses.
- `Data` contains the in-memory seed data.
- `Program.cs` registers the service and configures Swagger.
