# AddisEats API capstone

This is the separate Day 55 capstone mini-project, continued with the Day 56 requirements. It has its own in-memory restaurant data and service; it does not reference the exercise project. The seed contains twelve restaurants across four areas, with six menu items per restaurant.

Run it with `dotnet run`. The HTTP profile uses `http://localhost:5260`; Swagger is at [http://localhost:5260/swagger](http://localhost:5260/swagger).

## Routes

| Method and path | Query/body | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | `area`, repeated `areas`, `maxFeeEtb`, `page`, `limit` | `200` with `data`, `page`, and `pageSize` | `400` for invalid page or limit |
| `GET /api/v1/restaurants/{id:int}` | — | `200` with a restaurant DTO | `404` when it does not exist or the id is not an integer |
| `GET /api/v1/restaurants/{id:int}/menu` | Optional `category` | `200` with menu DTOs; `200 []` if the category has no matches | `404` when the restaurant does not exist or the id is not an integer |
| `GET /api/v1/orders/{id:int}` | — | `200` with an order DTO | `404` when it does not exist or the id is not an integer |
| `POST /api/v1/orders` | `restaurantId`, `area`, `qty` | `201` with an order DTO and a `Location` header | `400` for an invalid request body |
| `PATCH /api/v1/orders/{id:int}/status` | `status` in the JSON body | `200` with the updated order DTO | `404` when the order does not exist or the id is not an integer |

Each restaurant DTO leaves out `OwnerPhone` and `CommissionRate`. A restaurant with six menu items can still return `200 []` for a category with no matches; a missing restaurant returns `404`. The Day 56 query object supports one area or repeated `areas` values, an optional maximum fee, and paging defaults. JSON uses camelCase, omits null properties, and returns order statuses as strings.

## Project files

- `Controllers` handles HTTP requests and status codes.
- `Services` filters restaurant data and stores and looks up in-memory orders.
- `Models` contains entities and DTO mapping methods.
- `Data` contains the twelve restaurants and their menus.
- `Program.cs` registers the services, Swagger, and JSON serialization settings.
