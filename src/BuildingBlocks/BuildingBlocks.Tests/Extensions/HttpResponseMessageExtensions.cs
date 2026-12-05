using Xunit;

namespace BuildingBlocks.Tests.Extensions;

public static class HttpResponseMessageExtensions
{
    public static async Task AssertSuccessStatusCodeAsync(
        this HttpResponseMessage httpResponse,
        CancellationToken cancellationToken = default
    )
    {
        Assert.NotNull(httpResponse);
        if (!httpResponse.IsSuccessStatusCode)
        {
            string content =
                httpResponse.Content != null
                    ? await httpResponse.Content.ReadAsStringAsync(cancellationToken)
                    : string.Empty;

            Assert.True(
                httpResponse.IsSuccessStatusCode,
                $"Expected success status code but got {(int)httpResponse.StatusCode} ({httpResponse.StatusCode})."
                    + Environment.NewLine
                    + $"Response content:{Environment.NewLine}{content}"
            );
        }
    }
}
