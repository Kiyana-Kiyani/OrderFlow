using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Domain.Exceptions;

namespace OrderFlow.Api.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate requestDelegate, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = requestDelegate;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                // If the response already started (e.g. streaming), we can't change the status code anymore.
                if (context.Response.HasStarted)
                {
                    _logger.LogError(ex, "Exception after the response started. Path: {Path}", context.Request.Path);
                    throw;
                }

                var problem = CreateProblemDetails(ex);
                problem.Instance = context.Request.Path;
                problem.Extensions["traceId"] = context.TraceIdentifier;

                if (problem.Status >= StatusCodes.Status500InternalServerError)
                {
                    _logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}, Path: {Path}",
                        context.TraceIdentifier, context.Request.Path);
                }
                else
                {
                    _logger.LogWarning("Request failed with {StatusCode} ({ExceptionType}). TraceId: {TraceId}, Path: {Path}",
                        problem.Status, ex.GetType().Name, context.TraceIdentifier, context.Request.Path);
                }

                context.Response.StatusCode = problem.Status!.Value;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(problem, problem.GetType());
            }
        }

        private static ProblemDetails CreateProblemDetails(Exception ex) => ex switch
        {
            // Validation errors: tell the client which field is wrong.
            ValidationException validation => new ValidationProblemDetails(
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "One or more fields are invalid."
            },

            // Our own exceptions: we wrote these messages for the user, so they are safe to show.
            DomainException => Problem(StatusCodes.Status400BadRequest, "Bad Request", ex.Message),
            NotFoundException => Problem(StatusCodes.Status404NotFound, "Not Found", ex.Message),
            ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict", ex.Message),
            ForbiddenException => Problem(StatusCodes.Status403Forbidden, "Forbidden", ex.Message),

            // Optimistic concurrency: someone else saved the same row first (RowVersion changed).
            DbUpdateConcurrencyException => Problem(StatusCodes.Status409Conflict, "Conflict",
                "The data was changed by someone else. Reload and try again."),

            // Framework exceptions: .NET and libraries also throw these, and their messages can contain
            // internal details (connection strings, table names, keys). Never send their message to the client.
            ArgumentException => Problem(StatusCodes.Status400BadRequest, "Bad Request", "The request contains invalid data."),
            KeyNotFoundException => Problem(StatusCodes.Status404NotFound, "Not Found", "The requested resource was not found."),
            UnauthorizedAccessException => Problem(StatusCodes.Status403Forbidden, "Forbidden", "You are not allowed to perform this action."),

            // Everything else (including InvalidOperationException) is a bug on our side, not a client error.
            _ => Problem(StatusCodes.Status500InternalServerError, "Server Error", "An unexpected error occurred on the server.")
        };

        private static ProblemDetails Problem(int status, string title, string detail) =>
            new() { Status = status, Title = title, Detail = detail };
    }
}
