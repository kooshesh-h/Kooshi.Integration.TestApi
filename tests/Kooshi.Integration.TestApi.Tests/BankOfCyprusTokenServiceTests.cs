using System.Net;
using System.Text;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class BankOfCyprusTokenServiceTests
{
    [Fact]
    public async Task Reuses_one_cached_token_for_concurrent_requests()
    {
        var handler = new TokenHandler();
        var service = CreateService(handler);

        var tokens = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => service.GetAccessTokenAsync()));

        Assert.Equal(1, handler.RequestCount);
        Assert.All(tokens, token => Assert.Equal("token-value", token.AccessToken));
    }

    [Fact]
    public async Task Sends_expected_client_credentials_form()
    {
        var handler = new TokenHandler();
        var service = CreateService(handler);

        var token = await service.GetAccessTokenAsync();

        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal("TPPOAuth2Security", token.Scope);
        Assert.Contains("grant_type=client_credentials", handler.RequestBody);
        Assert.Contains("client_id=test-client", handler.RequestBody);
        Assert.Contains("client_secret=test-secret", handler.RequestBody);
        Assert.Contains("scope=TPPOAuth2Security", handler.RequestBody);
        Assert.Equal("application/x-www-form-urlencoded", handler.ContentType);
        Assert.Equal(
            "https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/oauth2/token",
            handler.RequestUri);
    }

    [Fact]
    public async Task Deserializes_token_response_with_unix_consented_on_timestamp()
    {
        var handler = new TokenHandler();
        var service = CreateService(handler);

        var token = await service.GetAccessTokenAsync();

        Assert.Equal("token-value", token.AccessToken);
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal("TPPOAuth2Security", token.Scope);
    }

    private static BankOfCyprusTokenService CreateService(TokenHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://sandbox-apis.bankofcyprus.com/") };
        var factory = new TestHttpClientFactory(client);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var options = Options.Create(new BankOfCyprusOptions
        {
            BaseUrl = "https://sandbox-apis.bankofcyprus.com/ignored-path",
            ClientId = "test-client",
            ClientSecret = "test-secret"
        });

        return new BankOfCyprusTokenService(factory, cache, options, NullLogger<BankOfCyprusTokenService>.Instance);
    }

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class TokenHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;
        public string? ContentType { get; private set; }
        public string? RequestUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            ContentType = request.Content.Headers.ContentType?.MediaType;
            RequestUri = request.RequestUri?.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "{\"token_type\":\"Bearer\",\"access_token\":\"token-value\",\"expires_in\":3600,\"consented_on\":1795728766,\"scope\":\"TPPOAuth2Security\"}",
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }
}
