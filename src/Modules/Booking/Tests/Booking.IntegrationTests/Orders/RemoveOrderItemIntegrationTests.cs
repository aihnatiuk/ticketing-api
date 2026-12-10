using Booking.Domain.Entities;
using Booking.Domain.Enums;
using BuildingBlocks.Tests.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Booking.IntegrationTests.Orders;

[Collection(nameof(BookingIntegrationTestsCollection))]
public class RemoveOrderItemIntegrationTests(BookingWebApplicationFactory factory)
    : BookingIntegrationTestBase(factory)
{
    [Fact]
    public async Task RemoveOrderItem_DedicatedSeat_RemovesOrderItemAndReleasesReservation()
    {
        long eventId = 1;
        long[] seatIds = [1, 2];
        decimal singleSeatPrice = 50m;
        Order order = Order.Create(
            userId: Guid.NewGuid(),
            eventId: eventId,
            currency: "USD",
            items: seatIds.Select(id =>
                OrderItem.CreateDedicatedSeat(seatId: id, ticketTypeId: 1, price: singleSeatPrice)
            ),
            now: DateTimeOffset.UtcNow
        );
        DbContext.Orders.Add(order);
        await DbContext.SaveChangesAsync(CancellationToken);
        await GivenReservedDedicatedSeats(eventId, order.Id, seatIds);
        OrderItem removedOrderItem = order.OrderItems[0];

        HttpResponseMessage response = await ApiClient.DeleteAsync(
            TestUrls.GetRemoveOrderItemUrl(order.Id, removedOrderItem.Id),
            CancellationToken
        );

        await response.AssertSuccessStatusCodeAsync(CancellationToken);

        Order updatedOrder = await DbContext
            .Orders.Include(o => o.OrderItems)
            .SingleAsync(CancellationToken);
        Assert.Equal(singleSeatPrice, updatedOrder.TotalPrice);
        Assert.NotEqual(order.Revision, updatedOrder.Revision);
        OrderItem keptOrderItem = Assert.Single(updatedOrder.OrderItems);
        Assert.NotEqual(removedOrderItem.Id, keptOrderItem.Id);

        List<DedicatedSeat> allSeats = await DbContext.DedicatedSeats.ToListAsync(
            CancellationToken
        );
        Assert.Equal(seatIds.Length, allSeats.Count);

        DedicatedSeat releasedSeat = allSeats.First(s =>
            s.CatalogSeatId == removedOrderItem.CatalogRefId
        );
        Assert.Equal(SeatStatus.Available, releasedSeat.Status);
        Assert.Null(releasedSeat.OrderId);

        DedicatedSeat untouchedSeat = allSeats.First(s =>
            s.CatalogSeatId == keptOrderItem.CatalogRefId
        );
        Assert.Equal(SeatStatus.Reserved, untouchedSeat.Status);
        Assert.Equal(order.Id, untouchedSeat.OrderId);
    }

    [Fact]
    public async Task RemoveOrderItem_GeneralAdmission_RemovesOrderItemAndRestoresAvailability()
    {
        long eventId = 1;
        long removedSectionId = 10;
        long keptSectionId = 20;
        int capacity = 10;
        int removedQuantity = 3;
        int keptQuantity = 2;
        decimal ticketPrice = 30m;

        await GivenAvailableGeneralAdmissionSeat(
            eventId,
            removedSectionId,
            capacity,
            availableSeats: capacity - removedQuantity
        );
        await GivenAvailableGeneralAdmissionSeat(
            eventId,
            keptSectionId,
            capacity,
            availableSeats: capacity - keptQuantity
        );
        Order order = Order.Create(
            userId: Guid.NewGuid(),
            eventId: eventId,
            currency: "USD",
            items:
            [
                OrderItem.CreateGeneralAdmission(
                    sectionId: removedSectionId,
                    ticketTypeId: 1,
                    quantity: removedQuantity,
                    price: ticketPrice
                ),
                OrderItem.CreateGeneralAdmission(
                    sectionId: keptSectionId,
                    ticketTypeId: 1,
                    quantity: keptQuantity,
                    price: ticketPrice
                ),
            ],
            now: DateTimeOffset.UtcNow
        );
        DbContext.Orders.Add(order);
        await DbContext.SaveChangesAsync(CancellationToken);
        OrderItem removedOrderItem = order.OrderItems[0];

        HttpResponseMessage response = await ApiClient.DeleteAsync(
            TestUrls.GetRemoveOrderItemUrl(order.Id, removedOrderItem.Id),
            CancellationToken
        );

        await response.AssertSuccessStatusCodeAsync(CancellationToken);

        Order updatedOrder = await DbContext
            .Orders.Include(o => o.OrderItems)
            .SingleAsync(CancellationToken);
        Assert.Equal(keptQuantity * ticketPrice, updatedOrder.TotalPrice);
        Assert.NotEqual(order.Revision, updatedOrder.Revision);
        OrderItem keptOrderItem = Assert.Single(updatedOrder.OrderItems);
        Assert.NotEqual(removedOrderItem.Id, keptOrderItem.Id);
        Assert.Equal(keptSectionId, keptOrderItem.CatalogRefId);

        List<GeneralAdmission> allAdmissions = await DbContext.GeneralAdmissions.ToListAsync(
            CancellationToken
        );
        Assert.Equal(2, allAdmissions.Count);

        GeneralAdmission releasedAdmission = allAdmissions.Single(s =>
            s.CatalogSectionId == removedSectionId
        );
        Assert.Equal(capacity, releasedAdmission.AvailableSeats);

        GeneralAdmission untouchedAdmission = allAdmissions.Single(s =>
            s.CatalogSectionId == keptSectionId
        );
        Assert.Equal(capacity - keptQuantity, untouchedAdmission.AvailableSeats);
    }
}
