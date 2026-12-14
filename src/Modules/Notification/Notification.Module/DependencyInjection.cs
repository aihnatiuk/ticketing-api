using Booking.Contracts.IntegrationEvents;
using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Infrastructure.Messaging.Configuration;
using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Module.Persistence;
using Notification.Module.Persistence.Repositories;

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
