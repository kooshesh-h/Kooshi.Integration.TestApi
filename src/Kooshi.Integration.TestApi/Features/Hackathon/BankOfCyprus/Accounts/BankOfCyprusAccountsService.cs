using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;

public sealed class BankOfCyprusAccountsService : IBankOfCyprusAccountsService
{
    private const string AccountsEndpoint = "/df-boc-org-sb/sb/psd2/v1/accounts";
    private const int TransactionCount = 10;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BankOfCyprusAccountsService> _logger;

    public BankOfCyprusAccountsService(IHttpClientFactory httpClientFactory, ILogger<BankOfCyprusAccountsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountsAsync(string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<BankOfCyprusAccountResponse>>(AccountsEndpoint, subscriptionId, customerAccessToken, cancellationToken);

    public Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountDetailsAsync(string accountId, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<BankOfCyprusAccountResponse>>(AccountEndpoint(accountId), subscriptionId, customerAccessToken, cancellationToken);

    public Task<IReadOnlyList<BankOfCyprusAccountResponse>> GetAccountBalanceAsync(string accountId, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<BankOfCyprusAccountResponse>>($"{AccountEndpoint(accountId)}/balance", subscriptionId, customerAccessToken, cancellationToken);

    public Task<BankOfCyprusAccountStatementResponse> GetAccountTransactionsAsync(string accountId, DateOnly startDate, DateOnly endDate, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken = default)
    {
        if (startDate > endDate)
        {
            throw new ArgumentException("The transaction start date cannot be after the end date.");
        }

        var query = $"?startDate={startDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}&endDate={endDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}&maxCount={TransactionCount}";
        return SendAsync<BankOfCyprusAccountStatementResponse>($"{AccountEndpoint(accountId)}/statement{query}", subscriptionId, customerAccessToken, cancellationToken);
    }

    private async Task<TResponse> SendAsync<TResponse>(string endpoint, string subscriptionId, string customerAccessToken, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriptionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerAccessToken);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerAccessToken);
            request.Headers.TryAddWithoutValidation("Content-Type", "application/json");
            request.Headers.Add("subscriptionId", subscriptionId);
            request.Headers.Add("journeyId", Guid.NewGuid().ToString());
            request.Headers.Add("timestamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));

            var client = _httpClientFactory.CreateClient(BankOfCyprusServiceCollectionExtensions.HttpClientName);
            if (client.BaseAddress is null)
            {
                throw new BankOfCyprusAccountsException("Bank of Cyprus base URL is not configured.");
            }

            using var response = await client.SendAsync(request, cancellationToken);
            _logger.LogInformation("Bank of Cyprus accounts request returned HTTP {StatusCode}.", (int)response.StatusCode);
            if (!response.IsSuccessStatusCode)
            {
                throw new BankOfCyprusAccountsException("Bank of Cyprus rejected the accounts request.", response.StatusCode);
            }

            var result = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            if (result is null)
            {
                throw new BankOfCyprusAccountsException("Bank of Cyprus returned an invalid accounts response.");
            }

            return result;
        }
        catch (BankOfCyprusAccountsException) { throw; }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("Bank of Cyprus accounts request failed with {ExceptionType}.", exception.GetType().Name);
            throw new BankOfCyprusAccountsException("Could not reach the Bank of Cyprus accounts endpoint.", innerException: exception);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning("Bank of Cyprus accounts response could not be deserialized: {ExceptionType}.", exception.GetType().Name);
            throw new BankOfCyprusAccountsException("Bank of Cyprus accounts response could not be processed.", innerException: exception);
        }
    }

    private static string AccountEndpoint(string accountId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);
        return $"{AccountsEndpoint}/{Uri.EscapeDataString(accountId)}";
    }
}
