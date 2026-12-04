using BuildingBlocks.Tests;
using Catalog.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Booking.IntegrationTests;

/// <summary>
/// Test host for the Booking module.
/// </summary>
public sealed class BookingWebApplicationFactory : IntegrationTestWebApplicationFactory
{
    public Mock<ICatalogModule> CatalogModuleMock { get; } = new();

    protected override void ConfigureModuleTestServices(IServiceCollection services)
    {
        // Keep this module's tests independent from other modules.
        services.Replace(ServiceDescriptor.Singleton(CatalogModuleMock.Object));
    }
}
