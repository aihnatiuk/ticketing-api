namespace Notification.Module.Channels;

/// <summary>
/// Email settings of the module.
/// </summary>
internal sealed class MailtrapEmailOptions
{
    public const string SectionName = "Notifications:Mailtrap";

    public string FromEmail { get; init; } = string.Empty;

    public string FromName { get; init; } = string.Empty;
}
