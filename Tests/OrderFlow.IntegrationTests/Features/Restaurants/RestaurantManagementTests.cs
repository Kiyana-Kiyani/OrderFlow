using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.Restaurant.GetRestaurantById;
using OrderFlow.Application.Features.Restaurant.GetRestaurants;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Restaurants;

public class RestaurantManagementTests : BaseIntegrationTest
{
    private readonly Guid _ownerId = Guid.NewGuid();

    public RestaurantManagementTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetById_ShouldReturnTheRestaurant()
    {
        var restaurant = await SeedRestaurantAsync();

        var response = await Client.GetFromJsonAsync<GetRestaurantByIdResponse>($"/api/v1/restaurants/{restaurant.Id}", Ct);

        response!.Name.Should().Be("Pasta House");
        response.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetById_ForAnUnknownRestaurant_ShouldReturn404()
    {
        var response = await Client.GetAsync($"/api/v1/restaurants/{Guid.NewGuid()}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PublicList_ShouldNotShowDeactivatedRestaurants()
    {
        var open = await SeedRestaurantAsync("Open Kitchen");
        var closed = await SeedRestaurantAsync("Closed Kitchen");
        ActAs(_ownerId, "Owner");
        (await Client.PatchAsync($"/api/v1/restaurants/{closed.Id}/deactivate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var list = await Client.GetFromJsonAsync<List<GetRestaurantsResponse>>("/api/v1/restaurants", Ct);

        list!.Select(r => r.Id).Should().Contain(open.Id).And.NotContain(closed.Id, "a deactivated restaurant is hidden from customers");
    }

    [Fact]
    public async Task Owner_CanDeactivateAndActivateTheirRestaurant()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(_ownerId, "Owner");

        (await Client.PatchAsync($"/api/v1/restaurants/{restaurant.Id}/deactivate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAsync(restaurant.Id)).IsActive.Should().BeFalse();

        (await Client.PatchAsync($"/api/v1/restaurants/{restaurant.Id}/activate", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAsync(restaurant.Id)).IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Owner_CanChangeNameAndDescription()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(_ownerId, "Owner");

        (await Client.PatchAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/name", "  Pasta Palace ", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.PatchAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/description", "Fresh pasta every day", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var saved = await LoadAsync(restaurant.Id);
        saved.Name.Should().Be("Pasta Palace");
        saved.Description.Should().Be("Fresh pasta every day");
    }

    [Fact]
    public async Task ChangeName_ToAnEmptyName_ShouldReturn400()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.PatchAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/name", "", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Owner_CanChangeTheAddress_UsingTheRestaurantIdFromTheUrl()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.PatchAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/address",
            new { NewAddress = "Berlin Kreuzberg", NewLatitude = 52.49, NewLongitude = 13.40 }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await LoadAsync(restaurant.Id);
        saved.Address.Should().Be("Berlin Kreuzberg");
        saved.Latitude.Should().Be(52.49);
    }

    [Fact]
    public async Task AnotherOwner_CannotEditTheRestaurant()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(Guid.NewGuid(), "Owner");

        var response = await Client.PatchAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/name", "Stolen Name", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAsync(restaurant.Id)).Name.Should().Be("Pasta House");
    }

    [Fact]
    public async Task Admin_CanEditAnyRestaurant()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(Guid.NewGuid(), "Admin");

        var response = await Client.PatchAsync($"/api/v1/restaurants/{restaurant.Id}/deactivate", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Customer_CannotEditARestaurant()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(Guid.NewGuid(), "Customer");

        var response = await Client.PatchAsync($"/api/v1/restaurants/{restaurant.Id}/deactivate", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_CanDeleteTheirRestaurant_AndGets204()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.DeleteAsync($"/api/v1/restaurants/{restaurant.Id}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetAsync($"/api/v1/restaurants/{restaurant.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnotherOwner_CannotDeleteTheRestaurant()
    {
        var restaurant = await SeedRestaurantAsync();
        ActAs(Guid.NewGuid(), "Owner");

        var response = await Client.DeleteAsync($"/api/v1/restaurants/{restaurant.Id}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Restaurant> SeedRestaurantAsync(string name = "Pasta House")
    {
        var restaurant = new Restaurant(_ownerId, name, "Berlin Mitte", 52.52, 13.405);
        await SeedAsync(restaurant);
        return restaurant;
    }

    private async Task<Restaurant> LoadAsync(Guid id)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Restaurants.AsNoTracking().SingleAsync(r => r.Id == id, Ct);
    }
}
