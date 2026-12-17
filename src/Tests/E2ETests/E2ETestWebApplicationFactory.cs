using System.Data.Common;
using BuildingBlocks.Infrastructure.Messaging.RabbitMq;
using BuildingBlocks.Infrastructure.Persistence;
using BuildingBlocks.Tests.Containers;
using BuildingBlocks.Tests.Fakes.Mailtrap;
using Mailtrap;
using Mailtrap.Emails;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;
using Notification.Module.Channels;
using Respawn;
using Testcontainers.MsSql;
using Testcontainers.RabbitMq;

namespace E2ETests;

public sealed class E2ETestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer = MsSqlContainerFactory.CreateContainer();
    private readonly RabbitMqContainer _rabbitMqContainer = RabbitMqContainerFactory.CreateContainer();

    private DbConnection? _dbConnection;
    private Respawner? _respawner;

    public ISendEmailClient MailtrapSendEmailClient { get; set; } = new SendEmailClientFake();

    private static void UseRabbitMqSettings(IWebHostBuilder builder, RabbitMqContainer container)
    {
        static string Key(string property) => $"{RabbitMqOptions.SectionName}:{property}";

        builder.UseSetting($"{Key(nameof(RabbitMqOptions.HostName))}", container.Hostname);
        builder.UseSetting($"{Key(nameof(RabbitMqOptions.Port))}", container.GetMappedPublicPort().ToString());
        builder.UseSetting($"{Key(nameof(RabbitMqOptions.UserName))}", RabbitMqContainerFactory.UserName);
        builder.UseSetting($"{Key(nameof(RabbitMqOptions.Password))}", RabbitMqContainerFactory.Password);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.UseEnvironment("E2ETest");
        builder.UseSetting("ConnectionStrings:Database", _dbContainer.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", bool.TrueString);
        builder.UseSetting($"{MailtrapEmailOptions.SectionName}:ApiToken", "token-to-pass-validation");

        UseRabbitMqSettings(builder, _rabbitMqContainer);

        builder.ConfigureTestServices(services =>
        {
            var mailtrapClientMock = new Mock<IMailtrapClient>(MockBehavior.Strict);
            mailtrapClientMock.Setup(m => m.Email()).Returns(() => MailtrapSendEmailClient);
            services.RemoveAll<IMailtrapClient>();
            services.AddSingleton(mailtrapClientMock.Object);
        });
    }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_dbContainer.StartAsync(), _rabbitMqContainer.StartAsync());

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
        await _rabbitMqContainer.DisposeAsync();
    }

    public Task ResetDatabaseAsync() => _respawner!.ResetAsync(_dbConnection!);
}
