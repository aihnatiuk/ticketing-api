namespace E2ETests.ApiClients;

public class ApiClientException : Exception
{
    public ApiClientException(string message)
        : base(message) { }

    public ApiClientException(string message, Exception innerException)
        : base(message, innerException) { }
}
