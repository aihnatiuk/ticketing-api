using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Results;
using Catalog.Application;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Events;
using Catalog.Application.Features.Events.PublishEvent;
using Catalog.Application.Features.Venues;
using Catalog.Application.Features.Venues.Common.Layout;
using Catalog.Contracts.IntegrationEvents;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Catalog.UnitTests.Application.Features.Events;

public class PublishEventCommandHandlerTests
{
    private readonly Mock<IEventRepository> _eventsMock;
    private readonly Mock<IVenueLayoutValidator> _layoutValidatorMock;
    private readonly Mock<IEventPublishingReader> _publishingReaderMock;
    private readonly Mock<IOutbox<CatalogModule>> _outboxMock;
    private readonly Mock<IUnitOfWork<CatalogModule>> _unitOfWorkMock;
    private readonly PublishEventCommand _command = new PublishEventCommand(EventId: 1);

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly PublishEventCommandHandler _sut;

    public PublishEventCommandHandlerTests()
    {
        _eventsMock = new Mock<IEventRepository>();
        _layoutValidatorMock = new Mock<IVenueLayoutValidator>();
        _publishingReaderMock = new Mock<IEventPublishingReader>();
        _outboxMock = new Mock<IOutbox<CatalogModule>>();
        _unitOfWorkMock = new Mock<IUnitOfWork<CatalogModule>>();

        _sut = new PublishEventCommandHandler(
            _eventsMock.Object,
            _layoutValidatorMock.Object,
            _publishingReaderMock.Object,
            _outboxMock.Object,
            _unitOfWorkMock.Object
        );
    }

    [Fact]
    public async Task EventDoesNotExist_ReturnsNotFoundError()
    {
        _eventsMock
            .Setup(x => x.GetByIdAsync(_command.EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event?)null);
        Error expectedError = EventErrors.NotFound(_command.EventId);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(result.Error, expectedError);
    }

    [Fact]
    public async Task EventIsNotInCreatedStatus_ReturnsNotPublishableError()
    {
        Event eventStub = GetEventStub();
        eventStub.Publish();
        _eventsMock
            .Setup(x => x.GetByIdAsync(_command.EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eventStub);
        Error expectedError = EventErrors.NotPublishable(_command.EventId, eventStub.Status);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(result.Error, expectedError);
    }

    [Fact]
    public async Task VenueLayoutIsIncomplete_ReturnsLayoutIncompleteErrorAndDoesNotPublish()
    {
        Event eventStub = SetupEvent();
        List<LayoutViolation> violations =
        [
            new LayoutViolation(LayoutViolationCode.NoSections, []),
        ];
        SetupLayout(eventStub.VenueId, violations);
        Error expectedError = VenueErrors.LayoutIncomplete(eventStub.VenueId, violations);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        AssertNotPublished(eventStub);
    }

    [Fact]
    public async Task SomeZonesHaveNoPrices_ReturnsPricesIncompleteErrorAndDoesNotPublish()
    {
        Event eventStub = SetupEvent();
        SetupLayout(eventStub.VenueId, violations: []);
        List<long> unpricedZoneIds = [10, 11];
        SetupZonesWithoutPrices(eventStub, unpricedZoneIds);
        Error expectedError = EventErrors.PricesIncomplete(eventStub.Id, unpricedZoneIds);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        AssertNotPublished(eventStub);
    }

    [Fact]
    public async Task AvailabilitySnapshotIsEmpty_ThrowsInvalidOperationExceptionAndDoesNotPublish()
    {
        Event eventStub = SetupEvent();
        SetupLayout(eventStub.VenueId, violations: []);
        SetupZonesWithoutPrices(eventStub, unpricedZoneIds: []);
        SetupAvailability(eventStub.VenueId, new EventAvailabilitySnapshot([], []));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.HandleAsync(_command, _cancellationToken)
        );

        AssertNotPublished(eventStub);
    }

    [Fact]
    public async Task ConcurrentModificationOnSave_ReturnsConcurrentModificationError()
    {
        Event eventStub = SetupHappyPath(
            new EventAvailabilitySnapshot([1, 2], [new GeneralAdmissionAvailability(5, 100)])
        );
        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());
        Error expectedError = EventErrors.ConcurrentModification(eventStub.Id);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
    }

    [Fact]
    public async Task UnexpectedExceptionOnSave_IsNotSwallowed()
    {
        SetupHappyPath(new EventAvailabilitySnapshot([1], []));
        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.HandleAsync(_command, _cancellationToken)
        );
    }

    [Fact]
    public async Task EventIsPublishable_PublishesEventAndSavesIntegrationEventWithAvailability()
    {
        Event eventStub = SetupHappyPath(
            new EventAvailabilitySnapshot(
                [1, 2, 3],
                [new GeneralAdmissionAvailability(5, 100), new GeneralAdmissionAvailability(6, 50)]
            )
        );
        EventPublishedIntegrationEvent? published = null;
        _outboxMock
            .Setup(x => x.Add(It.IsAny<EventPublishedIntegrationEvent>()))
            .Callback<EventPublishedIntegrationEvent>(e => published = e);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Published, eventStub.Status);
        Assert.NotNull(published);
        Assert.Equal(eventStub.Id, published.EventId);
        Assert.Equal([1L, 2L, 3L], published.SeatIds);
        Assert.Equal(
            [new GeneralAdmissionSectionDto(5, 100), new GeneralAdmissionSectionDto(6, 50)],
            published.GeneralAdmissionSections
        );
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AvailabilityHasOnlyOneKindOfSection_PublishesEvent(bool seatsOnly)
    {
        EventAvailabilitySnapshot snapshot = seatsOnly
            ? new EventAvailabilitySnapshot([1, 2], [])
            : new EventAvailabilitySnapshot([], [new GeneralAdmissionAvailability(5, 100)]);
        Event eventStub = SetupHappyPath(snapshot);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(EventStatus.Published, eventStub.Status);
    }

    private Event GetEventStub()
    {
        return new Event()
        {
            Id = _command.EventId,
            Title = "Test event title",
            Description = "Test event description",
            StartsAt = DateTimeOffset.UtcNow.AddDays(2),
            EndsAt = DateTimeOffset.UtcNow.AddDays(4),
            VenueId = 1,
            Currency = "USD",
        };
    }

    private Event SetupEvent()
    {
        Event eventStub = GetEventStub();
        _eventsMock
            .Setup(x => x.GetByIdAsync(_command.EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eventStub);

        return eventStub;
    }

    private void SetupLayout(long venueId, IReadOnlyList<LayoutViolation> violations)
    {
        _layoutValidatorMock
            .Setup(x => x.ValidateAsync(venueId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(violations);
    }

    private void SetupZonesWithoutPrices(Event eventStub, IReadOnlyList<long> unpricedZoneIds)
    {
        _publishingReaderMock
            .Setup(x =>
                x.GetZonesWithoutPricesAsync(
                    eventStub.Id,
                    eventStub.VenueId,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(unpricedZoneIds);
    }

    private void SetupAvailability(long venueId, EventAvailabilitySnapshot snapshot)
    {
        _publishingReaderMock
            .Setup(x => x.GetAvailabilitySnapshotAsync(venueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);
    }

    private Event SetupHappyPath(EventAvailabilitySnapshot snapshot)
    {
        Event eventStub = SetupEvent();
        SetupLayout(eventStub.VenueId, violations: []);
        SetupZonesWithoutPrices(eventStub, unpricedZoneIds: []);
        SetupAvailability(eventStub.VenueId, snapshot);

        return eventStub;
    }

    private void AssertNotPublished(Event eventStub)
    {
        Assert.Equal(EventStatus.Created, eventStub.Status);
        _outboxMock.Verify(x => x.Add(It.IsAny<EventPublishedIntegrationEvent>()), Times.Never);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
