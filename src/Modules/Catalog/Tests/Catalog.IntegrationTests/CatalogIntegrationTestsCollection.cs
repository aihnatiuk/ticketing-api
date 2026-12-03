using BuildingBlocks.Tests;

namespace Catalog.IntegrationTests;

[CollectionDefinition(nameof(CatalogIntegrationTestsCollection))]
public class CatalogIntegrationTestsCollection
    : ICollectionFixture<IntegrationTestWebApplicationFactory> { }
