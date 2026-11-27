using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

public sealed class BankOfCyprusSubscriptionService : IBankOfCyprusSubscriptionService
{
    private const string SubscriptionsEndpoint = "/df-boc-org-sb/sb/psd2/v1/subscriptions";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IBankOfCyprusTokenService _tokenService;
    private readonly ILogger<BankOfCyprusSubscriptionService> _logger;

    public BankOfCyprusSubscriptionService(
        IHttpClientFactory httpClientFactory,
        IBankOfCyprusTokenService tokenService,
        ILogger<BankOfCyprusSubscriptionService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<BankOfCyprusSubscriptionResponse> CreateAsync(
        BankOfCyprusCreateSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var subscription = await SendAsync<BankOfCyprusSubscriptionResponse>(
            HttpMethod.Post,
            SubscriptionsEndpoint,
            request,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(subscription.SubscriptionId))
        {
            throw new BankOfCyprusSubscriptionException("Bank of Cyprus returned an invalid subscription response.");
        }

        return subscription;
    }

    public async Task<IReadOnlyList<BankOfCyprusSubscriptionResponse>> GetAsync(
        string subscriptionId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            throw new ArgumentException("A subscription ID is required.", nameof(subscriptionId));
        }

        var subscriptions = await SendAsync<IReadOnlyList<BankOfCyprusSubscriptionResponse>>(
            HttpMethod.Get,
            $"{SubscriptionsEndpoint}/{Uri.EscapeDataString(subscriptionId)}",
            null,
            cancellationToken);

        if (subscriptions.Any(subscription => string.IsNullOrWhiteSpace(subscription.SubscriptionId)))
        {
            throw new BankOfCyprusSubscriptionException("Bank of Cyprus returned an invalid subscription response.");
        }

        return subscriptions;
    }

    private async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string endpoint,
        BankOfCyprusCreateSubscriptionRequest? body,
        CancellationToken cancellationToken)
    {
        try
        {
            var token = await _tokenService.GetAccessTokenAsync(cancellationToken);
            using var request = new HttpRequestMessage(method, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            request.Headers.Add("journeyId", Guid.NewGuid().ToString());
            request.Headers.Add("timeStamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            var client = _httpClientFactory.CreateClient(BankOfCyprusServiceCollectionExtensions.HttpClientName);
            if (client.BaseAddress is null)
            {
                throw new BankOfCyprusSubscriptionException("Bank of Cyprus base URL is not configured.");
            }

            using var response = await client.SendAsync(request, cancellationToken);
            _logger.LogInformation(
                "Bank of Cyprus subscription {Operation} returned HTTP {StatusCode}.",
                method.Method,
                (int)response.StatusCode);

            if (!response.IsSuccessStatusCode)
            {
                throw new BankOfCyprusSubscriptionException(
                    "Bank of Cyprus rejected the subscription request.",
                    response.StatusCode);
            }

            var payload = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            return payload ?? throw new BankOfCyprusSubscriptionException("Bank of Cyprus returned an empty subscription response.");
        }
        catch (BankOfCyprusAuthenticationException)
        {
            throw;
        }
        catch (BankOfCyprusSubscriptionException)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("Bank of Cyprus subscription request failed with {ExceptionType}.", exception.GetType().Name);
            throw new BankOfCyprusSubscriptionException("Could not reach the Bank of Cyprus subscription endpoint.", innerException: exception);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(
                "Bank of Cyprus subscription {Operation} response could not be deserialized: {ExceptionType}.",
                method.Method,
                exception.GetType().Name);
            throw new BankOfCyprusSubscriptionException("Bank of Cyprus subscription response could not be processed.", innerException: exception);
        }
    }
}
