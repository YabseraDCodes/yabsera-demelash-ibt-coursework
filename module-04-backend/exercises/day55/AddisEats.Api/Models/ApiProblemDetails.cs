using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Models;

public static class ApiProblemDetails
{
    public static ProblemDetails Create(
        string code,
        int status,
        string title,
        string detail,
        string instance,
        IDictionary<string, string[]>? errors = null)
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

        return problem;
    }
}
