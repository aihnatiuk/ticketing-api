using Booking.Contracts.IntegrationEvents;

namespace Notification.Module.Templates.OrderConfirmation;

/// <summary>
/// The data stored with an order confirmation notification.
/// </summary>
internal sealed record OrderConfirmationPayload(
    long OrderId,
    string Currency,
    decimal TotalPrice,
    IReadOnlyList<OrderConfirmationLine> Lines
);

internal sealed record OrderConfirmationLine(OrderLineType Type, int Quantity, decimal UnitPrice);
