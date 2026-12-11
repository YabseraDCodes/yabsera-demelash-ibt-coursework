# AddisEats API

This is the Web API project for the Day 54 exercise. It is a small project for practicing controllers, dependency injection, options, and middleware order.

## Run the project

From this folder, run:

```powershell
dotnet run
```

## Swagger

With the `http` launch profile, open [http://localhost:5174/swagger](http://localhost:5174/swagger).

## Endpoints

| Method and route | Result |
| --- | --- |
| `GET /api/v1/health` | 200 with the current UTC time and environment name |
| `GET /api/v1/payments/provider` | 200 with the active payment provider name |
| `GET /api/v1/delivery` | 200 with the delivery values from configuration |
| `GET /api/v1/protected` | 200 for an authenticated request, or 401 without authentication |

## What I learned

### Clock lifetimes

For this experiment, `Clock` temporarily returned a time captured when it was created. I made two requests for each lifetime:

| Lifetime | First request | Second request |
| --- | --- | --- |
| Transient | Changed time | Changed time |
| Scoped | Changed time | Changed time |
| Singleton | Same time | Same time |

Transient creates a new instance each time it is requested, while scoped reuses one instance during a single HTTP request; since this endpoint asks for the clock once, both returned a new time on each request. Singleton keeps one instance for the whole app, so both requests returned the same captured time.

The app now uses `Clock`, which returns `DateTime.UtcNow`, registered as scoped.

### Missing service registration

I removed the payment provider registration and requested `/api/v1/payments/provider`. The exception message was:

```text
System.InvalidOperationException: Unable to resolve service for type 'AddisEats.Api.Services.IPaymentProvider' while attempting to activate 'AddisEats.Api.Controllers.PaymentsController'.
```

The message showed me which interface registration was missing. I restored the registration after recording it.

### Middleware order

I temporarily put `UseAuthorization` before `UseAuthentication`, then requested the protected endpoint without authentication. It returned 401. Authentication must run first so the app can identify the user before authorization checks access. This project has no sign-in endpoint, so I only tried an unauthenticated request.

## Files in this exercise

| File | What it does |
| --- | --- |
| `Program.cs` | Registers the exercise services and puts authentication before authorization in the request pipeline. |
| `Controllers/HealthController.cs` | Returns the current UTC time and environment name. |
| `Controllers/PaymentsController.cs` | Shows which payment provider is registered. |
| `Controllers/DeliveryController.cs` | Returns delivery settings through `IOptions<DeliveryOptions>`. |
| `Controllers/ProtectedController.cs` | Requires an authenticated user. |
| `Services/IClock.cs` and `Services/Clock.cs` | Define and provide the current UTC time. |
| `Services/IPaymentProvider.cs` and provider classes | Define a payment provider and let the app switch implementations through one registration. The exercise providers return `true` as local examples; they do not contact a payment service. |
| `DeliveryOptions.cs` and `appsettings.json` | Define and store the delivery settings. |

For Exercise 5, the payment provider changed from TeleBirr to CBE Birr by changing the provider type on the `AddScoped` line in `Program.cs`. `PaymentsController` still asks for `IPaymentProvider`, so its code did not need to change.
