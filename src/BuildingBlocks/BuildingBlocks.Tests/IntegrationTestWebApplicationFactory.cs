using System.Data.Common;
using BuildingBlocks.Infrastructure.Messaging.Outbox;
using BuildingBlocks.Infrastructure.Messaging.RabbitMq;
using BuildingBlocks.Infrastructure.Persistence;
using BuildingBlocks.Tests.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Notification.Module.Channels;
using Notification.Module.Delivery;
using Respawn;
using Testcontainers.MsSql;
using Xunit;

namespace BuildingBlocks.Tests;

public class IntegrationTestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>
    /// Module integration tests won't run a message broker container and won't test event publishing and consuming.
    /// This is going to be handled by a smaller set of e2e tests.
    /// These excluded services, however, are going to be tested separately to ensure that they function correctly.
    /// </summary>
    private static readonly HashSet<Type> ServicesToRemove =
    [
        typeof(RabbitMqConsumerHostedService<>),
        typeof(OutboxProcessor<,>),
        typeof(NotificationDispatcher),
    ];

    private readonly MsSqlContainer _dbContainer = MsSqlContainerFactory.CreateContainer();
    private DbConnection? _dbConnection;

    private Respawner? _respawner;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.UseEnvironment("IntegrationTest");
        builder.UseSetting("ConnectionStrings:Database", _dbContainer.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", bool.TrueString);
        builder.UseSetting($"{MailtrapEmailOptions.SectionName}:ApiToken", "token-to-pass-validation");

        builder.ConfigureTestServices(services =>
        {
            ServiceDescriptor[] servicesToRemove =
            [
                .. services.Where(s =>
                    s.ServiceType == typeof(IHostedService)
                    && s.ImplementationType is { } implementationType
                    && ServicesToRemove.Contains(
                        implementationType.IsGenericType
                            ? implementationType.GetGenericTypeDefinition()
                            : implementationType
                    )
                ),
            ];

            foreach (ServiceDescriptor service in servicesToRemove)
            {
                services.Remove(service);
            }

            ConfigureModuleTestServices(services);
        });
    }

    /// <summary>
    /// Lets a module-specific factory override services of the test host.
    /// </summary>
    protected virtual void ConfigureModuleTestServices(IServiceCollection services) { }

    public async ValueTask InitializeAsync()
    {
        await _dbContainer.StartAsync();

        _dbConnection = new SqlConnection(_dbContainer.GetConnectionString());
        await _dbConnection.OpenAsync();

        // Ensure the server is up and the db schema is populated before building the respawner.
        StartServer();
        _respawner = await Respawner.CreateAsync(
            _dbConnection,
            new RespawnerOptions
            {
                TablesToIgnore = [TableNames.MigrationsHistoryTable],
                DbAdapter = DbAdapter.SqlServer,
            }
        );
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _dbConnection!.DisposeAsync();
        await _dbContainer.DisposeAsync();
    }

    public Task ResetDatabaseAsync() => _respawner!.ResetAsync(_dbConnection!);
}
