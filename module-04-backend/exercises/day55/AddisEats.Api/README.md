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
| Ethiopian mobile | `0911000001`, `07110000001`, `+251911000001`, `+251711000001` | `06110000001`, `0911000000`, `+251611000001`, `abc` |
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
