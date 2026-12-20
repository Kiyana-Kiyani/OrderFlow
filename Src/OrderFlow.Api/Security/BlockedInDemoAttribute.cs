using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OrderFlow.Application.Common.Demo;
using System.Security.Claims;

namespace OrderFlow.Api.Security;

[AttributeUsage(AttributeTargets.Method)]
public sealed class BlockedInDemoAttribute : ActionFilterAttribute
{
    public const string Message = "This action is turned off in the public demo, so the demo stays clean for every visitor.";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!DemoAccounts.IsDemo(context.HttpContext.User.FindFirstValue(ClaimTypes.Email)))
            return;

        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Not available in the demo",
            Detail = Message,
            Instance = context.HttpContext.Request.Path
        })
        { StatusCode = StatusCodes.Status403Forbidden };
    }
}
