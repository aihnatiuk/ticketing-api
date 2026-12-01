using BuildingBlocks.Domain.Exceptions;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;

namespace Catalog.UnitTests.Domain.Entities;

public class EventTests
{
    [Fact]
    public void NewEvent_HasCreatedStatus()
    {
        Event @event = GetEvent();

        Assert.Equal(EventStatus.Created, @event.Status);
    }

    [Fact]
    public void Publish_EventIsInCreatedStatus_SetsStatusToPublished()
    {
        Event @event = GetEvent();

        @event.Publish();

        Assert.Equal(EventStatus.Published, @event.Status);
    }

    [Fact]
    public void Publish_EventIsAlreadyPublished_ThrowsDomainInvariantExceptionAndKeepsStatus()
    {
        Event @event = GetEvent();
        @event.Publish();

        Assert.Throws<DomainInvariantException>(() => @event.Publish());

        Assert.Equal(EventStatus.Published, @event.Status);
    }

    private static Event GetEvent()
    {
        return new Event()
        {
            Title = "Test event title",
            Description = "Test event description",
            StartsAt = DateTimeOffset.UtcNow.AddDays(2),
            EndsAt = DateTimeOffset.UtcNow.AddDays(4),
            VenueId = 1,
            Currency = "USD",
        };
    }
}
