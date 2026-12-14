# Day 63 Security Review

This review records the capstone's starting point before the Day 63 security changes. The answers come from reading the API routes, request DTOs, authorization handlers, and middleware. Requests still need to be sent to record runtime evidence in the `.http` file.

## Threat model

### 1. What can I reach without a token?

The registration, login, refresh, and logout actions are marked `[AllowAnonymous]`. Restaurant search, restaurant details, and menu reads are also public. Swagger is available only in Development. The other API routes use the fallback authenticated-user policy or controller-level `[Authorize]`. The `/admin` branch also checks for an authenticated user before its API-key middleware.

The public routes are intentional: accounts need to register and sign in, and customers need to browse before placing an order. Refresh and logout require a refresh token in the request body rather than an access token.

### 2. What can I reach with the wrong token?

The Day 62 role and resource checks limit order placement to Customers, menu changes to the Restaurant role and the restaurant's owner, and order actions to the customer, restaurant, or courier associated with that order. A Courier token cannot create menu items, and a Restaurant token cannot change another restaurant's menu. These denials should return 403. The matching successful and denied requests are listed in `AddisEats.Api.http`; runtime results will be recorded there after testing.

### 3. What happens if I change an order ID?

The controller looks up an order before checking ownership. An unknown ID returns 404. A known order that belongs to somebody else returns 403. This prevents access to another customer's order, but it does reveal whether an order ID exists. The API keeps this 404-before-403 behavior because Day 62 explicitly asks for it; the `.http` examples compare the two outcomes.

### 4. What happens if I send extra fields?

`RegisterRequest` has only full name, phone, and password. Registration assigns the Customer role in server code, so a submitted `role: "Restaurant"` is not bound and the created account remains a Customer. `CreateOrderRequest` has no `customerId` or `totalEtb`: the customer ID comes from the authenticated token and prices and totals are calculated by the service. Unknown JSON properties are ignored. A submitted `restaurantId` on a menu item is also not part of `MenuItemRequest`; the route chooses the restaurant and the owner handler checks it.

These are code-review findings. The Day 63 hostile requests will be used to record the actual responses in the `.http` file.

### 5. What happens if I send far too much?

Restaurant paging rejects a page size above 100 with 400. Each order item quantity is limited to 50, but the `Items` collection has no maximum count yet. There is no application-level request-body limit or rate limit yet; the API is using the server's default request-body limit. Login, order creation, and other requests are not currently rate limited. These gaps are Day 63 work.

### 6. What does an error tell me?

The exception handler returns a generic 500 ProblemDetails response with a trace ID rather than an exception message or stack trace. The exception is logged server-side. Login uses the same invalid-credentials response for an unknown phone and a wrong password. The order lookup behavior described above does disclose existence through the difference between 404 and 403. The Day 63 request examples will record the response bodies and headers checked.

## Day 63 check results

The API was started locally in Development on a temporary port. No Module 3 files or frontend were accessed.

- A registered account sent `role: "Restaurant"` and received 201 with role `Customer`.
- An order request included `customerId: 4` and `totalEtb: 1`. It received 201 with the server-calculated total of 455 ETB, and the caller could read the new order using their own token.
- Page size 101 and a 51-item order both returned 400.
- A query with 21 area filters returned 400 with `VALIDATION_FAILED`.
- A 10 MB request body returned 413 with a generic `PAYLOAD_TOO_LARGE` ProblemDetails response.
- An unauthenticated order request returned 401. A customer trying to read another customer's order returned 403; its owner received 200.
- The restaurant owner could add a menu item to their restaurant (201), but not to another restaurant (403). A Courier received 403 when trying to add an item.
- The sixth login attempt in one minute returned 429 with `Retry-After: 60`; a refresh request after that still returned 200. Repeated order requests for one signed-in user also returned 429 with the same retry header.
- A development-origin CORS preflight returned 204 with the configured allow headers. An unlisted origin received no `Access-Control-Allow-Origin` header.
- API responses included the four security headers and did not include `Server`.
- In a separate Production-mode local run, HTTP redirected to HTTPS and the HTTPS response for the production hostname included HSTS with `max-age=2592000`.
- The app started in Development using the new local user secret. The old Day 61 key was rotated and is no longer in tracked settings. The old value remains in existing Git history; no history was rewritten.

The CORS browser check against the Module 3 frontend remains unverified because that folder was not accessed.

## Day 66 — SignalR hub security

- The `/hubs/orders` access token is read from the query string only for that hub path; query strings may be logged, so keep tokens short lived and do not log the token value.
- `OrderHub.Watch` authorizes the order with `OrderOperations.Read` before joining its group, and the hub sends only an order ID and status DTO.
