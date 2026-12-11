# AddisEats API

This is the Day 55 restaurant API exercise, continued with the Day 56 and Day 57 exercises. It keeps restaurant data in memory and returns DTOs so owner phone numbers and commission rates stay private.

Run it with `dotnet run`. The HTTP launch profile uses `http://localhost:5045`; Swagger is at [http://localhost:5045/swagger](http://localhost:5045/swagger).

## Routes

| Method and path | Purpose; path/query values | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | Collection; `area`, `areas`, `maxFeeEtb`, `page`, and `limit` are query filters | `200` with `data`, `page`, and `pageSize`, including an empty `data` list | `400 VALIDATION_FAILED`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/restaurants/{id:int}` | One restaurant; `id` is an identifier in the path | `200` with a restaurant DTO | `404 RESTAURANT_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/restaurants/{id:int}/menu` | That restaurant's menu; optional `category` is a query filter | `200` with menu DTOs, including `[]` when there are no matches | `404 RESTAURANT_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/orders/{id:int}` | One order; `id` is an identifier in the path | `200` with an order DTO | `404 ORDER_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `POST /api/v1/orders` | Create an order from `restaurantId`, `area`, and `qty` in the body | `201` with the order and a `Location` header | `400 VALIDATION_FAILED`; `405 METHOD_NOT_ALLOWED` |
| `DELETE /api/v1/orders/{id:int}` | Cancel an order; `id` is an identifier in the path | `204` with no response body | `404 ORDER_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |

The `api/v1` prefix versions the API. `restaurants` and `orders` are collection resources, `menu` belongs under a restaurant, and `{id:int}` is a path identifier. `area`, `areas`, `maxFeeEtb`, `page`, `limit`, and `category` are query filters or paging values. The `:int` route constraint rejects nonnumeric ids with `404 RESOURCE_NOT_FOUND`. The limit must be between 1 and 100; larger values return `400`. Unknown query parameters are ignored consistently, as ASP.NET Core's query binding does by default. A successful order delete returns `204` with no response body.

## Day 57 design decisions

- **Resource names:** Routes use plural nouns (`restaurants`, `orders`) and the existing `/api/v1` path version. Identifiers go in the path; filters go in the query string. The menu stays one level below its restaurant because it belongs to that restaurant.
- **Verb-shaped paths:** The current routes do not use action words. The material's examples become `POST /createOrder` → `POST /orders`; `GET /getRestaurantById?id=14` → `GET /restaurants/14`; and `POST /updateOrderStatus` → `PATCH /orders/91/status`. The last form is preferred because status is a part of the order that changes.
- **Other cancellation designs:** `POST /orders/91/cancellations` models a cancellation event that might have its own reason and history. `POST /orders/91/cancel` is a named action and is the last choice. This API does not currently expose order cancellation.
- **Status-code cases:** A restaurant search with no matches is `200` and an empty collection. Cancelling an already-delivered order would be `409 Conflict`. A well-formed order with a negative ETB total would be `422 Unprocessable Content`. A valid courier token without menu-edit permission would be `403 Forbidden`.
- **Choosing an API style:** REST fits a public mobile API because its resource URLs and HTTP caching are easy to use. GraphQL fits a dashboard that needs six resource shapes in one request. gRPC fits an internal service call where both sides can use a generated contract.
- **Unknown query keys:** They are ignored. This is the current model-binding behavior and avoids rejecting older clients that send an extra key.
- **Warm-up routes:** The referenced twelve-route class handout was not included with the supplied Day 57 files. The route rewrites above use the bad-path examples printed in the materials; no unseen route list has been invented.

### Error catalogue

Errors use a ProblemDetails body with a stable `code`, HTTP `status`, a readable `title` and `detail`, the request `instance`, and `errors` for field-level validation. The first five are emitted by this exercise API; the remaining entries describe the course's expected error vocabulary for later features.

| Code | Status | When | Message |
|---|---:|---|---|
| `VALIDATION_FAILED` | 400 | A query or body cannot be read or has an invalid page/limit | Check the named field and its allowed value. |
| `RESTAURANT_NOT_FOUND` | 404 | The restaurant id does not exist | The restaurant was not found. |
| `ORDER_NOT_FOUND` | 404 | The order id does not exist | The order was not found. |
| `RESOURCE_NOT_FOUND` | 404 | A URL does not match an API route | The requested resource was not found. |
| `METHOD_NOT_ALLOWED` | 405 | The URL exists but the HTTP method is not supported | This HTTP method is not supported for this resource. |
| `UNAUTHENTICATED` | 401 | Credentials are missing or invalid | Valid credentials are required. |
| `FORBIDDEN` | 403 | The caller has no permission for the operation | You do not have permission to access this resource. |
| `RESTAURANT_CLOSED` | 409 | An order is attempted while the restaurant is closed | This restaurant is closed. |
| `ORDER_ALREADY_DELIVERED` | 409 | A delivered order is being cancelled | This order can no longer be cancelled. |
| `AMOUNT_INVALID` | 422 | A well-formed order has a zero or negative total | The order total must be above zero. |
| `PAYMENT_DECLINED` | 402 | TeleBirr refuses a payment | The payment was declined. |

The current controller routes return `200` for reads and updates, `201` with a Location header for order creation, and `204` for order deletion. `500` is reserved for server failures; it is never used to report bad input.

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
- `Models` contains entities, DTOs, and the shared ProblemDetails creator; the mapping methods leave private restaurant fields out of responses.
- `Data` contains the in-memory seed data.
- `Program.cs` registers services and configures Swagger, JSON serialization, model-binding errors, and empty status responses.
