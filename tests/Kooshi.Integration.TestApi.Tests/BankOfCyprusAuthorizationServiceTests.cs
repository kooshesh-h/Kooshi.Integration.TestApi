using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class BankOfCyprusAuthorizationServiceTests
{
    [Fact]
    public void Creates_documented_sandbox_authorization_url_and_stores_state()
    {
        var service = CreateService();

        var authorization = service.CreateAuthorizationUrl("Subid000001");
        var uri = new Uri(authorization.Url);
        var query = QueryHelpers.ParseQuery(uri.Query);

        Assert.Equal("https://sandbox-apis.bankofcyprus.com/df-boc-org-sb/sb/psd2/oauth2/authorize", uri.GetLeftPart(UriPartial.Path));
        Assert.Equal("code", query["response_type"].ToString());
        Assert.Equal("https://app.example.test/v1/auth/callback", query["redirect_uri"].ToString());
        Assert.Equal("UserOAuth2Security", query["scope"].ToString());
        Assert.Equal("test-client", query["client_id"].ToString());
        Assert.Equal("Subid000001", query["subscriptionid"].ToString());

        var state = query["state"].ToString();
        Assert.NotEmpty(state);
        Assert.True(service.TryConsumeState(state, out var subscriptionId));
        Assert.Equal("Subid000001", subscriptionId);
    }

    [Fact]
    public void State_is_single_use()
    {
        var service = CreateService();
        var state = QueryHelpers.ParseQuery(new Uri(service.CreateAuthorizationUrl("Subid000001").Url).Query)["state"].ToString();

        Assert.True(service.TryConsumeState(state, out _));
        Assert.False(service.TryConsumeState(state, out _));
    }

    [Fact]
    public void Rejects_missing_or_invalid_configuration()
    {
        var service = new BankOfCyprusAuthorizationService(
            new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new BankOfCyprusOptions
            {
                BaseUrl = "https://sandbox-apis.bankofcyprus.com/",
                ClientId = "test-client",
                RedirectUri = "not a URI"
            }));

        Assert.Throws<BankOfCyprusAuthorizationException>(() => service.CreateAuthorizationUrl("Subid000001"));
    }

    private static BankOfCyprusAuthorizationService CreateService() =>
        new(
            new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new BankOfCyprusOptions
            {
                BaseUrl = "https://sandbox-apis.bankofcyprus.com/ignored-path",
                ClientId = "test-client",
                RedirectUri = "https://app.example.test/v1/auth/callback"
            }));
}
