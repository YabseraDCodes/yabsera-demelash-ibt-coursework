using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.Common;

namespace AddisEats.Api.Models;

public static class ApiProblemDetails
{
    public static ProblemDetails FromError(Error error, string instance, string traceId)
    {
        return Create(error.Code, error.Status, error.Message, error.Message, instance, traceId: traceId);
    }

    public static ProblemDetails Create(
        string code,
        int status,
        string title,
        string detail,
        string instance,
        IDictionary<string, string[]>? errors = null,
        string? traceId = null)
    {
        var problem = new ProblemDetails
        {
            Type = $"https://addiseats.et/errors/{code.ToLowerInvariant().Replace('_', '-')}",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = instance
        };

        problem.Extensions["code"] = code;
        if (errors != null)
        {
            problem.Extensions["errors"] = errors;
        }

        if (traceId != null)
        {
            problem.Extensions["traceId"] = traceId;
        }

        return problem;
    }
}
