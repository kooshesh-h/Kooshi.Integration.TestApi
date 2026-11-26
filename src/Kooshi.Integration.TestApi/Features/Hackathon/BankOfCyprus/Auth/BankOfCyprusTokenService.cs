using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed class BankOfCyprusTokenService : IBankOfCyprusTokenService
{
    private const string CacheKey = "BankOfCyprus.ApplicationAccessToken";
    private const string TokenEndpoint = "/df-boc-org-sb/sb/psd2/oauth2/token";
    private static readonly TimeSpan RefreshSkew = TimeSpan.FromSeconds(60);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly BankOfCyprusOptions _options;
    private readonly ILogger<BankOfCyprusTokenService> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public BankOfCyprusTokenService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IOptions<BankOfCyprusOptions> options,
        ILogger<BankOfCyprusTokenService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BankOfCyprusAccessToken> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetValidToken(out var token))
        {
            return token;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetValidToken(out token))
            {
                return token;
            }

            token = await RequestTokenAsync(cancellationToken);
            _cache.Set(CacheKey, token, token.ExpiresAtUtc);
            return token;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private bool TryGetValidToken(out BankOfCyprusAccessToken token)
    {
        if (_cache.TryGetValue(CacheKey, out BankOfCyprusAccessToken? cachedToken) &&
            cachedToken is not null &&
            cachedToken.ExpiresAtUtc > DateTimeOffset.UtcNow.Add(RefreshSkew))
        {
            token = cachedToken;
            return true;
        }

        token = default!;
        return false;
    }

    private async Task<BankOfCyprusAccessToken> RequestTokenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            _logger.LogWarning("Bank of Cyprus token request was skipped because client credentials are not configured.");
            throw new BankOfCyprusAuthenticationException("Bank of Cyprus client credentials are not configured.");
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = _options.ClientId,
                    ["client_secret"] = _options.ClientSecret,
                    ["scope"] = "TPPOAuth2Security"
                })
            };

            var client = _httpClientFactory.CreateClient(BankOfCyprusServiceCollectionExtensions.HttpClientName);
            if (client.BaseAddress is null)
            {
                _logger.LogWarning("Bank of Cyprus token request was skipped because a valid HTTPS base URL is not configured.");
                throw new BankOfCyprusAuthenticationException("Bank of Cyprus base URL is not configured.");
            }

            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Bank of Cyprus token endpoint returned HTTP {StatusCode}. ContentType: {ContentType}; ContentLength: {ContentLength}.",
                    (int)response.StatusCode,
                    response.Content.Headers.ContentType?.MediaType,
                    response.Content.Headers.ContentLength);
                throw new BankOfCyprusAuthenticationException("Bank of Cyprus token endpoint rejected the authentication request.");
            }

            var payload = await response.Content.ReadFromJsonAsync<BankOfCyprusTokenResponse>(cancellationToken: cancellationToken);
            if (payload is null ||
                string.IsNullOrWhiteSpace(payload.AccessToken) ||
                string.IsNullOrWhiteSpace(payload.TokenType) ||
                string.IsNullOrWhiteSpace(payload.Scope) ||
                payload.ExpiresIn <= 0)
            {
                throw new BankOfCyprusAuthenticationException("Bank of Cyprus token response was invalid.");
            }

            return new BankOfCyprusAccessToken(
                payload.AccessToken,
                payload.TokenType,
                payload.Scope,
                DateTimeOffset.UtcNow.AddSeconds(payload.ExpiresIn));
        }
        catch (BankOfCyprusAuthenticationException)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("Bank of Cyprus token request failed with {ExceptionType}.", exception.GetType().Name);
            throw new BankOfCyprusAuthenticationException("Could not reach the Bank of Cyprus token endpoint.", exception);
        }
        catch (NotSupportedException exception)
        {
            _logger.LogWarning("Bank of Cyprus token response could not be processed: {ExceptionType}.", exception.GetType().Name);
            throw new BankOfCyprusAuthenticationException("Bank of Cyprus token response could not be processed.", exception);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                "Bank of Cyprus token response could not be processed: {ExceptionType} at JSON path {JsonPath}.",
                exception.GetType().Name,
                exception.Path);
            throw new BankOfCyprusAuthenticationException("Bank of Cyprus token response could not be processed.", exception);
        }
    }
}
