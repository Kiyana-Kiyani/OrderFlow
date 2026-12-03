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

        public async ValueTask InitializeAsync()
        {
            // Each test gets its own connection. Before, all tests shared one DbContext from the root
            // provider, so one failed reset left the connection open and broke the next test too.
            var connectionString = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
                .Database.GetConnectionString();

            _connection = new SqlConnection(connectionString);
            await _connection.OpenAsync();

            _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
            {
                TablesToIgnore = new Respawn.Graph.Table[] { "__EFMigrationsHistory" }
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

        // MassTransit's outbox and inbox services work on their tables in the background.
        // Deleting all rows at the same time can deadlock. SQL Server then cancels one side and
        // says "Rerun the transaction", so we do exactly that.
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
