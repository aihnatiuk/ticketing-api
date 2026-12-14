namespace Notification.Module.Delivery;

/// <summary>
/// A notification turned into content a channel can send. A channel uses the parts it supports,
/// e.g. an SMS channel would only use <see cref="TextBody"/>.
/// </summary>
internal sealed record RenderedNotification(string Subject, string TextBody, string HtmlBody);
