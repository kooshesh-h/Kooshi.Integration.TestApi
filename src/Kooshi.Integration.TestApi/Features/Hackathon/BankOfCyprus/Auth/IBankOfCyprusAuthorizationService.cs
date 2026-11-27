namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public interface IBankOfCyprusAuthorizationService
{
    BankOfCyprusAuthorizationUrl CreateAuthorizationUrl(string subscriptionId);

    bool TryConsumeState(string state, out string subscriptionId);
}
