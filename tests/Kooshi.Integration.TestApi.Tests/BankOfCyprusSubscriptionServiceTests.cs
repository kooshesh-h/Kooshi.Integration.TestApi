using System.Net;
using System.Text;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class BankOfCyprusSubscriptionServiceTests
{
    [Fact]
    public async Task Create_sends_sandbox_contract_headers_and_permissions()
    {
        var handler = new SubscriptionHandler();
        var service = CreateService(handler);

        var result = await service.CreateAsync(new BankOfCyprusCreateSubscriptionRequest
        {
            Accounts = new BankOfCyprusAccountPermissions
            {
                Balance = true,
                Details = true,
                TransactionHistory = true,
                CheckFundsAvailability = true
            }
        });

        Assert.Equal("Subid000001", result.SubscriptionId);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/subscriptions", handler.RequestUri);
        Assert.Equal("Bearer token-value", handler.Authorization);
        Assert.True(Guid.TryParse(handler.JourneyId, out _));
        Assert.True(long.TryParse(handler.TimeStamp, out _));
        Assert.Contains("\"transactionHistory\":true", handler.RequestBody);
        Assert.Contains("\"checkFundsAvailability\":true", handler.RequestBody);
    }

    [Fact]
    public async Task Get_escapes_subscription_id_and_sends_required_headers()
    {
        var handler = new SubscriptionHandler();
        var service = CreateService(handler);

        var result = await service.GetAsync("subscription/id");

        var subscription = Assert.Single(result);
        Assert.Equal("Subid000001", subscription.SubscriptionId);
        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/v1/subscriptions/subscription%2Fid", handler.RequestUri);
        Assert.Equal("Bearer token-value", handler.Authorization);
        Assert.True(Guid.TryParse(handler.JourneyId, out _));
        Assert.True(long.TryParse(handler.TimeStamp, out _));
        Assert.Empty(handler.RequestBody);
    }

    [Fact]
    public async Task Get_wraps_an_object_payload_deserialization_error()
    {
        var handler = new SubscriptionHandler(getResponseBody: "{\"subscriptionId\":\"Subid000001\"}");
        var service = CreateService(handler);

        var exception = await Assert.ThrowsAsync<BankOfCyprusSubscriptionException>(
            () => service.GetAsync("Subid000001"));

        Assert.IsType<System.Text.Json.JsonException>(exception.InnerException);
    }

    private static BankOfCyprusSubscriptionService CreateService(SubscriptionHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://sandbox-apis.bankofcyprus.com/") };
        return new BankOfCyprusSubscriptionService(
            new TestHttpClientFactory(client),
            new TokenService(),
            NullLogger<BankOfCyprusSubscriptionService>.Instance);
    }

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class TokenService : IBankOfCyprusTokenService
    {
        public Task<BankOfCyprusAccessToken> GetAccessTokenAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new BankOfCyprusAccessToken("token-value", "Bearer", "TPPOAuth2Security", DateTimeOffset.UtcNow.AddHours(1)));
    }

    private sealed class SubscriptionHandler(string? getResponseBody = null) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? RequestUri { get; private set; }
        public string? Authorization { get; private set; }
        public string? JourneyId { get; private set; }
        public string? TimeStamp { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri?.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            JourneyId = request.Headers.GetValues("journeyId").Single();
            TimeStamp = request.Headers.GetValues("timeStamp").Single();
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var responseBody = request.Method == HttpMethod.Get
                ? getResponseBody ?? "[{\"subscriptionId\":\"Subid000001\",\"status\":\"PENDING\",\"accounts\":{\"balance\":true}}]"
                : "{\"subscriptionId\":\"Subid000001\",\"status\":\"PENDING\",\"accounts\":{\"balance\":true}}";

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
