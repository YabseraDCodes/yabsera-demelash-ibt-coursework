using AddisEats.Api.Models;

namespace AddisEats.Api.Middleware;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;

    public ApiKeyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.ContainsKey("X-Api-Key"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblemDetails.Create(
                "API_KEY_REQUIRED", 401, "API key required",
                "Send an X-Api-Key header to use the admin area.",
                context.Request.Path, traceId: context.TraceIdentifier));
            return;
        }

        await _next(context);
    }
}
