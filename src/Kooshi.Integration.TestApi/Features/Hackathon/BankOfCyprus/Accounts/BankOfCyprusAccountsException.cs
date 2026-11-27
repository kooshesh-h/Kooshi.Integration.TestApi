using System.Net;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;

public sealed class BankOfCyprusAccountsException : Exception
{
    public BankOfCyprusAccountsException(string message, HttpStatusCode? statusCode = null, Exception? innerException = null)
        : base(message, innerException) => StatusCode = statusCode;

    public HttpStatusCode? StatusCode { get; }
}
