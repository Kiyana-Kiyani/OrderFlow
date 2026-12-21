using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace OrderFlow.Api.Security;

public static class RateLimitingSetup
{
    public const string AuthPolicy = "auth";
    public const string DemoPolicy = "demo";

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            AddPerIpPolicy(options, AuthPolicy, configuration, "RateLimiting:Auth", defaultLimit: 10);
            AddPerIpPolicy(options, DemoPolicy, configuration, "RateLimiting:Demo", defaultLimit: 30);

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Too many attempts. Please wait a minute and try again.",
                    Instance = context.HttpContext.Request.Path
                };
                await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            };
        });

        return services;
    }

    private static void AddPerIpPolicy(RateLimiterOptions options, string policyName, IConfiguration configuration,
        string section, int defaultLimit)
    {
        var permitLimit = configuration.GetValue($"{section}:PermitLimit", defaultLimit);
        var windowSeconds = configuration.GetValue($"{section}:WindowSeconds", 60);

        options.AddPolicy(policyName, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0
                }));
    }
}
