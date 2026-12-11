using AddisEats.Api.Services;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IOrderService, OrderService>();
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
            "The request could not be read.", context.HttpContext.Request.Path, errors);

        return new BadRequestObjectResult(problem);
    };
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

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
        _ => ("INTERNAL_ERROR", "Server error", "The request could not be completed.")
    };

    httpContext.Response.ContentType = "application/problem+json";
    await httpContext.Response.WriteAsJsonAsync(
        ApiProblemDetails.Create(code, status, title, detail, httpContext.Request.Path));
});

app.MapControllers();

app.Run();
