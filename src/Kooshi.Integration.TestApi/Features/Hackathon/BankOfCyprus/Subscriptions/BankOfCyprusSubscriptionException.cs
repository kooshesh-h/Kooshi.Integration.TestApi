using System.Net;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

public sealed class BankOfCyprusSubscriptionException : Exception
{
    public BankOfCyprusSubscriptionException(string message, HttpStatusCode? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public HttpStatusCode? StatusCode { get; }
}
