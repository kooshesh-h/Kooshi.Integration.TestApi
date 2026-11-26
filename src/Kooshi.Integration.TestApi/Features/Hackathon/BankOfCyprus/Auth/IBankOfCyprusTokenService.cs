namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public interface IBankOfCyprusTokenService
{
    Task<BankOfCyprusAccessToken> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
