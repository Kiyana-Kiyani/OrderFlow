using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Contracts.Redis;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;
using StackExchange.Redis;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Couriers;

public class CourierProfileTests : BaseIntegrationTest
{
    private readonly Guid _courierId = Guid.NewGuid();
    private readonly IDatabase _redis;

    public CourierProfileTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _redis = Factory.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
    }

    [Fact]
    public async Task Courier_CanUpdateTheirProfile()
    {
        await SeedAsync(new Courier(_courierId, "New Driver", VehicleType.Bicycle));
        ActAs(_courierId, "Courier");

        var response = await Client.PutAsJsonAsync("/api/v1/couriers/profile", new { Name = "Fast Driver", VehicleType = "Car" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await LoadAsync();
        saved.Name.Should().Be("Fast Driver");
        saved.VehicleType.Should().Be(VehicleType.Car);
    }

    [Fact]
    public async Task UpdateProfile_WithABlankName_ShouldReturn400()
    {
        await SeedAsync(new Courier(_courierId, "New Driver", VehicleType.Bicycle));
        ActAs(_courierId, "Courier");

        var response = await Client.PutAsJsonAsync("/api/v1/couriers/profile", new { Name = "   ", VehicleType = "Car" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateProfile_WithoutACourierProfile_ShouldReturn404()
    {
        ActAs(_courierId, "Courier");

        var response = await Client.PutAsJsonAsync("/api/v1/couriers/profile", new { Name = "Ghost", VehicleType = "Car" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ToggleAvailability_GoingOffline_ShouldRemoveTheCourierFromLiveTracking()
    {
        await SeedAsync(new Courier(_courierId, "Driver", VehicleType.Scooter));
        ActAs(_courierId, "Courier");

        (await Client.PostAsync("/api/v1/couriers/toggle-availability", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAsync()).IsAvailable.Should().BeTrue();

        (await Client.PostAsJsonAsync("/api/v1/couriers/update-location", new { Latitude = 52.52, Longitude = 13.40 }, Ct))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _redis.GeoPositionAsync(CourierRedisKeys.Locations, _courierId.ToString())).Should().NotBeNull();

        (await Client.PostAsync("/api/v1/couriers/toggle-availability", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await LoadAsync()).IsAvailable.Should().BeFalse();
        (await _redis.GeoPositionAsync(CourierRedisKeys.Locations, _courierId.ToString())).Should().BeNull("an offline courier must not get new jobs");
    }

    [Theory]
    [InlineData(91, 13.4)]
    [InlineData(52.5, -181)]
    public async Task UpdateLocation_OutsideTheMap_ShouldReturn400(double latitude, double longitude)
    {
        ActAs(_courierId, "Courier");

        var response = await Client.PostAsJsonAsync("/api/v1/couriers/update-location", new { Latitude = latitude, Longitude = longitude }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Customer_CannotUseCourierEndpoints()
    {
        ActAs(Guid.NewGuid(), "Customer");

        var response = await Client.PostAsync("/api/v1/couriers/toggle-availability", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Courier> LoadAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Couriers.AsNoTracking().SingleAsync(c => c.Id == _courierId, Ct);
    }
}
