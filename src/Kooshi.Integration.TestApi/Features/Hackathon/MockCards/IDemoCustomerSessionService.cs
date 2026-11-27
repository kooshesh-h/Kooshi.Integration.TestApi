namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public interface IDemoCustomerSessionService
{
    bool TryLogin(DemoCustomerLoginRequest request, out DemoCustomerLoginResponse? session);
    bool TryGetCustomerId(string? sessionToken, out string? customerId);
}
