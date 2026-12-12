# AddisEats API — Capstone Week 12

This is the separate Day 55 capstone API continued through Day 58. It has its own in-memory restaurant data and services; it does not use the exercise project.

Run with `dotnet run`. The HTTP profile uses `http://localhost:5260`; Swagger is at `http://localhost:5260/swagger`.

## Routes

| Method and path | What it does | Success | Main failures |
|---|---|---|---|
| `GET /api/v1/restaurants` | Search and page restaurants | 200 | 400 invalid paging values |
| `GET /api/v1/restaurants/{id:int}` | Read one restaurant | 200 | 404 restaurant missing |
| `GET /api/v1/restaurants/{id:int}/menu` | Read menu, optionally filtered by category | 200, including an empty list | 404 restaurant missing |
| `GET /api/v1/orders/{id:int}` | Read an order | 200 | 404 order missing |
| `POST /api/v1/orders` | Create an order | 201 and Location | 400 validation, 404 missing restaurant, 409 closed restaurant, 422 invalid menu selection |
| `PATCH /api/v1/orders/{id:int}/status` | Change order status | 200 | 400 invalid status, 404 order missing |
| `DELETE /api/v1/orders/{id:int}` | Cancel an order | 204 | 404 order missing, 409 if delivered |

## Capstone Week 12 validation and errors

Validation is applied at each layer: the integer route constraint, ASP.NET model binding, request data annotations, service business rules, and database consistency. There is no database in this in-memory project, so database consistency is not currently exercised.

The create-order request requires a restaurant ID, area, Ethiopian mobile number, and at least one menu item. Each item needs a positive menu ID and a quantity from 1 to 50. A scheduled order also needs `scheduledFor`; this uses `IValidatableObject` because the rule depends on both `isScheduled` and `scheduledFor`. Status updates validate that the status is one of the known enum values.

The service uses `Result<T>` when restaurant or order work can fail. It reports a missing or closed restaurant, an unsupported delivery area, an item from another restaurant, a missing order, or a delivered order cancellation without throwing an exception. Controllers return those failures as ProblemDetails.

Order prices and totals are never read from the client request. The service copies menu-item prices from the server's restaurant data, adds the delivery fee, and validates the computed ETB amount. Sending a `totalEtb` property has no effect.

The exception middleware runs first. It logs the full exception and request path on the server; the response contains a generic ProblemDetails message and a trace ID, without exception details or a stack trace. It maps bad arguments to 400, access errors to 403, missing keys to 404, payment declines to 402, timeouts to 503, and unexpected errors to 500.

Restaurant 12 is seeded as closed for the 409 request example. The .http file also contains bad binding, phone and scheduled-order examples; restaurant-not-found, closed-restaurant, wrong-menu-item and order-not-found requests; plus the request to move an order to Delivered before testing the cancellation conflict.

### Example ProblemDetails response

A validation error has this shape; the error list contains the relevant field and its message:

```json
{
  "type": "https://addiseats.et/errors/validation-failed",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "The request could not be read.",
  "instance": "/api/v1/orders",
  "code": "VALIDATION_FAILED",
  "errors": { "Phone": ["Enter a valid Ethiopian mobile number starting with 09, 07, or +251."] }
}
```

Service failures use the same fields with their own code and status: `RESTAURANT_NOT_FOUND` (404), `RESTAURANT_CLOSED` (409), `AREA_NOT_SUPPORTED` (422), `ITEM_NOT_IN_RESTAURANT` (422), `ORDER_NOT_FOUND` (404), and `ORDER_ALREADY_DELIVERED` (409). An unhandled exception returns `INTERNAL_ERROR` (500), a generic detail, and a request trace ID.

The service response bodies for an order with a missing/closed restaurant or a mismatched item are:

```text
{"type":"https://addiseats.et/errors/restaurant-not-found","title":"The restaurant was not found.","status":404,"detail":"The restaurant was not found.","instance":"/api/v1/orders","code":"RESTAURANT_NOT_FOUND"}
{"type":"https://addiseats.et/errors/restaurant-closed","title":"This restaurant is closed.","status":409,"detail":"This restaurant is closed.","instance":"/api/v1/orders","code":"RESTAURANT_CLOSED"}
{"type":"https://addiseats.et/errors/area-not-supported","title":"Choose a supported delivery area.","status":422,"detail":"Choose a supported delivery area.","instance":"/api/v1/orders","code":"AREA_NOT_SUPPORTED"}
{"type":"https://addiseats.et/errors/item-not-in-restaurant","title":"A menu item does not belong to this restaurant.","status":422,"detail":"A menu item does not belong to this restaurant.","instance":"/api/v1/orders","code":"ITEM_NOT_IN_RESTAURANT"}
{"type":"https://addiseats.et/errors/order-not-found","title":"The order was not found.","status":404,"detail":"The order was not found.","instance":"/api/v1/orders/9999","code":"ORDER_NOT_FOUND"}
{"type":"https://addiseats.et/errors/order-already-delivered","title":"This order can no longer be cancelled.","status":409,"detail":"This order can no longer be cancelled.","instance":"/api/v1/orders/2","code":"ORDER_ALREADY_DELIVERED"}
```

Model-binding, phone, and scheduled-time rejections use the 400 body shown above, with an `errors` entry for the rejected field. Error messages are copied from ASP.NET model state and can vary for malformed JSON values.

A `PaymentDeclinedException` is mapped to 402 as shown in the materials, but this API has no payment endpoint, so there is no real order request that can trigger a payment decline yet. The API has no authentication or payment integration; those features were not added just to manufacture failure examples.

## Files added or updated for Day 58

- `Validation/EthiopianMobileAttribute.cs` and `Validation/EtbAmountAttribute.cs`: the two small validation attributes.
- `Common/Results.cs`: the service result and error types, following the supplied Car Rental project style.
- `Common/PaymentDeclinedException.cs`: the exception type recognized by the global handler.
- `Models/Dtos/OrderDto.cs`: request field validation, the scheduled-order rule, and response mapping.
- `Models/Order.cs`, `Models/OrderItem.cs`, and `Data/RestaurantData.cs`: store order items, calculated prices, and a closed sample restaurant.
- `Services/OrderService.cs` and `Services/RestaurantService.cs`: return Result values for expected missing-resource and business-rule outcomes.
- Controllers: convert service errors to the common ProblemDetails format.
- `Program.cs`: handle model validation consistently and catch/log unhandled exceptions before other middleware.
- `AddisEats.Api.http`: provides example success and rejection requests.

## Day 59 — Capstone Week 12 middleware

The three convention-based middleware classes are in `Middleware`; the MVC audit filter is in `Filters`.

- `CorrelationIdMiddleware` accepts a non-empty `X-Correlation-Id` or creates a new ID, sets `TraceIdentifier`, returns the ID in the response header, and places it in a logging scope. All ProblemDetails helpers include the same value as `traceId`.
- `RequestTimingMiddleware` logs the HTTP method, path, status and elapsed milliseconds. Requests taking more than 1000 ms use Warning; other requests use Information.
- `ApiKeyMiddleware` short-circuits requests to the `/admin` branch with a 401 ProblemDetails response when `X-Api-Key` is absent. This exercise checks header presence only; it does not claim to authenticate a real key.
- `AuditActionFilter` logs the action name and bound arguments for `GET /api/v1/restaurants/{id}`, then logs the action result status. It uses MVC context, so it belongs in a filter rather than middleware.

### Pipeline order in `Program.cs`

1. `UseExceptionHandler` is first and can catch errors from all later components.
2. Correlation ID middleware runs before logging and gives error responses a stable request ID.
3. Timing middleware wraps everything below it and logs the final response status and duration.
4. Swagger runs in Development and handles its own URLs.
5. HTTPS redirection runs before endpoint selection when an HTTPS endpoint is configured.
6. Static files are not served, so `UseStaticFiles` is left commented at its canonical position.
7. CORS is not configured here; no origins or CORS policy are added.
8. `UseRouting` selects the endpoint.
9. Rate limiter, authentication, and authorization calls are commented in their future positions. Rate limiting is a Day 63 topic; authentication and authorization arrive on Days 61 and 62.
10. `UseStatusCodePages` fills in ProblemDetails for otherwise-empty error responses.
11. The `/admin` Map branch has its own API-key middleware and returns before reaching controllers.
12. `MapControllers` runs controller actions last.

The `AddisEats.Api.http` file has requests to confirm a supplied correlation ID is returned, the admin branch short-circuits without a key header, and the branch continues when the header is present. Console scopes are enabled in Development so the ID appears with the timing log.

### Exercises that need later-day features

No scoped service is captured by a middleware constructor. The two-terminal lifetime experiment is described rather than leaving the known-bad constructor injection in the application; this API does not have request-specific scoped state to expose through a concurrent request. The reversed authentication/authorization experiment also needs a protected endpoint and registered auth handlers, neither of which is in this capstone yet. The future middleware calls remain commented and in their intended order. No exception filter was added; exception responses still have one owner, the global middleware.
