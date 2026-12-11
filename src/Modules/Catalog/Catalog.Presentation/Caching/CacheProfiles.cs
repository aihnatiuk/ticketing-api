using Catalog.Contracts;

namespace Catalog.Presentation.Caching;

public static class CacheProfiles
{
    public const string DefaultPublic = $"{ICatalogModule.Name}.DefaultPublic";
    public const string ShortLivedPublic = $"{ICatalogModule.Name}.ShortLivedPublic";
    public const string Never = $"{ICatalogModule.Name}.Never";
}
