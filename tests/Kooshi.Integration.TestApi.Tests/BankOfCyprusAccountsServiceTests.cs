using System.Net;
using System.Text;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class BankOfCyprusAccountsServiceTests
{
    [Fact]
    public async Task Get_sends_customer_oauth_token_and_required_sandbox_headers()
    {
        var handler = new AccountsHandler();
        var service = CreateService(handler);

        var accounts = await service.GetAccountsAsync("Subid000001", "customer-token");

        var account = Assert.Single(accounts);
        Assert.Equal("351012345671", account.AccountId);
        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/accounts", handler.RequestUri);
        Assert.Equal("Bearer customer-token", handler.Authorization);
        Assert.Equal("application/json", handler.ContentType);
        Assert.Equal("Subid000001", handler.SubscriptionId);
        Assert.True(Guid.TryParse(handler.JourneyId, out _));
        Assert.True(long.TryParse(handler.TimeStamp, out _));
    }

    [Fact]
    public async Task Get_wraps_non_successful_upstream_status_without_exposing_body()
    {
        var service = CreateService(new AccountsHandler(statusCode: HttpStatusCode.Unauthorized));

        var exception = await Assert.ThrowsAsync<BankOfCyprusAccountsException>(
            () => service.GetAccountsAsync("Subid000001", "customer-token"));

        Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
        Assert.Equal("Bank of Cyprus rejected the accounts request.", exception.Message);
    }

    [Fact]
    public async Task Account_operations_use_documented_endpoints_and_limit_transactions_to_ten()
    {
        var detailsHandler = new AccountsHandler();
        await CreateService(detailsHandler).GetAccountDetailsAsync("351012345671", "Subid000001", "customer-token");
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/accounts/351012345671", detailsHandler.RequestUri);

        var balanceHandler = new AccountsHandler();
        await CreateService(balanceHandler).GetAccountBalanceAsync("351012345671", "Subid000001", "customer-token");
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/accounts/351012345671/balance", balanceHandler.RequestUri);

        var transactionsHandler = new AccountsHandler("{\"account\":{\"accountId\":\"351012345671\"},\"transaction\":[{\"id\":\"tx-1\"}]} ");
        var statement = await CreateService(transactionsHandler).GetAccountTransactionsAsync("351012345671", new DateOnly(2024, 4, 16), new DateOnly(2024, 5, 16), "Subid000001", "customer-token");
        Assert.Equal("tx-1", Assert.Single(statement.Transactions!).Id);
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/accounts/351012345671/statement?startDate=16/04/2024&endDate=16/05/2024&maxCount=10", transactionsHandler.RequestUri);
        Assert.Equal("Bearer customer-token", transactionsHandler.Authorization);
    }

    private static BankOfCyprusAccountsService CreateService(AccountsHandler handler) =>
        new(new TestHttpClientFactory(new HttpClient(handler) { BaseAddress = new Uri("https://sandbox-apis.bankofcyprus.com/") }),
            NullLogger<BankOfCyprusAccountsService>.Instance);

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class AccountsHandler(string? responseBody = null, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? RequestUri { get; private set; }
        public string? Authorization { get; private set; }
        public string? ContentType { get; private set; }
        public string? SubscriptionId { get; private set; }
        public string? JourneyId { get; private set; }
        public string? TimeStamp { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            ContentType = request.Headers.GetValues("Content-Type").Single();
            SubscriptionId = request.Headers.GetValues("subscriptionId").Single();
            JourneyId = request.Headers.GetValues("journeyId").Single();
            TimeStamp = request.Headers.GetValues("timeStamp").Single();
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(
                    responseBody ?? "[{\"bankId\":\"12345671\",\"accountId\":\"351012345671\",\"IBAN\":\"CY11002003510000000012345671\",\"balances\":[{\"amount\":1000,\"balanceType\":\"AVAILABLE\"}]}]",
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }
}
