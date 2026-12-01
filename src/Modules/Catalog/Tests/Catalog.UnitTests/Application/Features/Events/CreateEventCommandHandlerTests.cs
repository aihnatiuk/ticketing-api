using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Catalog.Application;
using Catalog.Application.Abstractions;
using Catalog.Application.Features.Events.CreateEvent;
using Catalog.Application.Features.Venues;
using Catalog.Application.Features.Venues.Common.Layout;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;

namespace Catalog.UnitTests.Application.Features.Events;

public class CreateEventCommandHandlerTests
{
    private readonly Mock<IEventRepository> _eventsMock;
    private readonly Mock<IVenueRepository> _venuesMock;
    private readonly Mock<IVenueLayoutValidator> _layoutValidatorMock;
    private readonly Mock<IUnitOfWork<CatalogModule>> _unitOfWorkMock;
    private readonly CreateEventCommand _command = new(
        Title: "Test event title",
        Description: "Test event description",
        StartsAt: new DateTimeOffset(2026, 12, 1, 18, 0, 0, TimeSpan.Zero),
        EndsAt: new DateTimeOffset(2026, 12, 1, 22, 0, 0, TimeSpan.Zero),
        VenueId: 1,
        Currency: "USD"
    );

    private readonly CancellationToken _cancellationToken = TestContext.Current.CancellationToken;
    private readonly CreateEventCommandHandler _sut;

    public CreateEventCommandHandlerTests()
    {
        _eventsMock = new Mock<IEventRepository>();
        _venuesMock = new Mock<IVenueRepository>();
        _layoutValidatorMock = new Mock<IVenueLayoutValidator>();
        _unitOfWorkMock = new Mock<IUnitOfWork<CatalogModule>>();

        _sut = new CreateEventCommandHandler(
            _eventsMock.Object,
            _venuesMock.Object,
            _layoutValidatorMock.Object,
            _unitOfWorkMock.Object
        );
    }

    [Fact]
    public async Task VenueDoesNotExist_ReturnsVenueNotFoundErrorAndDoesNotSave()
    {
        SetupVenueExists(exists: false);
        Error expectedError = VenueErrors.NotFound(_command.VenueId);

        Result<long> result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task VenueLayoutIsIncomplete_ReturnsLayoutIncompleteErrorAndDoesNotSave()
    {
        SetupVenueExists();
        List<LayoutViolation> violations =
        [
            new LayoutViolation(LayoutViolationCode.NoSections, []),
        ];
        SetupLayout(violations);
        Error expectedError = VenueErrors.LayoutIncomplete(_command.VenueId, violations);

        Result<long> result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
        AssertNotSaved();
    }

    [Fact]
    public async Task CommandIsValid_AddsEventAndReturnsItsId()
    {
        SetupVenueExists();
        SetupLayout(violations: []);
        Event? added = null;
        _eventsMock.Setup(x => x.Add(It.IsAny<Event>())).Callback<Event>(e => added = e);

        Result<long> result = await _sut.HandleAsync(_command, _cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotNull(added);
        Assert.Equal(added.Id, result.Value);
        Assert.Equal(_command.Title, added.Title);
        Assert.Equal(_command.Description, added.Description);
        Assert.Equal(_command.StartsAt, added.StartsAt);
        Assert.Equal(_command.EndsAt, added.EndsAt);
        Assert.Equal(_command.VenueId, added.VenueId);
        Assert.Equal(_command.Currency, added.Currency);
        Assert.Equal(EventStatus.Created, added.Status);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CommandHasNoDescription_AddsEventWithoutDescription()
    {
        SetupVenueExists();
        SetupLayout(violations: []);
        CreateEventCommand command = _command with { Description = null };
        Event? added = null;
        _eventsMock.Setup(x => x.Add(It.IsAny<Event>())).Callback<Event>(e => added = e);

        Result<long> result = await _sut.HandleAsync(command, _cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotNull(added);
        Assert.Null(added.Description);
    }

    private void SetupVenueExists(bool exists = true)
    {
        _venuesMock
            .Setup(x => x.ExistsAsync(_command.VenueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(exists);
    }

    private void SetupLayout(IReadOnlyList<LayoutViolation> violations)
    {
        _layoutValidatorMock
            .Setup(x =>
                x.ValidateAsync(_command.VenueId, It.IsAny<int>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(violations);
    }

    private void AssertNotSaved()
    {
        _eventsMock.Verify(x => x.Add(It.IsAny<Event>()), Times.Never);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
