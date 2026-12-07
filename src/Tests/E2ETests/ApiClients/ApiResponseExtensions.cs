using System.Net.Http.Json;

namespace E2ETests.ApiClients;

public static class ApiResponseExtensions
{
    public static async Task<HttpResponseMessage> EnsureApiSuccessAsync(
        this HttpResponseMessage responseMessage,
        CancellationToken cancellationToken
    )
    {
        if (responseMessage.IsSuccessStatusCode)
        {
            return responseMessage;
        }

        string method = responseMessage.RequestMessage?.Method.Method ?? "UNKNOWN";
        string url = responseMessage.RequestMessage?.RequestUri?.ToString() ?? "UNKNOWN";
        string body = await responseMessage.Content.ReadAsStringAsync(cancellationToken);

        throw new ApiClientException(
            $"{method} {url} failed with status {(int)responseMessage.StatusCode} ({responseMessage.StatusCode}). Response body: {body}"
        );
    }

    public static async Task<TResponse> ReadApiResponseAsync<TResponse>(
        this HttpResponseMessage responseMessage,
        CancellationToken cancellationToken
    )
    {
        TResponse? response = await responseMessage.Content.ReadFromJsonAsync<TResponse>(
            cancellationToken
        );

        if (response is null)
        {
            string body = await responseMessage.Content.ReadAsStringAsync(cancellationToken);
            throw new ApiClientException($"Failed to read the response. Response body: {body}");
        }

        return response;
    }
}
