# AddisEats API — Day 58 Exercise

This continues the Day 55 API for the validation and error-handling exercise. Restaurant and order data are still kept in memory.

Run with `dotnet run`. The HTTP profile uses `http://localhost:5045`; Swagger is at `http://localhost:5045/swagger`.

## What changed for Day 58

- The order request now needs a restaurant, delivery area, Ethiopian phone number, and one or more menu items. Item quantities must be between 1 and 50.
- Scheduled orders need a scheduled time. This rule checks two properties together with `IValidatableObject`.
- `EthiopianMobileAttribute` checks the Ethiopian phone-number shape. The attribute handles a missing value separately so `[Required]` can show its own message.
- `EtbAmountAttribute` checks the amount calculated by the service. The request has no price or total field; the service uses menu prices and the restaurant delivery fee.
- The service returns a small `Result<T>` when a restaurant or order cannot be used. The controller turns its error into a ProblemDetails response.
- Exception handling is registered before the other middleware. It logs the exception on the server and sends a generic message and trace ID to the caller.

The Day 58 validation steps are: route constraints, model binding, data annotations, service rules, and database consistency. This API has no database yet, so a real database-connection failure is not part of its current routes.

## Useful order requests

See `AddisEats.Api.http` for successful and rejected requests, including model binding, phone validation, scheduling, missing/closed restaurants, and a menu item from another restaurant. The request's `totalEtb` example is ignored because the request type has no such property; the returned total comes from the server's menu and delivery-fee data.

An order for restaurant 1 with menu item 11, quantity 1, has a subtotal of 420 ETB, a 35 ETB delivery fee, and a server-calculated total of 455 ETB. Restaurant 12 is seeded as closed to make the 409 case easy to reproduce.

## Validation examples

| Check | Accepted | Rejected |
|---|---|---|
| Ethiopian mobile | `0911000001`, `0711000001`, `+251911000001`, `+251711000001` | `06110000001`, `0911000000`, `+251611000001`, `abc` |
| ETB amount | `480.50` | `0`, `-1`, `480.505` |
| Scheduled order | `isScheduled: true` and a `scheduledFor` value | `isScheduled: true` without `scheduledFor` |

## Error response examples

All errors are ProblemDetails with a stable `code`. These are the response shapes produced by this project (the validation error list depends on the rejected field):

A phone validation failure returns HTTP 400:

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

An unknown restaurant returns HTTP 404 with code `RESTAURANT_NOT_FOUND`; a closed restaurant returns HTTP 409 with code `RESTAURANT_CLOSED`; a menu item from a different restaurant returns HTTP 422 with code `ITEM_NOT_IN_RESTAURANT`. Each includes `type`, `title`, `status`, `detail`, `instance`, and `code`. An absent order returns 404 with `ORDER_NOT_FOUND`.

The service response bodies for the main order rules are:

```text
{"type":"https://addiseats.et/errors/restaurant-not-found","title":"The restaurant was not found.","status":404,"detail":"The restaurant was not found.","instance":"/api/v1/orders","code":"RESTAURANT_NOT_FOUND"}
{"type":"https://addiseats.et/errors/restaurant-closed","title":"This restaurant is closed.","status":409,"detail":"This restaurant is closed.","instance":"/api/v1/orders","code":"RESTAURANT_CLOSED"}
{"type":"https://addiseats.et/errors/area-not-supported","title":"Choose a supported delivery area.","status":422,"detail":"Choose a supported delivery area.","instance":"/api/v1/orders","code":"AREA_NOT_SUPPORTED"}
{"type":"https://addiseats.et/errors/item-not-in-restaurant","title":"A menu item does not belong to this restaurant.","status":422,"detail":"A menu item does not belong to this restaurant.","instance":"/api/v1/orders","code":"ITEM_NOT_IN_RESTAURANT"}
{"type":"https://addiseats.et/errors/order-not-found","title":"The order was not found.","status":404,"detail":"The order was not found.","instance":"/api/v1/orders/9999","code":"ORDER_NOT_FOUND"}
```

The model-binding and scheduled-order examples use the same 400 ProblemDetails shape as the phone example above. Their `errors` object points at `restaurantId` or `ScheduledFor` and includes the corresponding model-state message.

An unexpected exception returns HTTP 500 and does not expose its message or stack trace:

```json
{
  "type": "https://addiseats.et/errors/internal-error",
  "title": "Server error",
  "status": 500,
  "detail": "The request could not be completed.",
  "instance": "/api/v1/orders",
  "code": "INTERNAL_ERROR",
  "traceId": "<request trace id>"
}
```

The middleware also maps a `PaymentDeclinedException` to 402, but this API does not have a payment endpoint to raise it. No payment flow was invented for this validation exercise.

## Files added or updated

- `Validation/EthiopianMobileAttribute.cs`: checks Ethiopian mobile number formats.
- `Validation/EtbAmountAttribute.cs`: checks positive ETB amounts with at most two decimal places.
- `Common/Results.cs`: holds a service value or a simple error.
- `Common/PaymentDeclinedException.cs`: gives the exception middleware a recognizable payment failure type.
- `Models/Dtos/OrderDto.cs`: validates order input, checks the scheduled-order rule, and maps calculated order details to a response.
- `Models/Order.cs` and `Models/OrderItem.cs`: store the requested items and prices used for the server-side total.
- `Services/OrderService.cs`: checks restaurant and menu rules, calculates totals, and returns service errors.
- `Program.cs`: formats model validation failures and handles unexpected exceptions with a trace ID.
- `AddisEats.Api.http`: includes example requests for the new validation and service responses.

## Day 59 — Middleware and filters

The middleware classes are in `Middleware`. Each conventional middleware receives only the `RequestDelegate` and logger it needs in its constructor; no scoped service is captured there.

- `CorrelationIdMiddleware` reuses a non-empty `X-Correlation-Id` request header or makes a new ID, sets `TraceIdentifier`, returns the ID in the response header, and adds it to the logging scope. Error ProblemDetails responses also include that ID as `traceId`.
- `RequestTimingMiddleware` logs method, path, status and elapsed milliseconds after the next part of the pipeline completes. It logs at Warning when the request takes more than 1000 ms and Information otherwise.
- `ApiKeyMiddleware` ends the request with a 401 ProblemDetails response if `X-Api-Key` is absent. It is used only for the `/admin` Map branch. This is a learning example: the branch checks that the header exists; it does not validate a secret.
- `AuditActionFilter` logs the action name and its bound arguments before the restaurant-by-id action, then logs its response status. It is a filter because it needs MVC action information and arguments that middleware does not receive.

The pipeline in `Program.cs`, from first to last:

1. `UseExceptionHandler` is first so it can catch failures from everything after it and create one generic error body.
2. `CorrelationIdMiddleware` runs before request logging so downstream logs and error responses have the request ID.
3. `RequestTimingMiddleware` wraps the rest of the pipeline and records the resulting status and elapsed time.
4. Swagger runs only in Development and handles its own paths before the API endpoints.
5. `UseHttpsRedirection` redirects HTTP requests when an HTTPS endpoint is configured.
6. Static files are not served by this API, so `UseStaticFiles` is shown as a commented position only.
7. CORS is not configured in this API, so there is no active CORS middleware or localhost origin policy.
8. `UseRouting` selects the endpoint before the future endpoint-specific components.
9. Rate limiting, authentication, and authorization are left commented in the positions reserved for Days 63, 61, and 62; their services and protected endpoints are not part of Day 59.
10. `UseStatusCodePages` creates ProblemDetails when an endpoint returns an empty error status.
11. `Map("/admin", ...)` creates a separate branch: the API-key middleware can short-circuit missing-header requests before the branch endpoint runs.
12. `MapControllers` runs the controller endpoint last.

Try the requests at the top of `AddisEats.Api.http`. A caller-supplied correlation ID should appear as `X-Correlation-Id` in the response, in the timing log scope, and in error bodies. Without the `X-Api-Key` header, `/admin/status` returns 401 and does not return `Admin area`; adding the header lets the branch continue.

### Lifetime and ordering exercises

The code keeps the safe convention-middleware pattern: a scoped dependency belongs in `InvokeAsync`, not a constructor that is created once for the application. This API does not currently have a suitable scoped per-request state service to demonstrate the unsafe version with two simultaneous orders; adding one solely to create the bug would be extra application behavior. No scoped service is injected into these middleware constructors.

There is no authentication setup or protected endpoint yet. The reversed authentication/authorization experiment depends on those later-day pieces, so the actual order remains correct and the future calls remain commented. No authentication feature was added early just to create an artificial result.

## Day 60 — Logging and API documentation

### Logging policy

- Log with named message-template fields; do not use string concatenation or interpolated strings in logger calls.
- The request timing middleware writes one completion line with method, path, status, elapsed time, and the correlation ID in its logging scope. Requests over 1000 ms use Warning; other requests use Information.
- Successful order placement and expected validation or business-rule rejections use Information. An unexpected exception uses Error.
- Do not log full phone numbers, request bodies, API keys, tokens, connection strings, or home addresses. The order service logs only the order ID, restaurant ID, area, total, and the specific business decision.
- `appsettings.json` sets the AddisEats category to Debug, Microsoft and Entity Framework Core to Warning, and enables console scopes. The Development file also enables scopes.

The correlation ID is added by middleware and flows through the logging scope. `OrderService` does not receive it as an argument or property, but its log records still carry it.

For one sample `GET /swagger/v1/swagger.json`, the application wrote one Information record: the request timing line. For one sample `POST /api/v1/orders`, it wrote two Information records: the order-placed event and the request timing line. Both POST records showed the same `CorrelationId`; neither included the submitted phone number. This keeps the business event useful without logging the request body.

### Routes and documented responses

| Method and path | Success response | Error responses |
|---|---|---|
| `GET /api/v1/restaurants` | 200 restaurant page | 400 validation, 500 server error |
| `GET /api/v1/restaurants/{id}` | 200 restaurant | 404 missing restaurant, 500 server error |
| `GET /api/v1/restaurants/{id}/menu` | 200 menu list | 404 missing restaurant, 500 server error |
| `GET /api/v1/orders/{id}` | 200 order | 404 missing order, 500 server error |
| `POST /api/v1/orders` | 201 order | 400 validation, 404 missing restaurant, 409 closed restaurant, 422 unsupported area/item/amount, 500 server error |
| `DELETE /api/v1/orders/{id}` | 204 empty body | 404 missing order, 500 server error |

All error bodies use ProblemDetails; model validation includes the `errors` field. The stable `code` field lets a client distinguish cases that share a status. In particular, the POST endpoint can return `RESTAURANT_NOT_FOUND` (404), `RESTAURANT_CLOSED` (409), `AREA_NOT_SUPPORTED` or `ITEM_NOT_IN_RESTAURANT` (422), and validation failures use `VALIDATION_FAILED` (400).

| Code | Status | Meaning |
|---|---:|---|
| `VALIDATION_FAILED` | 400 | Request body or query values are invalid. |
| `BAD_ARGUMENT` | 400 | An argument exception was handled by the global exception middleware. |
| `UNAUTHENTICATED` | 401 | The request needs credentials. |
| `API_KEY_REQUIRED` | 401 | The admin branch did not receive the `X-Api-Key` header. |
| `FORBIDDEN` | 403 | The caller does not have permission. |
| `RESOURCE_NOT_FOUND` | 404 | No route matched the request. |
| `RESTAURANT_NOT_FOUND` | 404 | The requested restaurant does not exist. |
| `ORDER_NOT_FOUND` | 404 | The requested order does not exist. |
| `METHOD_NOT_ALLOWED` | 405 | The route does not support that method. |
| `RESTAURANT_CLOSED` | 409 | The restaurant is not accepting orders. |
| `STATE_CONFLICT` | 409 | The requested state change conflicts with the current state. |
| `AREA_NOT_SUPPORTED` | 422 | The delivery area is not supported. |
| `ITEM_NOT_IN_RESTAURANT` | 422 | The menu item belongs to a different restaurant. |
| `AMOUNT_INVALID` | 422 | The calculated order amount is invalid. |
| `VALUE_INVALID` | 422 | A request value cannot be accepted. |
| `PAYMENT_DECLINED` | 402 | A payment-declined exception was raised; this project has no payment route. |
| `SERVICE_UNAVAILABLE` | 503 | A required service timed out. |
| `INTERNAL_ERROR` | 500 | An unexpected server error occurred. |

### Swagger and OpenAPI

The Swagger page is available at `http://localhost:5045/swagger` while running in Development. The machine-readable document is at `http://localhost:5045/swagger/v1/swagger.json`; the generated copy is committed as `docs/openapi.json` for import into tools such as Postman. Swagger gets its title and description from `Program.cs`, endpoint summaries and response explanations from XML comments, examples from DTO properties, and response shapes from `ProducesResponseType` attributes.

The comments in `AddisEats.Api.csproj` turn on XML output and suppress only warning 1591 for undocumented public members. Each action lists the success and expected error response types it can return. The API controllers provide the Swagger groups `Orders`, `Restaurants`, and `RestaurantMenu` from their controller names.
