using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OrderFlow.Api.Middleware;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Domain.Exceptions.CustomerOrder;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Middleware;

// Calls the middleware directly with a fake HttpContext, so we can throw any exception we want
// and check exactly what the client would receive. No database or containers are needed.
public class GlobalExceptionMiddlewareTests
{
    private const string SecretDetail = "Server=sql01;Password=hunter2 internal detail";

    [Theory]
    [InlineData(typeof(InvalidOperationException), StatusCodes.Status500InternalServerError)]
    [InlineData(typeof(ArgumentException), StatusCodes.Status400BadRequest)]
    [InlineData(typeof(KeyNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(UnauthorizedAccessException), StatusCodes.Status403Forbidden)]
    [InlineData(typeof(Exception), StatusCodes.Status500InternalServerError)]
    public async Task FrameworkExceptions_ShouldNotLeakTheirMessage(Type exceptionType, int expectedStatus)
    {
        // These exception types are also thrown by .NET, EF Core and other libraries,
        // so their messages can contain internal details and must never reach the client.
        var exception = (Exception)Activator.CreateInstance(exceptionType, SecretDetail)!;

        var (status, body) = await InvokeMiddlewareAsync(exception);

        status.Should().Be(expectedStatus);
        body.GetRawText().Should().NotContain(SecretDetail);
        body.GetProperty("status").GetInt32().Should().Be(expectedStatus);
        body.TryGetProperty("traceId", out _).Should().BeTrue("every error should carry a trace id for support");
    }

    [Fact]
    public async Task OurOwnExceptions_ShouldKeepTheirMessage()
    {
        // Domain and application exceptions are written by us for the user, so their message is safe and useful.
        var (domainStatus, domainBody) = await InvokeMiddlewareAsync(new OrderStateException("Payment is not pending."));
        var (notFoundStatus, notFoundBody) = await InvokeMiddlewareAsync(new NotFoundException("Order", Guid.Empty));
        var (conflictStatus, conflictBody) = await InvokeMiddlewareAsync(new ConflictException("Order was already taken."));

        domainStatus.Should().Be(StatusCodes.Status400BadRequest);
        domainBody.GetProperty("detail").GetString().Should().Be("Payment is not pending.");

        notFoundStatus.Should().Be(StatusCodes.Status404NotFound);
        notFoundBody.GetProperty("detail").GetString().Should().Contain("Order");

        conflictStatus.Should().Be(StatusCodes.Status409Conflict);
        conflictBody.GetProperty("detail").GetString().Should().Be("Order was already taken.");
    }

    [Fact]
    public async Task ConcurrencyConflict_ShouldReturn409_WithSafeMessage()
    {
        // Two users changed the same order at the same time; the RowVersion check rejected the second save.
        // That is a normal conflict the client can fix by reloading, not a server crash.
        var exception = new DbUpdateConcurrencyException(SecretDetail);

        var (status, body) = await InvokeMiddlewareAsync(exception);

        status.Should().Be(StatusCodes.Status409Conflict);
        body.GetRawText().Should().NotContain(SecretDetail);
        body.GetProperty("detail").GetString().Should().Contain("changed");
    }

    [Fact]
    public async Task ValidationException_ShouldReturnFieldErrors()
    {
        // The frontend needs to know WHICH field is wrong, not just one joined message.
        var exception = new ValidationException(new[]
        {
            new ValidationFailure("Items", "'Items' must not be empty."),
            new ValidationFailure("RestaurantId", "'Restaurant Id' must not be empty.")
        });

        var (status, body) = await InvokeMiddlewareAsync(exception);

        status.Should().Be(StatusCodes.Status400BadRequest);
        var errors = body.GetProperty("errors");
        errors.GetProperty("Items")[0].GetString().Should().Be("'Items' must not be empty.");
        errors.GetProperty("RestaurantId")[0].GetString().Should().Be("'Restaurant Id' must not be empty.");
    }

    private static async Task<(int Status, JsonElement Body)> InvokeMiddlewareAsync(Exception exceptionToThrow)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/test";
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw exceptionToThrow,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, document.RootElement.Clone());
    }
}
