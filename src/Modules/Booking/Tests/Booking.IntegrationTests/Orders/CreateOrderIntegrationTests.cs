using System.Net;
using System.Net.Http.Json;
using Booking.Application.Features.Orders.Common;
using Booking.Application.Features.Orders.CreateOrder;
using Booking.Domain.Entities;
using Booking.Domain.Enums;
using BuildingBlocks.Tests.Extensions;
using Catalog.Contracts.Responses;
using Microsoft.EntityFrameworkCore;

namespace Booking.IntegrationTests.Orders;

[Collection(nameof(BookingIntegrationTestsCollection))]
public class CreateOrderIntegrationTests(BookingWebApplicationFactory factory)
    : BookingIntegrationTestBase(factory)
{
    private const int DefaultConcurrentRequests = 2;

    [Fact]
    public async Task CreateOrder_DedicatedSeats_ReservesSeats()
    {
        long eventId = 1;
        long ticketTypeId = 1;
        decimal seatPrice = 50m;
        long[] orderedSeatIds = [101, 102];
        long notOrderedSeatId = 103;

        await GivenAvailableDedicatedSeats(eventId, [.. orderedSeatIds, notOrderedSeatId]);
        GivenCatalogEventPricing(
            eventId,
            seatPrices: orderedSeatIds
                .Select(id => new SeatPriceResponse(id, ticketTypeId, seatPrice))
                .ToArray()
        );

        CreateOrderCommand command = BuildCommand(
            eventId,
            seats: [.. orderedSeatIds.Select(id => new DedicatedSeatRequestDto(id, ticketTypeId))]
        );

        HttpResponseMessage response = await SendAsync(command);

        await response.AssertSuccessStatusCodeAsync(CancellationToken);

        Order order = await DbContext.Orders.SingleAsync(CancellationToken);
        Assert.Equal(orderedSeatIds.Length * seatPrice, order.TotalPrice);

        List<DedicatedSeat> allEventSeats = await DbContext
            .DedicatedSeats.Where(s => s.EventId == eventId)
            .ToListAsync(CancellationToken);

        Assert.All(
            allEventSeats.Where(s => orderedSeatIds.Contains(s.CatalogSeatId)),
            seat =>
            {
                Assert.Equal(SeatStatus.Reserved, seat.Status);
                Assert.Equal(order.Id, seat.OrderId);
            }
        );

        DedicatedSeat availableSeat = Assert.Single(
            allEventSeats,
            s => s.Status == SeatStatus.Available
        );
        Assert.Null(availableSeat.OrderId);
        Assert.Equal(notOrderedSeatId, availableSeat.CatalogSeatId);
    }

    [Fact]
    public async Task CreateOrder_GeneralAdmission_DecrementsAvailableSeats()
    {
        long eventId = 1;
        long sectionId = 10;
        long ticketTypeId = 1;
        decimal ticketPrice = 30m;
        int capacity = 10;
        int orderedQuantity = 3;

        await GivenAvailableGeneralAdmissionSeat(eventId, sectionId, capacity);
        GivenCatalogEventPricing(
            eventId,
            admissionPrices:
            [
                new GeneralAdmissionPriceResponse(sectionId, ticketTypeId, ticketPrice),
            ]
        );

        CreateOrderCommand command = BuildCommand(
            eventId,
            admissions: [new GeneralAdmissionRequestDto(sectionId, ticketTypeId, orderedQuantity)]
        );

        HttpResponseMessage response = await SendAsync(command);

        await response.AssertSuccessStatusCodeAsync(CancellationToken);

        Order order = await DbContext.Orders.SingleAsync(CancellationToken);
        Assert.Equal(orderedQuantity * ticketPrice, order.TotalPrice);

        GeneralAdmission generalAdmission = await DbContext.GeneralAdmissions.SingleAsync(
            CancellationToken
        );
        Assert.Equal(capacity, generalAdmission.TotalSeats);
        Assert.Equal(capacity - orderedQuantity, generalAdmission.AvailableSeats);
    }

    [Fact]
    public async Task CreateOrder_SameSeatOrderedConcurrently_ReservesForOneOrderOnly()
    {
        long eventId = 1;
        long seatId = 101;
        long ticketTypeId = 1;

        await GivenAvailableDedicatedSeats(eventId, seatId);
        GivenCatalogEventPricingForConcurrentRequests(
            eventId,
            seatPrices: [new SeatPriceResponse(seatId, ticketTypeId, 50m)]
        );

        CreateOrderCommand command = BuildCommand(
            eventId,
            seats: [new DedicatedSeatRequestDto(seatId, ticketTypeId)]
        );

        HttpResponseMessage[] responses = await SendConcurrentlyAsync(command);

        HttpResponseMessage succeeded = Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.All(
            responses.Where(r => r != succeeded),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode)
        );

        Order succeededOrder = await DbContext.Orders.SingleAsync(CancellationToken);
        DedicatedSeat reservedSeat = await DbContext.DedicatedSeats.SingleAsync(CancellationToken);
        Assert.Equal(SeatStatus.Reserved, reservedSeat.Status);
        Assert.Equal(succeededOrder.Id, reservedSeat.OrderId);
    }

    [Fact]
    public async Task CreateOrder_LastGeneralAdmissionOrderedConcurrently_SellsOnce()
    {
        long eventId = 1;
        long sectionId = 1;
        long ticketTypeId = 1;

        await GivenAvailableGeneralAdmissionSeat(eventId, sectionId, capacity: 1);
        GivenCatalogEventPricingForConcurrentRequests(
            eventId,
            admissionPrices: [new(sectionId, ticketTypeId, 50m)]
        );

        CreateOrderCommand command = BuildCommand(
            eventId,
            admissions: [new(sectionId, ticketTypeId, Quantity: 1)]
        );

        HttpResponseMessage[] responses = await SendConcurrentlyAsync(command);

        HttpResponseMessage succeeded = Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.All(
            responses.Where(r => r != succeeded),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode)
        );

        Assert.Equal(1, await DbContext.Orders.CountAsync(CancellationToken));
        GeneralAdmission generalAdmission = await DbContext.GeneralAdmissions.SingleAsync(
            CancellationToken
        );
        Assert.Equal(0, generalAdmission.AvailableSeats);
    }

    private static CreateOrderCommand BuildCommand(
        long eventId,
        DedicatedSeatRequestDto[]? seats = null,
        GeneralAdmissionRequestDto[]? admissions = null
    ) => new(eventId, new OrderItemsRequestDto(seats ?? [], admissions ?? []));

    private Task<HttpResponseMessage> SendAsync(CreateOrderCommand command) =>
        ApiClient.PostAsJsonAsync(TestUrls.Orders, command, CancellationToken);

    private Task<HttpResponseMessage[]> SendConcurrentlyAsync(CreateOrderCommand command) =>
        Task.WhenAll(
            Enumerable.Range(0, DefaultConcurrentRequests).Select(_ => SendAsync(command))
        );

    private void GivenCatalogEventPricingForConcurrentRequests(
        long eventId,
        IReadOnlyCollection<SeatPriceResponse>? seatPrices = null,
        IReadOnlyCollection<GeneralAdmissionPriceResponse>? admissionPrices = null
    )
    {
        // Pricing is requested only after availability checks passed and before reservation.
        // This code makes test deterministic by ensuring that all concurrent requests see
        // the same seats as Available and proceed with the reservation.
        int arrivedRequests = 0;
        TaskCompletionSource allRequestsArrived = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        GivenCatalogEventPricing(
            eventId,
            seatPrices,
            admissionPrices,
            onResponse: async () =>
            {
                if (Interlocked.Increment(ref arrivedRequests) == DefaultConcurrentRequests)
                {
                    allRequestsArrived.SetResult();
                }

                await allRequestsArrived.Task.WaitAsync(
                    TimeSpan.FromSeconds(1000),
                    CancellationToken
                );
            }
        );
    }
}
