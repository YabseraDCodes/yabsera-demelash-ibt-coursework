using AddisEats.Api.Services;
using AddisEats.Api.Data;
using AddisEats.Api.Common;
using AddisEats.Api.Models;
using AddisEats.Api.Filters;
using AddisEats.Api.Middleware;
using AddisEats.Api.Authorization;
using AddisEats.Api.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Text;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    // Leave room for one five-megabyte image and its multipart form fields.
    options.Limits.MaxRequestBodySize = 6 * 1024 * 1024;
    options.AddServerHeader = false;
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PATCH", "DELETE")
            .WithHeaders("Authorization", "Content-Type", "X-SignalR-User-Agent")
            .AllowCredentials();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers["Retry-After"] = "60";
        return ValueTask.CompletedTask;
    };

    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("orders", context =>
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var partitionKey = userId ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT settings are missing.");

var signingKey = Encoding.UTF8.GetBytes(jwt.SigningKey);
if (signingKey.Length < 32)
{
    throw new InvalidOperationException("The JWT signing key must be at least 32 bytes long.");
}

UserData.Seed();
builder.Services.AddSingleton(jwt);
builder.Services.AddScoped<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path == "/hubs/orders")
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("VerifiedRestaurant", policy => policy
        .RequireRole("Restaurant")
        .RequireClaim("verified", "true"));

    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationHandler, OrderOwnerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, RestaurantOrderHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, CourierOrderHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, RestaurantOwnerHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddSignalR();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API Capstone",
        Version = "v1",
        Description = "Restaurant browsing and food delivery ordering in Addis Ababa."
    });

    options.UseAllOfToExtendReferenceSchemas();
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IOrderService, OrderService>();
var aiEnabled = builder.Configuration.GetValue<bool>("Ai:Enabled");
builder.Services.AddSingleton<IComplaintStore, ComplaintStore>();
builder.Services.AddSingleton<IComplaintQueue, ComplaintQueue>();
builder.Services.AddHttpClient<HostedAiClient>();
if (aiEnabled)
{
    builder.Services.AddTransient<IAiClient>(services => services.GetRequiredService<HostedAiClient>());
}
else
{
    builder.Services.AddSingleton<IAiClient, FakeAiClient>();
}
builder.Services.AddScoped<ComplaintProcessor>();
builder.Services.AddHostedService<ComplaintWorker>();
builder.Services.AddSingleton<IEmailSender, FileEmailSender>();
builder.Services.AddSingleton<ISmsSender, FileSmsSender>();
builder.Services.AddSingleton<INotificationPreferenceStore, NotificationPreferenceStore>();
builder.Services.AddSingleton<EmailTemplateRenderer>();
builder.Services.AddSingleton<INotificationChannel, EmailNotificationChannel>();
builder.Services.AddSingleton<INotificationChannel, SmsNotificationChannel>();
builder.Services.AddSingleton<INotificationDispatcher, NotificationDispatcher>();
builder.Services.AddSingleton<IOrderEventHandler, OrderNotificationHandler>();
builder.Services.AddSingleton<IOrderEventHandler, OrderStatusHubHandler>();
builder.Services.AddSingleton<IOrderEventPublisher, OrderEventDispatcher>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<PhotoService>();
builder.Services.AddScoped<AuditActionFilter>();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

        var problem = ApiProblemDetails.Create(
            "VALIDATION_FAILED", 400, "One or more validation errors occurred.",
            "The request could not be read.", context.HttpContext.Request.Path, errors,
            context.HttpContext.TraceIdentifier);

        return new BadRequestObjectResult(problem);
    };
});

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    if (exception == null)
    {
        return;
    }

    app.Logger.LogError(exception, "Request failed at {Path} with correlation id {CorrelationId}",
        context.Request.Path, context.TraceIdentifier);

    var (code, status, title, detail) = exception switch
    {
        BadHttpRequestException badRequest when badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge =>
            ("PAYLOAD_TOO_LARGE", StatusCodes.Status413PayloadTooLarge,
                "Request body is too large", "The request body exceeds the allowed size."),
        ArgumentException => ("BAD_ARGUMENT", 400, "Invalid argument", "The request contains an invalid argument."),
        UnauthorizedAccessException => ("FORBIDDEN", 403, "Access denied", "You do not have permission to access this resource."),
        KeyNotFoundException => ("RESOURCE_NOT_FOUND", 404, "Resource not found", "The requested resource was not found."),
        PaymentDeclinedException => ("PAYMENT_DECLINED", 402, "Payment declined", "The payment was declined."),
        TimeoutException => ("SERVICE_UNAVAILABLE", 503, "Service unavailable", "A required service is temporarily unavailable."),
        _ => ("INTERNAL_ERROR", 500, "Server error", "The request could not be completed.")
    };

    context.Response.StatusCode = status;
    context.Response.ContentType = "application/problem+json";
    var problem = ApiProblemDetails.Create(code, status, title, detail,
        context.Request.Path, traceId: context.TraceIdentifier);
    await context.Response.WriteAsJsonAsync(problem);
}));

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// app.UseStaticFiles();

app.UseRouting();

app.UseCors("Frontend");

app.UseStatusCodePages(async (StatusCodeContext statusContext) =>
{
    var httpContext = statusContext.HttpContext;
    var status = httpContext.Response.StatusCode;

    var (code, title, detail) = status switch
    {
        400 => ("VALIDATION_FAILED", "Invalid request", "The request could not be read."),
        401 => ("UNAUTHENTICATED", "Authentication required", "Valid credentials are required."),
        403 => ("FORBIDDEN", "Access denied", "You do not have permission to access this resource."),
        404 => ("RESOURCE_NOT_FOUND", "Resource not found", "The requested resource was not found."),
        405 => ("METHOD_NOT_ALLOWED", "Method not allowed", "This HTTP method is not supported for this resource."),
        409 => ("STATE_CONFLICT", "Request conflicts with current state", "The requested change cannot be made in the current state."),
        422 => ("VALUE_INVALID", "Request value is not valid", "The request is understood but cannot be accepted."),
        413 => ("PAYLOAD_TOO_LARGE", "Request body is too large", "The request body exceeds the allowed size."),
        _ => ("INTERNAL_ERROR", "Server error", "The request could not be completed.")
    };

    httpContext.Response.ContentType = "application/problem+json";
    await httpContext.Response.WriteAsJsonAsync(
        ApiProblemDetails.Create(code, status, title, detail, httpContext.Request.Path,
            traceId: httpContext.TraceIdentifier));
});

app.UseMiddleware<RequestBodyLimitMiddleware>();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.Map("/admin", adminApp =>
{
    adminApp.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await next();
    });
    adminApp.UseMiddleware<ApiKeyMiddleware>();
    adminApp.Run(async context => await context.Response.WriteAsync("Admin area"));
});

app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");

app.Run();
