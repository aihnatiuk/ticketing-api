using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Catalog.Application;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Events;
using Catalog.Application.Features.Events.UpdateEvent;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Catalog.UnitTests.Application.Features.Events;

public class UpdateEventCommandHandlerTests
{
    private readonly Mock<IEventRepository> _eventsMock;
    private readonly Mock<IUnitOfWork<CatalogModule>> _unitOfWorkMock;
    private readonly UpdateEventCommand _command = new(
        Id: 1,
        Title: "Updated event title",
        Description: "Updated event description",
        StartsAt: new DateTimeOffset(2026, 12, 1, 18, 0, 0, TimeSpan.Zero),
        EndsAt: new DateTimeOffset(2026, 12, 1, 22, 0, 0, TimeSpan.Zero),
        Currency: "EUR"
    );

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly UpdateEventCommandHandler _sut;

    public UpdateEventCommandHandlerTests()
    {
        _eventsMock = new Mock<IEventRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork<CatalogModule>>();

        _sut = new UpdateEventCommandHandler(_eventsMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task EventDoesNotExist_ReturnsNotFoundErrorAndDoesNotSave()
    {
        _eventsMock
            .Setup(x => x.GetByIdAsync(_command.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event?)null);
        Error expectedError = EventErrors.NotFound(_command.Id);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EventIsPublishedAndCurrencyChanges_ReturnsCannotChangeCurrencyErrorAndDoesNotSave()
    {
        Event eventStub = SetupPublishedEvent(currency: "USD");
        Error expectedError = EventErrors.CannotChangeCurrency(eventStub.Id, eventStub.Status);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        Assert.Equal("USD", eventStub.Currency);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EventIsPublishedAndCurrencyIsUnchanged_UpdatesEvent()
    {
        Event eventStub = SetupPublishedEvent(currency: _command.Currency);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        AssertUpdated(eventStub);
        Assert.Equal(EventStatus.Published, eventStub.Status);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EventIsInCreatedStatusAndCurrencyChanges_UpdatesEvent()
    {
        Event eventStub = SetupEvent(currency: "USD");

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        AssertUpdated(eventStub);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConcurrentModificationOnSave_ReturnsConcurrentModificationError()
    {
        Event eventStub = SetupEvent(currency: "USD");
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
        SetupEvent(currency: "USD");
        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.HandleAsync(_command, _cancellationToken)
        );
    }

    private Event GetEventStub(string currency)
    {
        return new Event()
        {
            Id = _command.Id,
            Title = "Test event title",
            Description = "Test event description",
            StartsAt = DateTimeOffset.UtcNow.AddDays(2),
            EndsAt = DateTimeOffset.UtcNow.AddDays(4),
            VenueId = 1,
            Currency = currency,
        };
    }

    private Event SetupEvent(string currency)
    {
        Event eventStub = GetEventStub(currency);
        _eventsMock
            .Setup(x => x.GetByIdAsync(_command.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eventStub);

        return eventStub;
    }

    private Event SetupPublishedEvent(string currency)
    {
        Event eventStub = SetupEvent(currency);
        eventStub.Publish();

        return eventStub;
    }

    private void AssertUpdated(Event eventStub)
    {
        Assert.Equal(_command.Title, eventStub.Title);
        Assert.Equal(_command.Description, eventStub.Description);
        Assert.Equal(_command.StartsAt, eventStub.StartsAt);
        Assert.Equal(_command.EndsAt, eventStub.EndsAt);
        Assert.Equal(_command.Currency, eventStub.Currency);
    }
}
