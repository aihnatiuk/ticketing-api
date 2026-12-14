using BuildingBlocks.Contracts;

namespace Booking.Contracts.IntegrationEvents;

/// <summary>
/// An order was paid for and is now confirmed.
/// </summary>
/// <param name="OrderId">The paid order.</param>
/// <param name="UserId">The user who placed the order.</param>
/// <param name="CustomerEmail">The address the order confirmation should be delivered to.</param>
/// <param name="EventId">The Catalog event the tickets are for.</param>
/// <param name="Currency">Currency code of all prices in the event.</param>
/// <param name="TotalPrice">The total price of the order.</param>
/// <param name="Lines">The purchased items.</param>
[IntegrationEvent(IBookingModule.Name, "order-succeeded")]
public sealed record OrderSucceededIntegrationEvent(
    long OrderId,
    Guid UserId,
    string CustomerEmail,
    long EventId,
    string Currency,
    decimal TotalPrice,
    IReadOnlyList<OrderLine> Lines
);

/// <summary>
/// A purchased order item.
/// </summary>
/// <param name="Type">The kind of the item, e.g. a dedicated seat or a general admission ticket.</param>
/// <param name="TicketTypeId">The Catalog ticket type of the item.</param>
/// <param name="Quantity">The number of tickets.</param>
/// <param name="UnitPrice">The price of a single ticket.</param>
public sealed record OrderLine(string Type, long TicketTypeId, int Quantity, decimal UnitPrice);
