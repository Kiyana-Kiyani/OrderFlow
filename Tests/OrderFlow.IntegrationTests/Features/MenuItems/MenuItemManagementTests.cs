using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.MenuItems.GetMenuItemById;
using OrderFlow.Application.Features.MenuItems.GetMenuItems;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.MenuItems;

public class MenuItemManagementTests : BaseIntegrationTest
{
    private readonly Guid _ownerId = Guid.NewGuid();

    public MenuItemManagementTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Anyone_CanReadTheMenu_AndOneItem()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        var anonymous = Factory.CreateClient();

        var menu = await anonymous.GetFromJsonAsync<List<GetMenuItemsResponse>>($"/api/v1/restaurants/{restaurant.Id}/menu-items", Ct);
        var item = await anonymous.GetFromJsonAsync<MenuItemDetailsResponse>($"/api/v1/restaurants/{restaurant.Id}/menu-items/{pasta}", Ct);

        menu!.Should().HaveCount(2);
        item!.Name.Should().Be("Carbonara");
        item.Price.Should().Be(12.5m);
    }

    [Fact]
    public async Task GetItem_ForAnUnknownItem_ShouldReturn404()
    {
        var (restaurant, _) = await SeedMenuAsync();

        var response = await Client.GetAsync($"/api/v1/restaurants/{restaurant.Id}/menu-items/{Guid.NewGuid()}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Owner_CanChangePriceAndDescription()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        ActAs(_ownerId, "Owner");

        (await Client.PatchAsJsonAsync($"{ItemUrl(restaurant, pasta)}/price", 14.9m, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.PatchAsJsonAsync($"{ItemUrl(restaurant, pasta)}/description", "With guanciale", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var saved = await LoadAsync(pasta);
        saved.Price.Should().Be(14.9m);
        saved.Description.Should().Be("With guanciale");
    }

    [Fact]
    public async Task ChangePrice_ToZero_ShouldReturn400()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.PatchAsJsonAsync($"{ItemUrl(restaurant, pasta)}/price", 0m, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await LoadAsync(pasta)).Price.Should().Be(12.5m);
    }

    [Fact]
    public async Task Owner_CanMarkAnItemUnavailableAndAvailable()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        ActAs(_ownerId, "Owner");

        (await Client.PatchAsync($"{ItemUrl(restaurant, pasta)}/unavailable", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAsync(pasta)).IsAvailable.Should().BeFalse();

        (await Client.PatchAsync($"{ItemUrl(restaurant, pasta)}/available", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await LoadAsync(pasta)).IsAvailable.Should().BeTrue();
    }

    [Fact]
    public async Task Owner_CanDeleteAnItem()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.DeleteAsync(ItemUrl(restaurant, pasta), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetAsync(ItemUrl(restaurant, pasta), Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnotherOwner_CannotChangeTheMenu()
    {
        var (restaurant, pasta) = await SeedMenuAsync();
        ActAs(Guid.NewGuid(), "Owner");

        (await Client.PatchAsJsonAsync($"{ItemUrl(restaurant, pasta)}/price", 0.5m, Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client.DeleteAsync(ItemUrl(restaurant, pasta), Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await LoadAsync(pasta)).Price.Should().Be(12.5m);
    }

    [Fact]
    public async Task AddMenuItem_WithADuplicateName_ShouldReturn400()
    {
        var (restaurant, _) = await SeedMenuAsync();
        ActAs(_ownerId, "Owner");

        var response = await Client.PostAsJsonAsync($"/api/v1/restaurants/{restaurant.Id}/menu-items",
            new { Name = "carbonara", Price = 10m }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string ItemUrl(Restaurant restaurant, Guid itemId) => $"/api/v1/restaurants/{restaurant.Id}/menu-items/{itemId}";

    private async Task<(Restaurant Restaurant, Guid PastaId)> SeedMenuAsync()
    {
        var restaurant = new Restaurant(_ownerId, "Pasta House", "Berlin Mitte", 52.52, 13.405);
        var pastaId = restaurant.AddMenuItem("Carbonara", 12.5m, "Classic Roman pasta");
        restaurant.AddMenuItem("Tiramisu", 6m);
        await SeedAsync(restaurant);
        return (restaurant, pastaId);
    }

    private async Task<MenuItem> LoadAsync(Guid id)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.MenuItems.AsNoTracking().SingleAsync(m => m.Id == id, Ct);
    }
}
