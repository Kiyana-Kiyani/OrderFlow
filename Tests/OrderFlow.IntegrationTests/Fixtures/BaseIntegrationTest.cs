using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Api;
using OrderFlow.Infrastructure.Persistence;
using Respawn;

namespace OrderFlow.IntegrationTests.Fixtures
{
    public class BaseIntegrationTest : IClassFixture<IntegrationTestWebFactory>, IAsyncLifetime
    {
        private const int SqlDeadlockErrorNumber = 1205;
        private const int MaxResetAttempts = 5;

        private readonly ISender _sender;
        private readonly IServiceScope _scope;
        protected readonly HttpClient Client;
        private SqlConnection _connection = default!;
        private Respawner _respawner = default!;
        protected readonly WebApplicationFactory<Program> Factory;

        public BaseIntegrationTest(WebApplicationFactory<Program> factory)
        {
            Factory = factory;
            Client = Factory.CreateClient();
            Client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("TestAuth");

            _scope = Factory.Services.CreateScope();
            _sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        }

        protected void ActAs(Guid userId, string role, string? email = null)
        {
            Client.DefaultRequestHeaders.Remove(Features.Auth.TestAuthHandler.UserIdHeader);
            Client.DefaultRequestHeaders.Remove(Features.Auth.TestAuthHandler.RoleHeader);
            Client.DefaultRequestHeaders.Remove(Features.Auth.TestAuthHandler.EmailHeader);
            if (email is not null)
                Client.DefaultRequestHeaders.Add(Features.Auth.TestAuthHandler.EmailHeader, email);
            Client.DefaultRequestHeaders.Add(Features.Auth.TestAuthHandler.UserIdHeader, userId.ToString());
            Client.DefaultRequestHeaders.Add(Features.Auth.TestAuthHandler.RoleHeader, role);
        }

        protected async Task SeedAsync(params object[] entities)
        {
            using var scope = Factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.AddRange(entities);
            await dbContext.SaveChangesAsync();
        }

        public async ValueTask InitializeAsync()
        {
           
            var connectionString = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
                .Database.GetConnectionString();

            _connection = new SqlConnection(connectionString);
            await _connection.OpenAsync();

            _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
            {
                TablesToIgnore = new Respawn.Graph.Table[] { "__EFMigrationsHistory", "Roles" }
            });
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await ResetDatabaseAsync();
            }
            finally
            {
                await _connection.DisposeAsync();
                _scope.Dispose();
            }
        }

        private async Task ResetDatabaseAsync()
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await _respawner.ResetAsync(_connection);
                    return;
                }
                catch (SqlException ex) when (ex.Number == SqlDeadlockErrorNumber && attempt < MaxResetAttempts)
                {
                    await Task.Delay(200 * attempt);
                }
            }
        }
    }
}
