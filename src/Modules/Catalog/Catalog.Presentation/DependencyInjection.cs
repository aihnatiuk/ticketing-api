using Catalog.Application;
using Catalog.Infrastructure;
using Catalog.Presentation.Caching;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCatalogApplication();
        services.AddCatalogInfrastructure(configuration);

        services
            .AddControllers(options =>
            {
                options.CacheProfiles.Add(
                    CacheProfiles.DefaultPublic,
                    new CacheProfile { Duration = 30, Location = ResponseCacheLocation.Any }
                );
                options.CacheProfiles.Add(
                    CacheProfiles.Never,
                    new CacheProfile { Location = ResponseCacheLocation.None, NoStore = true }
                );
                options.CacheProfiles.Add(
                    CacheProfiles.ShortLivedPublic,
                    new CacheProfile { Duration = 5, Location = ResponseCacheLocation.Any }
                );
            })
            .AddApplicationPart(typeof(DependencyInjection).Assembly);

        return services;
    }
}
