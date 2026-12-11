# AddisEats API

This is the Day 55 restaurant API exercise, continued with the Day 56 routing and controller exercises. It keeps restaurant data in memory and returns DTOs so owner phone numbers and commission rates stay private.

Run it with `dotnet run`. The HTTP launch profile uses `http://localhost:5045`; Swagger is at [http://localhost:5045/swagger](http://localhost:5045/swagger).

## Routes

| Method and path | Query | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | Optional `area`; `page` defaults to 1; `limit` defaults to 20 | `200` with `data`, `page`, and `pageSize` | `400` for invalid page or limit |
| `GET /api/v1/restaurants/{id:int}` | — | `200` with a restaurant DTO | `404` when it does not exist or the id is not an integer |
| `GET /api/v1/restaurants/{id:int}/menu` | Optional `category` | `200` with menu DTOs; `200 []` when the category has no matches | `404` when the restaurant does not exist or the id is not an integer |
| `GET /api/v1/orders/{id:int}` | — | `200` with an order DTO | `404` when it does not exist or the id is not an integer |
| `POST /api/v1/orders` | `restaurantId`, `area`, `qty` in the body | `201` with an order DTO and `Location` header | `400` for an invalid body |

The data has twelve restaurants spread unevenly across Bole, Piassa, Kazanchis, and Megenagna. Each has six menu items. Use `limit=5` to see page 2 differ from page 1.

## Day 56 notes

- `RestaurantQuery` keeps the area, repeated `areas`, maximum delivery fee, page, and limit values together. Repeating `areas` filters to those areas; leaving it empty does not filter restaurants out.
- Restaurant and menu routes use an integer constraint for each restaurant id. `/api/v1/restaurants/abc` therefore returns `404` before the controller runs.
- `GetById` returns `ActionResult<RestaurantDto>`, which lets Swagger show the successful response schema.
- `OrdersController` reads an order and creates one. A successful create responds with `201` and a `Location` header built with `CreatedAtAction`.
- `Order` and `OrderDto` describe the created order; `IOrderService` and `OrderService` keep the small in-memory list and lookup logic.
- The JSON options make the intended camelCase behavior explicit, omit null values, and write order status names as strings.

### Routing exercise observations

- When the route said `{id}` but the action parameter was named `restaurantId`, the parameter defaulted to `0`; the request then returned `404`. The compiler cannot match route placeholder names to action parameter names.
- Two one-segment routes such as `{id}` and `{slug}` are ambiguous. In this .NET 10 run, the app started with ASP0023 build warnings and the conflicting request returned `500` with `AmbiguousMatchException: The request matched multiple endpoints.` Adding `{id:int}` fixed one route; changing the other to `by-slug/{slug}` also fixed it. Both alternatives returned `200` in the temporary experiment.
- Before the enum converter, the created order response represented `Placed` as the number `0`: `{"id":1,"restaurantId":1,"area":"Bole","qty":2,"status":0}`. After the converter, it is `{"id":1,"restaurantId":1,"area":"Bole","qty":2,"status":"Placed"}`. The current order response has no nullable properties; the global setting omits nulls if a nullable response property is added later.

The README records the experiment outcome without leaving intentionally broken routes in the working API.

## Project files

- `Controllers` handles HTTP requests and status codes.
- `Services` searches the data and looks up restaurants and menus.
- `Models` contains the entities and DTOs; the mapping methods leave private restaurant fields out of responses.
- `Data` contains the in-memory seed data.
- `Program.cs` registers the services and configures Swagger and JSON serialization.
