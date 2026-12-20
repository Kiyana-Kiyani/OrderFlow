using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using OrderFlow.Api.Middleware;
using OrderFlow.Api.Security;
using OrderFlow.Api.Swagger;
using OrderFlow.Application;
using OrderFlow.Contracts.Hubs;
using OrderFlow.Infrastructure.Authentication;
using OrderFlow.Infrastructure.DependencyInjection;
using OrderFlow.Infrastructure.Persistence.Seed;
using Serilog;
using Serilog.Events;
using System.Text.Json.Serialization;

namespace OrderFlow.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .CreateBootstrapLogger();

            try
            {
                Log.Information("Starting web application...");

                var builder = WebApplication.CreateBuilder(args);

                builder.Host.UseSerilog((context, services, configuration) =>
                {
                    configuration
                        .MinimumLevel.Information()
                        .ReadFrom.Configuration(context.Configuration)
                        .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", LogEventLevel.Warning)
                        .Enrich.FromLogContext()
                        .Enrich.WithProperty("Application", "OrderApi")
                        .ReadFrom.Services(services)
                        .WriteTo.Console();

                    var seqUrl = context.Configuration["Seq:Url"];
                    if (!string.IsNullOrWhiteSpace(seqUrl))
                        configuration.WriteTo.Seq(seqUrl);
                });

                builder.Services.AddInfrastructure(builder.Configuration);

                builder.Services.AddApplication();

                builder.Services.AddControllers()
                    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen(options =>
                {
                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        In = ParameterLocation.Header,
                        Description = "Please enter a valid token",
                        BearerFormat = "JWT",
                        Scheme = "Bearer",
                        Name = "Authorization",
                        Type = SecuritySchemeType.Http,

                    });
                    options.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                    });

                    options.OperationFilter<GlobalExceptionOperationFilter>();
                });

                builder.Services.AddHealthChecks()
                    .AddSqlServer(
                        builder.Configuration.GetConnectionString("Default")!,
                        failureStatus: HealthStatus.Unhealthy,
                        name: "sqlserver",
                        tags: new[] { "ready" });
                builder.Services.AddFrontendCors(builder.Configuration);
                builder.Services.AddAuthRateLimiting(builder.Configuration);
                builder.Services.AddProxyForwardedHeaders();
                builder.Services.Configure<AuthFeatureOptions>(builder.Configuration.GetSection(AuthFeatureOptions.SectionName));
                builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
                if (builder.Configuration.GetValue<bool>("Seed:DemoData:Enabled"))
                    builder.Services.AddHostedService<DemoDataResetService>();

                var app = builder.Build();

                app.UseForwardedHeaders();

                app.UseMiddleware<GlobalExceptionMiddleware>();

                app.UseSerilogRequestLogging();

                _ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

                var seedOptions = app.Configuration.GetSection(SeedOptions.SectionName).Get<SeedOptions>() ?? new SeedOptions();
                await DatabaseInitializer.InitializeAsync(
                    app.Services,
                    migrateDatabase: app.Configuration.GetValue<bool>("Database:MigrateOnStartup"),
                    seedOptions);

                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }

                app.UseCors(CorsSetup.PolicyName);
                app.UseHttpsRedirection();
                app.UseAuthentication();
                app.UseAuthorization();
                app.UseRateLimiter();
                app.MapControllers();

                app.MapHub<OrderHub>("/hubs/orders").RequireAuthorization();


                app.MapHealthChecks("/health/live", new HealthCheckOptions
                {
                    Predicate = _ => false
                });

                app.MapHealthChecks("/health/ready", new HealthCheckOptions
                {
                    Predicate = healthCheck => healthCheck.Tags.Contains("ready")
                });

                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}