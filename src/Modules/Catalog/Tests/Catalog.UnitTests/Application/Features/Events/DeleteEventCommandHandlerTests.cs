using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Catalog.Application;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Events;
using Catalog.Application.Features.Events.DeleteEvent;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.Application.Features.Events;

public class DeleteEventCommandHandlerTests
{
    private readonly Mock<IEventRepository> _eventsMock;
    private readonly Mock<IUnitOfWork<CatalogModule>> _unitOfWorkMock;
    private readonly DeleteEventCommand _command = new DeleteEventCommand(EventId: 1);

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly DeleteEventCommandHandler _sut;

    public DeleteEventCommandHandlerTests()
    {
        _eventsMock = new Mock<IEventRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork<CatalogModule>>();

        _sut = new DeleteEventCommandHandler(_eventsMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task EventNotFound_ReturnsNotFoundError()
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
    public async Task EventIsPublished_ReturnsCannotDeleteError()
    {
        Event eventStub = SetupEvent();
        eventStub.Publish();
        Error expectedError = EventErrors.CannotDelete(eventStub.Id, eventStub.Status);

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(result.Error, expectedError);
    }

    [Fact]
    public async Task EventCanBeDeleted_ReturnsSuccess()
    {
        Event eventStub = SetupEvent();

        Result result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        _eventsMock.Verify(x => x.Remove(eventStub), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
}
