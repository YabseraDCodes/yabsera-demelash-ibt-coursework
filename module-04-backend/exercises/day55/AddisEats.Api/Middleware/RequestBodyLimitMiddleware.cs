using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;

namespace AddisEats.Api.Middleware;

public class RequestBodyLimitMiddleware
{
    private const long DefaultBodyLimit = 2 * 1024 * 1024;
    private readonly RequestDelegate _next;

    public RequestBodyLimitMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature != null && !sizeFeature.IsReadOnly)
        {
            var endpointLimit = context.GetEndpoint()?.Metadata
                .GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize;

            var maxBodySize = endpointLimit ?? DefaultBodyLimit;
            sizeFeature.MaxRequestBodySize = maxBodySize;

            if (context.Request.ContentLength > maxBodySize)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                return;
            }
        }

        await _next(context);
    }
}
