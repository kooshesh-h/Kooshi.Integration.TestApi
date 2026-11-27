namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;

public interface IBankOfCyprusAccountsService
{
    Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountsAsync(
        string subscriptionId,
        string customerAccessToken,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountDetailsAsync(string accountId, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountBalanceAsync(string accountId, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default);

    Task<BankOfCyprusAccountStatementResponse> GetAccountTransactionsAsync(string accountId, DateOnly startDate, DateOnly endDate, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default);
}
