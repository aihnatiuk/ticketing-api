namespace E2ETests.ApiClients;

public sealed class PaymentApi(HttpClient httpClient)
{
    public async Task CompletePaymentAsync(long paymentId, CancellationToken cancellationToken)
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsync(
            $"payments/{paymentId}/complete",
            content: null,
            cancellationToken
        );

        await responseMessage.EnsureApiSuccessAsync(cancellationToken);
    }
}
