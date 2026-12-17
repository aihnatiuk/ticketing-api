using BuildingBlocks.Domain.Results;
using Mailtrap;
using Mailtrap.Configuration;
using Mailtrap.Core.Exceptions;
using Mailtrap.Emails;
using Mailtrap.Emails.Requests;
using Mailtrap.Emails.Responses;
using Microsoft.Extensions.Options;
using Notification.Module.Delivery;
using Polly;
using Polly.Registry;

namespace Notification.Module.Channels;

/// <summary>
/// Sends email through Mailtrap.
/// </summary>
internal sealed class MailtrapEmailChannel(
    IMailtrapClient client,
    IOptions<MailtrapClientOptions> clientOptions,
    IOptions<MailtrapEmailOptions> emailOptions,
    ResiliencePipelineProvider<string> pipelineProvider
) : INotificationChannel
{
    public const string PipelineKey = "mailtrap-email";

    private readonly ResiliencePipeline _pipeline = pipelineProvider.GetPipeline(PipelineKey);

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
            SendEmailResponse? response = await _pipeline.ExecuteAsync(
                async token => await sender.Send(request, token),
                cancellationToken
            );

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
            return MailtrapFailures.IsPermanent(exception.StatusCode)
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
}
