using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed class BankOfCyprusAuthorizationService : IBankOfCyprusAuthorizationService
{
    private const string AuthorizationEndpoint = "/df-boc-org-sb/sb/psd2/oauth2/authorize";
    private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(10);
    private readonly IMemoryCache _cache;
    private readonly BankOfCyprusOptions _options;
    private readonly object _stateLock = new();

    public BankOfCyprusAuthorizationService(
        IMemoryCache cache,
        IOptions<BankOfCyprusOptions> options)
    {
        _cache = cache;
        _options = options.Value;
    }

    public BankOfCyprusAuthorizationUrl CreateAuthorizationUrl(string subscriptionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriptionId);

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            throw new BankOfCyprusAuthorizationException("Bank of Cyprus client ID is not configured.");
        }

        if (!Uri.TryCreate(_options.RedirectUri, UriKind.Absolute, out var redirectUri) || !string.IsNullOrEmpty(redirectUri.Fragment))
        {
            throw new BankOfCyprusAuthorizationException("Bank of Cyprus redirect URI is not configured or invalid.");
        }

        if (!Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseUri) ||
            !Uri.UriSchemeHttps.Equals(baseUri.Scheme, StringComparison.OrdinalIgnoreCase))
        {
            throw new BankOfCyprusAuthorizationException("Bank of Cyprus base URL is not configured.");
        }

        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        _cache.Set(StateCacheKey(state), subscriptionId, StateLifetime);

        var authorizationUri = new Uri(new Uri(baseUri.GetLeftPart(UriPartial.Authority)), AuthorizationEndpoint);
        var url = QueryHelpers.AddQueryString(authorizationUri.ToString(), new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["redirect_uri"] = redirectUri.AbsoluteUri,
            ["scope"] = "UserOAuth2Security",
            ["client_id"] = _options.ClientId,
            ["subscriptionid"] = subscriptionId,
            ["state"] = state
        });

        return new BankOfCyprusAuthorizationUrl(url);
    }

    public bool TryConsumeState(string state, out string subscriptionId)
    {
        subscriptionId = string.Empty;
        if (string.IsNullOrWhiteSpace(state))
        {
            return false;
        }

        lock (_stateLock)
        {
            if (!_cache.TryGetValue(StateCacheKey(state), out string? storedSubscriptionId) ||
                string.IsNullOrWhiteSpace(storedSubscriptionId))
            {
                return false;
            }

            _cache.Remove(StateCacheKey(state));
            subscriptionId = storedSubscriptionId;
            return true;
        }
    }

    private static string StateCacheKey(string state) => $"BankOfCyprus.AuthorizationState.{state}";
}
