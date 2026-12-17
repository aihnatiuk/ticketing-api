using System.Net;
using Mailtrap.Core.Exceptions;

namespace Notification.Module.Channels;

/// <summary>
/// Decides whether a failed Mailtrap call can succeed when repeated.
/// </summary>
internal static class MailtrapFailures
{
    public static bool IsTransient(Exception exception) =>
        exception switch
        {
            RequestValidationException => false,
            HttpRequestFailedException failed => !IsPermanent(failed.StatusCode),
            MailtrapException => true,
            HttpRequestException => true,
            OperationCanceledException => true,
            _ => false,
        };

    public static bool IsPermanent(HttpStatusCode statusCode) =>
        statusCode is >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError
        && statusCode
            is not (
                HttpStatusCode.Unauthorized
                or HttpStatusCode.Forbidden
                or HttpStatusCode.RequestTimeout
                or HttpStatusCode.TooManyRequests
            );
}
