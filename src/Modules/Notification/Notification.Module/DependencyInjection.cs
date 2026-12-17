using Booking.Contracts.IntegrationEvents;
using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Infrastructure.Messaging.Configuration;
using BuildingBlocks.Infrastructure.Persistence;
using Mailtrap;
using Mailtrap.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Module.Channels;
using Notification.Module.Delivery;
using Notification.Module.Domain;
using Notification.Module.Persistence;
using Notification.Module.Persistence.Repositories;
using Notification.Module.Templates.OrderConfirmation;
using Polly;
using Polly.Retry;

namespace Notification.Module;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddPersistence(configuration);
        services.AddIntegrationEventHandlers<NotificationModule>();
        services.AddMessaging<NotificationModule, NotificationDbContext>(
            configuration,
            messaging => messaging.Subscribe<OrderSucceededIntegrationEvent>()
        );
        services.AddDelivery(configuration);

        return services;
    }

    private static IServiceCollection AddDelivery(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<INotificationRenderer, OrderConfirmationRenderer>();
        services.AddScoped<NotificationDispatchService>();
        services.AddHostedService<NotificationDispatcher>();

        IConfigurationSection mailtrapSection = configuration.GetSection(MailtrapEmailOptions.SectionName);

        services
            .AddOptions<MailtrapEmailOptions>()
            .Bind(mailtrapSection)
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.FromEmail),
                $"{MailtrapEmailOptions.SectionName}:{nameof(MailtrapEmailOptions.FromEmail)} is not configured."
            )
            .ValidateOnStart();

        services.AddMailtrapClient(mailtrapSection);
        services
            .AddOptions<MailtrapClientOptions>()
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.ApiToken),
                $"{MailtrapEmailOptions.SectionName}:{nameof(MailtrapClientOptions.ApiToken)} is not configured. "
                    + "Store it in user secrets."
            )
            .ValidateOnStart();

        services.AddResiliencePipeline(
            MailtrapEmailChannel.PipelineKey,
            builder =>
                builder.AddRetry(
                    new RetryStrategyOptions
                    {
                        MaxRetryAttempts = 3,
                        Delay = TimeSpan.FromMilliseconds(500),
                        BackoffType = DelayBackoffType.Exponential,
                        UseJitter = true,
                        ShouldHandle = new PredicateBuilder().Handle<Exception>(MailtrapFailures.IsTransient),
                    }
                )
        );

        services.AddKeyedScoped<INotificationChannel, MailtrapEmailChannel>(NotificationChannel.Email);

        return services;
    }

    private static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("Database");
        if (connectionString is null)
        {
            throw new InvalidOperationException("Connection string 'Database' is not configured.");
        }

        services.AddDbContext<NotificationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sql => sql.MigrationsHistoryTable(TableNames.MigrationsHistoryTable, NotificationDbContext.Schema)
            )
        );
        services.AddScoped<IUnitOfWork<NotificationModule>>(sp => new UnitOfWork<NotificationModule>(
            sp.GetRequiredService<NotificationDbContext>()
        ));
        services.AddScoped<INotificationRepository, NotificationRepository>();

        services.AddMigrationService<NotificationDbContext>();

        return services;
    }
}
