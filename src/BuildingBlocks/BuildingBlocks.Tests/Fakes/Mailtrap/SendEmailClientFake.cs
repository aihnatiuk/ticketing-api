using System.Collections.Concurrent;
using Mailtrap.Emails;
using Mailtrap.Emails.Requests;
using Mailtrap.Emails.Responses;

namespace BuildingBlocks.Tests.Fakes.Mailtrap;

public sealed class SendEmailClientFake : ISendEmailClient
{
    public ConcurrentQueue<SendEmailRequest> CapturedRequests { get; } = new();

    public Uri ResourceUri => new("https://example.com");

    public Task<SendEmailResponse> Send(SendEmailRequest request, CancellationToken cancellationToken = default)
    {
        CapturedRequests.Enqueue(request);
        return Task.FromResult(new SuccessfulSendEmailResponse("test-message") as SendEmailResponse);
    }

    private sealed record SuccessfulSendEmailResponse : SendEmailResponse
    {
        public SuccessfulSendEmailResponse(string messageId)
        {
            Success = true;
            MessageIds.Add(messageId);
        }
    }
}
