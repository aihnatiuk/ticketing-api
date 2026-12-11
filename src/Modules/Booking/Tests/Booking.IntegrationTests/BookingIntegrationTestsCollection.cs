namespace Booking.IntegrationTests;

[CollectionDefinition(nameof(BookingIntegrationTestsCollection))]
public class BookingIntegrationTestsCollection
    : ICollectionFixture<BookingWebApplicationFactory> { }
