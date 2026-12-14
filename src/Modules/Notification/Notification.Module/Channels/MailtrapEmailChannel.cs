using System.Net;
using BuildingBlocks.Domain.Results;
using Mailtrap;
using Mailtrap.Configuration;
using Mailtrap.Core.Exceptions;
using Mailtrap.Emails;
using Mailtrap.Emails.Requests;
using Mailtrap.Emails.Responses;
using Microsoft.Extensions.Options;
using Notification.Module.Delivery;
using Notification.Module.Domain;

namespace Notification.Module.Channels;

/// <summary>
/// Sends email through Mailtrap.
/// </summary>
internal sealed class MailtrapEmailChannel(
    IMailtrapClient client,
    IOptions<MailtrapClientOptions> clientOptions,
    IOptions<MailtrapEmailOptions> emailOptions
) : INotificationChannel
{
    public async Task<Result> SendAsync(
        string recipient,
        RenderedNotification message,
        CancellationToken cancellationToken = default
    )
    {
        MailtrapEmailOptions email = emailOptions.Value;

        SendEmailRequest request = SendEmailRequest
            .Create()
            .From(email.FromEmail, email.FromName)
            .To(recipient)
            .Subject(message.Subject)
            .Text(message.TextBody)
            .Html(message.HtmlBody);

        long? sandboxId = clientOptions.Value.SandboxId;
        ISendEmailClient sender = sandboxId is { } id ? client.Sandbox(id) : client.Email();

        try
        {
            SendEmailResponse? response = await sender.Send(request, cancellationToken);

            return response is { Success: true }
                ? Result.Success()
                : DeliveryErrors.ProviderUnavailable("Mailtrap did not confirm that the email was accepted.");
        }
        catch (RequestValidationException exception)
        {
            // The request itself is invalid. Sending it again cannot help.
            return DeliveryErrors.ProviderRejected(exception.Message);
        }
        catch (HttpRequestFailedException exception)
        {
            return IsPermanent(exception.StatusCode)
                ? DeliveryErrors.ProviderRejected(exception.Message)
                : DeliveryErrors.ProviderUnavailable(exception.Message);
        }
        catch (MailtrapException exception)
        {
            return DeliveryErrors.ProviderUnavailable(exception.Message);
        }
        catch (HttpRequestException exception)
        {
            return DeliveryErrors.ProviderUnavailable(exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return DeliveryErrors.ProviderUnavailable("The request to Mailtrap timed out.");
        }
    }

    private static bool IsPermanent(HttpStatusCode statusCode) =>
        statusCode is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError
        && statusCode
            is not (
                HttpStatusCode.Unauthorized
                or HttpStatusCode.Forbidden
                or HttpStatusCode.RequestTimeout
                or HttpStatusCode.TooManyRequests
            );
}
