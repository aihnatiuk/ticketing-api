using Booking.Domain.Entities;
using Booking.Domain.Enums;
using BuildingBlocks.Domain.Exceptions;

namespace Booking.UnitTests.Domain.Entities;

public class OrderTests
{
    private static DateTimeOffset Now => DateTimeOffset.UtcNow;

    [Fact]
    public void Create_SetsOrderPropertiesAndExpiration()
    {
        DateTimeOffset createdTime = Now;
        Order order = Order.Create(
            userId: Guid.NewGuid(),
            eventId: 1,
            currency: "USD",
            items: null,
            createdTime
        );

        Assert.Equal(createdTime, order.CreatedAt);
        Assert.Equal(order.CreatedAt.Add(Order.ExpirationTimeout), order.ExpiresAt);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(0, order.TotalPrice);
        Assert.Empty(order.OrderItems);
    }

    [Fact]
    public void Create_WithItems_AddsItemsAndCalculatesTotalPrice()
    {
        OrderItem[] items =
        [
            OrderItem.CreateDedicatedSeat(seatId: 1, ticketTypeId: 10, price: 25m),
            OrderItem.CreateGeneralAdmission(
                sectionId: 2,
                ticketTypeId: 20,
                quantity: 3,
                price: 15m
            ),
        ];

        Order order = Order.Create(
            userId: Guid.NewGuid(),
            eventId: 1,
            currency: "USD",
            items: items,
            Now
        );

        Assert.Equal(70m, order.TotalPrice);
        Assert.Equal(items, order.OrderItems);
    }

    [Fact]
    public void AddItems_WhenOrderIsPending_AddsItemsAndRecalculatesTotalPriceAndRevision()
    {
        Order order = CreateOrder();
        OrderItem item = OrderItem.CreateGeneralAdmission(
            sectionId: 2,
            ticketTypeId: 20,
            quantity: 2,
            price: 15m
        );
        int initialRevision = order.Revision;

        order.AddItems([item]);

        Assert.Equal([item], order.OrderItems);
        Assert.Equal(30m, order.TotalPrice);
        Assert.Equal(initialRevision + 1, order.Revision);
    }

    [Fact]
    public void AddItems_WhenDedicatedSeatIsAlreadyInOrder_ThrowsAndKeepsOrderUnchanged()
    {
        OrderItem existingSeat = OrderItem.CreateDedicatedSeat(
            seatId: 1,
            ticketTypeId: 10,
            price: 25m
        );
        Order order = CreateOrder(existingSeat);
        int initialRevision = order.Revision;
        OrderItem duplicateSeat = OrderItem.CreateDedicatedSeat(
            seatId: 1,
            ticketTypeId: 20,
            price: 30m
        );

        Assert.Throws<DomainInvariantException>(() => order.AddItems([duplicateSeat]));

        Assert.Equal([existingSeat], order.OrderItems);
        Assert.Equal(25m, order.TotalPrice);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void AddItems_WhenDedicatedSeatIsDuplicatedInInput_ThrowsAndKeepsOrderUnchanged()
    {
        Order order = CreateOrder();
        int initialRevision = order.Revision;

        const long duplicateSeatId = 1;
        OrderItem firstSeat = OrderItem.CreateDedicatedSeat(
            seatId: duplicateSeatId,
            ticketTypeId: 10,
            price: 25m
        );
        OrderItem duplicateSeat = OrderItem.CreateDedicatedSeat(
            seatId: duplicateSeatId,
            ticketTypeId: 20,
            price: 30m
        );

        Assert.Throws<DomainInvariantException>(() => order.AddItems([firstSeat, duplicateSeat]));

        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.TotalPrice);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void RemoveItem_WhenItemExists_RemovesItAndRecalculatesTotalPriceAndRevision()
    {
        OrderItem removedItem = OrderItem.CreateGeneralAdmission(
            sectionId: 2,
            ticketTypeId: 20,
            quantity: 2,
            price: 15m
        );
        OrderItem remainingItem = OrderItem.CreateDedicatedSeat(
            seatId: 1,
            ticketTypeId: 10,
            price: 25m
        );
        Order order = CreateOrder(removedItem, remainingItem);
        int initialRevision = order.Revision;

        bool removed = order.RemoveItem(removedItem.Id);

        Assert.True(removed);
        Assert.Equal([remainingItem], order.OrderItems);
        Assert.Equal(25m, order.TotalPrice);
        Assert.NotEqual(initialRevision, order.Revision);
    }

    [Fact]
    public void RemoveItem_WhenItemDoesNotExist_ReturnsFalseWithoutChangingOrder()
    {
        Order order = CreateOrder(
            OrderItem.CreateDedicatedSeat(seatId: 1, ticketTypeId: 10, price: 25m)
        );
        int initialRevision = order.Revision;

        bool removed = order.RemoveItem(itemId: 999);

        Assert.False(removed);
        Assert.Equal(25m, order.TotalPrice);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void StartPayment_WhenOrderIsPending_SetsPaymentAndIncrementsRevision()
    {
        Order order = CreateOrder();
        int initialRevision = order.Revision;

        order.StartPayment(paymentId: 123);

        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(123, order.PaymentId);
        Assert.NotEqual(initialRevision, order.Revision);
    }

    [Fact]
    public void StartPayment_WhenOrderIsAlreadyProcessing_ThrowsAndKeepsPaymentUnchanged()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);
        int initialRevision = order.Revision;

        Assert.Throws<DomainInvariantException>(() => order.StartPayment(paymentId: 456));

        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(123, order.PaymentId);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void MarkPaid_WhenPaymentIsProcessing_SetsPaidAndIncrementsRevision()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);
        int initialRevision = order.Revision;

        order.MarkPaid();

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.NotEqual(initialRevision, order.Revision);
    }

    [Fact]
    public void MarkPaid_WhenOrderIsPending_ThrowsAndKeepsOrderUnchanged()
    {
        Order order = CreateOrder();
        int initialRevision = order.Revision;

        Assert.Throws<DomainInvariantException>(() => order.MarkPaid());

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.PaymentId);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void AddItems_WhenOrderIsNotPending_ThrowsAndKeepsOrderUnchanged()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);
        int initialRevision = order.Revision;
        OrderItem item = OrderItem.CreateDedicatedSeat(seatId: 1, ticketTypeId: 10, price: 25m);

        Assert.Throws<DomainInvariantException>(() => order.AddItems([item]));

        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.TotalPrice);
        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void RemoveItem_WhenOrderIsNotPending_ThrowsAndKeepsOrderUnchanged()
    {
        OrderItem item = OrderItem.CreateDedicatedSeat(seatId: 1, ticketTypeId: 10, price: 25m);
        Order order = CreateOrder(item);
        order.StartPayment(paymentId: 123);
        int initialRevision = order.Revision;

        Assert.Throws<DomainInvariantException>(() => order.RemoveItem(item.Id));

        Assert.Equal([item], order.OrderItems);
        Assert.Equal(25m, order.TotalPrice);
        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void FailPayment_WhenOrderIsNotProcessing_ThrowsAndKeepsOrderUnchanged()
    {
        Order order = CreateOrder();
        int initialRevision = order.Revision;

        Assert.Throws<DomainInvariantException>(() => order.FailPayment(failedAttempts: 1, Now));

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.PaymentId);
        Assert.Equal(initialRevision, order.Revision);
    }

    [Fact]
    public void FailPayment_WhenAttemptsRemain_ReturnsToPendingAndClearsPayment()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);
        DateTimeOffset initialExpiration = order.ExpiresAt;
        int initialRevision = order.Revision;

        bool attemptsExhausted = order.FailPayment(
            failedAttempts: Order.MaxPaymentAttempts - 1,
            Now
        );

        Assert.False(attemptsExhausted);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.PaymentId);
        Assert.Equal(initialExpiration, order.ExpiresAt);
        Assert.NotEqual(initialRevision, order.Revision);
    }

    [Fact]
    public void FailPayment_WhenAttemptsAreExhausted_MarksFailedAndReturnsTrue()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);
        int initialRevision = order.Revision;

        bool attemptsExhausted = order.FailPayment(failedAttempts: Order.MaxPaymentAttempts, Now);

        Assert.True(attemptsExhausted);
        Assert.Equal(OrderStatus.PaymentFailed, order.Status);
        Assert.Null(order.PaymentId);
        Assert.NotEqual(initialRevision, order.Revision);
    }

    [Fact]
    public void FailPayment_WhenRetryWindowWouldExceedExpiration_ExtendsExpiration()
    {
        Order order = CreateOrder();
        order.StartPayment(paymentId: 123);

        DateTimeOffset now = order.ExpiresAt.Subtract(Order.PaymentRetryWindow).AddSeconds(1);

        bool attemptsExhausted = order.FailPayment(
            failedAttempts: Order.MaxPaymentAttempts - 1,
            now
        );

        Assert.False(attemptsExhausted);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(
            Order.ExpirationTimeout + Order.PaymentRetryWindow,
            order.ExpiresAt - order.CreatedAt
        );
    }

    [Fact]
    public void IsExpired_WhenExpirationIsInFuture_ReturnsFalse()
    {
        Order order = CreateOrder();

        Assert.False(order.IsExpired(order.CreatedAt));
    }

    [Fact]
    public void IsExpired_WhenExpirationIsInPast_ReturnsTrue()
    {
        Order order = CreateOrder();

        Assert.True(order.IsExpired(order.ExpiresAt.AddSeconds(1)));
    }

    private static Order CreateOrder(params OrderItem[] items)
    {
        return Order.Create(
            userId: Guid.NewGuid(),
            eventId: 1,
            currency: "USD",
            items: items,
            now: Now
        );
    }
}
