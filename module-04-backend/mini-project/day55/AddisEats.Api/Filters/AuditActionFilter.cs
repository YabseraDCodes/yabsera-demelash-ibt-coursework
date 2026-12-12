using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Filters;

public class AuditActionFilter : IActionFilter
{
    private readonly ILogger<AuditActionFilter> _logger;

    public AuditActionFilter(ILogger<AuditActionFilter> logger)
    {
        _logger = logger;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var actionName = context.ActionDescriptor.DisplayName;
        _logger.LogInformation("Starting {ActionName} with arguments {@Arguments}",
            actionName, context.ActionArguments);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        var statusCode = context.Result is ObjectResult result
            ? result.StatusCode ?? StatusCodes.Status200OK
            : StatusCodes.Status200OK;

        _logger.LogInformation("Finished {ActionName} with status {StatusCode}",
            context.ActionDescriptor.DisplayName, statusCode);
    }
}
