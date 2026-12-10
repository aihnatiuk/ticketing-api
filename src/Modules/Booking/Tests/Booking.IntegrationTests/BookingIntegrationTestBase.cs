using Booking.Domain.Entities;
using Booking.Infrastructure.Persistence;
using BuildingBlocks.Domain.Results;
using BuildingBlocks.Tests;
using Catalog.Contracts;
using Catalog.Contracts.Requests;
using Catalog.Contracts.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Booking.IntegrationTests;

public abstract class BookingIntegrationTestBase : IntegrationTestBase
{
    private readonly BookingWebApplicationFactory _factory;

    protected BookingIntegrationTestBase(BookingWebApplicationFactory factory)
        : base(factory)
    {
        _factory = factory;
        DbContext = Services.GetRequiredService<BookingDbContext>();
        DbContext.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    internal BookingDbContext DbContext { get; }

    protected Mock<ICatalogModule> CatalogModuleMock => _factory.CatalogModuleMock;

    public override async ValueTask InitializeAsync()
    {
        CatalogModuleMock.Reset();
        await base.InitializeAsync();
    }

    protected async Task<DedicatedSeat[]> GivenAvailableDedicatedSeats(
        long eventId,
        params long[] seatIds
    )
    {
        DedicatedSeat[] seats =
        [
            .. seatIds.Select(seatId => new DedicatedSeat
            {
                EventId = eventId,
                CatalogSeatId = seatId,
            }),
        ];

        DbContext.DedicatedSeats.AddRange(seats);
        await DbContext.SaveChangesAsync(CancellationToken);

        return seats;
    }

    protected async Task<DedicatedSeat[]> GivenReservedDedicatedSeats(
        long eventId,
        long orderId,
        params long[] seatIds
    )
    {
        DedicatedSeat[] seats =
        [
            .. seatIds.Select(seatId => new DedicatedSeat
            {
                EventId = eventId,
                CatalogSeatId = seatId,
            }),
        ];

        foreach (DedicatedSeat seat in seats)
        {
            seat.Reserve(orderId);
        }

        DbContext.DedicatedSeats.AddRange(seats);
        await DbContext.SaveChangesAsync(CancellationToken);

        return seats;
    }

    protected async Task<GeneralAdmission> GivenAvailableGeneralAdmissionSeat(
        long eventId,
        long sectionId,
        int capacity,
        int? availableSeats = null
    )
    {
        GeneralAdmission generalAdmission = new()
        {
            EventId = eventId,
            CatalogSectionId = sectionId,
            TotalSeats = capacity,
            AvailableSeats = availableSeats ?? capacity,
        };

        DbContext.GeneralAdmissions.Add(generalAdmission);
        await DbContext.SaveChangesAsync(CancellationToken);

        return generalAdmission;
    }

    protected void GivenCatalogEventPricing(
        long eventId,
        IReadOnlyCollection<SeatPriceResponse>? seatPrices = null,
        IReadOnlyCollection<GeneralAdmissionPriceResponse>? admissionPrices = null,
        string currency = "USD",
        Func<Task>? onResponse = null
    )
    {
        Result<EventPricingResponse> pricing = new EventPricingResponse(
            eventId,
            currency,
            seatPrices ?? [],
            admissionPrices ?? []
        );

        CatalogModuleMock
            .Setup(m =>
                m.GetEventPricingAsync(
                    eventId,
                    It.IsAny<IReadOnlyCollection<SeatPriceRequest>?>(),
                    It.IsAny<IReadOnlyCollection<GeneralAdmissionPriceRequest>?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(async () =>
            {
                if (onResponse is not null)
                {
                    await onResponse();
                }

                return pricing;
            });
    }
}
