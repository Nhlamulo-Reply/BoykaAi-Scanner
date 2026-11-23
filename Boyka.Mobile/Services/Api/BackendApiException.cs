using System.Net;

namespace Boyka.Mobile.Services.Api;

public sealed class BackendApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public BackendApiException(HttpStatusCode statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }
}
