using Booking.Application.Features.Availability.GetAvailability;
using Booking.Application.Features.Orders.Common;
using Booking.Application.Features.Orders.CreateOrder;
using Booking.Application.Features.Orders.InitiatePayment;
using Booking.Domain.Enums;
using BuildingBlocks.Tests.Utils;
using E2ETests.Utils;
using Mailtrap.Emails.Requests;

namespace E2ETests.OrderingTests;

[Collection(nameof(E2ETestsCollection))]
public class OrderCheckoutTests(E2ETestWebApplicationFactory factory) : E2ETestBase(factory)
{
    [Fact]
    public async Task Checkout_WhenPaymentSucceeds_OrderIsPaidAndSeatsAreSold()
    {
        TestScenario.PublishedEvent @event = await TestScenario.GivenEventReadyForOrderingAsync();

        long[] initialSeatIds = [@event.Venue.SeatIds[0], @event.Venue.SeatIds[1]];
        long additionalSeatId = @event.Venue.SeatIds[2];
        const int initialAdmissionQuantity = 3;
        const int additionalAdmissionQuantity = 2;

        OrderDto order = await BookingApi.CreateOrderAsync(
            new CreateOrderCommand(@event.EventId, OrderItems(@event, initialSeatIds, initialAdmissionQuantity)),
            CancellationToken
        );
        Assert.Equal(OrderStatus.Pending, order.Status);

        order = await BookingApi.AddItemsToOrderAsync(
            order.Id,
            OrderItems(@event, [additionalSeatId], additionalAdmissionQuantity),
            CancellationToken
        );

        long removedSeatId = initialSeatIds[0];
        OrderItemDto seatItemToRemove = order.Items.Single(item =>
            item.Type == OrderItemType.DedicatedSeat && item.CatalogRefId == removedSeatId
        );
        order = await BookingApi.RemoveItemFromOrderAsync(order.Id, seatItemToRemove.Id, CancellationToken);

        OrderItemDto admissionItemToRemove = order.Items.Single(item =>
            item.Type == OrderItemType.GeneralAdmission && item.Quantity == additionalAdmissionQuantity
        );
        order = await BookingApi.RemoveItemFromOrderAsync(order.Id, admissionItemToRemove.Id, CancellationToken);

        PaymentInitiatedDto payment = await BookingApi.InitiatePaymentAsync(order.Id, CancellationToken);
        Assert.Equal(order.Id, payment.OrderId);
        order = await BookingApi.GetOrderAsync(order.Id, CancellationToken);
        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(payment.PaymentId, order.PaymentId);

        await PaymentApi.CompletePaymentAsync(payment.PaymentId, CancellationToken);

        long[] soldSeatIds = [initialSeatIds[1], additionalSeatId];
        await Eventually.AssertAsync(
            async timeoutToken =>
            {
                OrderDto paidOrder = await BookingApi.GetOrderAsync(order.Id, timeoutToken);
                Assert.Equal(OrderStatus.Paid, paidOrder.Status);

                AvailabilityDto? availability = await BookingApi.GetAvailabilityAsync(@event.EventId, timeoutToken);
                Assert.NotNull(availability);
                Dictionary<long, SeatStatus> statuses = availability.DedicatedSeats.ToDictionary(
                    s => s.SeatId,
                    s => s.Status
                );
                Assert.All(soldSeatIds, id => Assert.Equal(SeatStatus.Sold, statuses[id]));
                Assert.Equal(SeatStatus.Available, statuses[removedSeatId]);

                GeneralSeatAvailabilityDto admission = Assert.Single(
                    availability.GeneralAdmission,
                    section => section.SectionId == @event.Venue.GeneralAdmissionSectionId
                );
                Assert.Equal(
                    @event.Venue.GeneralAdmissionCapacity - initialAdmissionQuantity,
                    admission.AvailableSeats
                );
            },
            CancellationToken
        );
        await Eventually.AssertAsync(
            timeoutToken =>
            {
                Assert.Single(
                    MailtrapEmailClientFake.CapturedRequests,
                    r =>
                        r.Subject is { } subject
                        && subject.Contains(order.Id.ToString())
                        && subject.Contains("confirmed")
                );

                return Task.CompletedTask;
            },
            CancellationToken
        );
    }

    private static OrderItemsRequestDto OrderItems(
        TestScenario.PublishedEvent @event,
        long[] seatIds,
        int admissionQuantity
    )
    {
        long ticketTypeId = @event.TicketTypeIds[0];

        return new OrderItemsRequestDto(
            DedicatedSeats: seatIds.Select(id => new DedicatedSeatRequestDto(id, ticketTypeId)).ToArray(),
            GeneralAdmissions:
            [
                new GeneralAdmissionRequestDto(@event.Venue.GeneralAdmissionSectionId, ticketTypeId, admissionQuantity),
            ]
        );
    }
}
