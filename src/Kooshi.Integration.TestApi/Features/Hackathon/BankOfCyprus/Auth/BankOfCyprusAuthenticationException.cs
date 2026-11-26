namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed class BankOfCyprusAuthenticationException : Exception
{
    public BankOfCyprusAuthenticationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
