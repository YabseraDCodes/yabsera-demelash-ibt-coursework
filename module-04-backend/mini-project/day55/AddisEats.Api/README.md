# AddisEats API capstone

This is the separate Day 55 capstone mini-project, continued with the Day 56 and Day 57 requirements. It has its own in-memory restaurant data and service; it does not reference the exercise project. The seed contains twelve restaurants across four areas, with six menu items per restaurant.

Run it with `dotnet run`. The HTTP profile uses `http://localhost:5260`; Swagger is at [http://localhost:5260/swagger](http://localhost:5260/swagger).

## Routes

| Method and path | Purpose; path/query values | Success | Failure |
|---|---|---|---|
| `GET /api/v1/restaurants` | List restaurants; `area`, `areas`, `maxFeeEtb`, `page`, and `limit` are query filters | `200` with `data`, `page`, and `pageSize`, including an empty `data` list | `400 VALIDATION_FAILED`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/restaurants/{id:int}` | Read one restaurant; `id` is an identifier in the path | `200` with a restaurant DTO | `404 RESTAURANT_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/restaurants/{id:int}/menu` | Read that restaurant's menu; optional `category` is a query filter | `200` with menu DTOs, including `[]` when there are no matches | `404 RESTAURANT_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `GET /api/v1/orders/{id:int}` | Read one order; `id` is an identifier in the path | `200` with an order DTO | `404 ORDER_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `POST /api/v1/orders` | Create an order from `restaurantId`, `area`, and `qty` in the body | `201` with an order DTO and a `Location` header | `400 VALIDATION_FAILED`; `405 METHOD_NOT_ALLOWED` |
| `PATCH /api/v1/orders/{id:int}/status` | Change an order status; `status` is in the JSON body | `200` with the updated order DTO | `400 VALIDATION_FAILED`; `404 ORDER_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `405 METHOD_NOT_ALLOWED` |
| `DELETE /api/v1/orders/{id:int}` | Cancel an order; `id` is an identifier in the path | `204` with no response body | `404 ORDER_NOT_FOUND` or `RESOURCE_NOT_FOUND`; `409 ORDER_ALREADY_DELIVERED`; `405 METHOD_NOT_ALLOWED` |

Each restaurant DTO leaves out `OwnerPhone` and `CommissionRate`. A restaurant with six menu items can still return `200 []` for a category with no matches; a missing restaurant returns `404`. The Day 56 query object supports one area or repeated `areas` values, an optional maximum fee, and paging defaults. The limit must be between 1 and 100; larger values return `400`. Unknown query keys are ignored consistently. JSON uses camelCase, omits null properties, and returns order statuses as strings.

## Day 57 API design

This day aligns the capstone routes with the written design: identifiers stay in paths, filters stay in the query string, resource paths use nouns, and restaurant/menu nesting stays one level deep. `/api/v1` versions the API as a whole. For a status change, `PATCH /api/v1/orders/{id}/status` is preferred over a verb-shaped URL because only part of the order changes.

The application uses one ProblemDetails shape for errors: `type`, `title`, `status`, `detail`, `instance`, and a machine-readable `code`; validation errors also include `errors`. Framework model-binding failures and controller errors use the same shape. Empty search results remain `200` with an empty list, not `404`. A `500` describes a server failure and is not used for invalid input. `DELETE` returns `204` only after the order is removed; an already-delivered order returns `409`.

### Error catalogue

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

The current routes use `VALIDATION_FAILED`, `RESTAURANT_NOT_FOUND`, `ORDER_NOT_FOUND`, `RESOURCE_NOT_FOUND`, `METHOD_NOT_ALLOWED`, and `ORDER_ALREADY_DELIVERED`. The remaining codes document expected failures for features that are not part of this day's API. The twelve-route warm-up list was not supplied with the reading materials, so the table above documents the actual capstone routes instead of inventing additional endpoints.

## Project files

- `Controllers` handles HTTP requests and status codes.
- `Services` filters restaurant data and stores and looks up in-memory orders.
- `Models` contains entities, DTO mapping methods, and the shared ProblemDetails creator.
- `Data` contains the twelve restaurants and their menus.
- `Program.cs` registers services and configures Swagger, JSON serialization, model-binding errors, and empty status responses.
