using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Booking.Contracts.IntegrationEvents;
using Notification.Module.Delivery;
using Notification.Module.Domain;

namespace Notification.Module.Templates.OrderConfirmation;

/// <summary>
/// Renders the order confirmation notification from the order data.
/// </summary>
internal sealed class OrderConfirmationRenderer : INotificationRenderer
{
    public string TemplateKey => NotificationTemplates.OrderConfirmation;

    public RenderedNotification Render(OutboundNotification notification)
    {
        OrderConfirmationPayload? payload = JsonSerializer.Deserialize<OrderConfirmationPayload>(notification.Payload);
        if (payload is null)
        {
            throw new JsonException($"Notification {notification.Id} has an empty payload.");
        }

        string subject = $"Your order #{payload.OrderId} is confirmed";

        var text = new StringBuilder();
        text.AppendLine($"Thank you! Your order #{payload.OrderId} has been paid and confirmed.");
        text.AppendLine();
        foreach (OrderConfirmationLine line in payload.Lines)
        {
            text.AppendLine(
                $"{line.Quantity}x {DescribeType(line.Type)} - {FormatMoney(line.UnitPrice, payload.Currency)}"
            );
        }

        text.AppendLine();
        text.AppendLine($"Total: {FormatMoney(payload.TotalPrice, payload.Currency)}");

        var html = new StringBuilder();
        html.Append($"<h1>Order #{payload.OrderId} confirmed</h1>");
        html.Append("<p>Thank you! Your order has been paid and confirmed.</p><ul>");
        foreach (OrderConfirmationLine line in payload.Lines)
        {
            string description = WebUtility.HtmlEncode(
                $"{line.Quantity}x {DescribeType(line.Type)} - {FormatMoney(line.UnitPrice, payload.Currency)}"
            );
            html.Append($"<li>{description}</li>");
        }

        html.Append("</ul>");
        html.Append(
            $"<p><strong>Total: {WebUtility.HtmlEncode(FormatMoney(payload.TotalPrice, payload.Currency))}</strong></p>"
        );

        return new RenderedNotification(subject, text.ToString(), html.ToString());
    }

    private static string DescribeType(OrderLineType type) =>
        type switch
        {
            OrderLineType.DedicatedSeat => "seat",
            OrderLineType.GeneralAdmission => "general admission ticket",
        };

    private static string FormatMoney(decimal amount, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount:0.00} {currency}");
}
