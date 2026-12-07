namespace E2ETests;

[CollectionDefinition(nameof(E2ETestsCollection))]
public class E2ETestsCollection : ICollectionFixture<E2ETestWebApplicationFactory> { }
