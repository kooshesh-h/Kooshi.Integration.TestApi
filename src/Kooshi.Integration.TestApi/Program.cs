using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;
using Kooshi.Integration.TestApi.Features.Hackathon.MockCards;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Kooshi Integration Test API",
        Version = "v1"
    });
    options.AddSecurityDefinition("BankOfCyprusCustomerOAuth", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "OAuth 2.0",
        Description = "A Bank of Cyprus UserOAuth2Security access token issued after customer consent."
    });
    options.AddSecurityDefinition("DemoApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        Name = "X-Demo-Api-Key",
        In = ParameterLocation.Header,
        Description = "Demo-only API key. Mock endpoints are available only in explicitly enabled environments."
    });
    options.AddSecurityDefinition("DemoCustomerSession", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        Name = "X-Demo-Customer-Session",
        In = ParameterLocation.Header,
        Description = "Short-lived opaque session token issued by POST /v1/mock/auth/login. Demo-only; never use for Bank of Cyprus APIs."
    });
    options.OperationFilter<DemoCardsSecurityOperationFilter>();
});
builder.Services.AddBankOfCyprusIntegration(builder.Configuration);
builder.Services.AddMockCardDemo(builder.Configuration);
builder.Services.AddCors(options =>
{
    options.AddPolicy(DemoMockCorsPolicy.Name, policy => policy
        .WithOrigins(DemoMockCorsPolicy.AllowedOrigins)
        .WithMethods("GET", "POST", "OPTIONS")
        .WithHeaders("Content-Type", "X-Demo-Api-Key", "X-Demo-Customer-Session"));
});

var app = builder.Build();

// This middleware applies CORS only when an endpoint opts into the named policy below.
// It handles preflight requests before the mock endpoints' API-key and session filters run.
app.UseCors();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Demo"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
    .WithName("Health")
    .WithTags("System")
    .Produces(StatusCodes.Status200OK);

var demoCardsOptions = app.Services.GetRequiredService<IOptions<DemoCardsOptions>>().Value;
if (demoCardsOptions.IsEnabledFor(app.Environment.EnvironmentName))
{
    var demoAuth = app.MapGroup("/v1/mock/auth")
        .WithTags("Demo mock authentication")
        .RequireCors(DemoMockCorsPolicy.Name);
    demoAuth.AddEndpointFilter(new DemoApiKeyEndpointFilter(demoCardsOptions.ApiKey!));

    demoAuth.MapPost("/login", (DemoCustomerLoginRequest request, IDemoCustomerSessionService sessions) =>
    {
        return sessions.TryLogin(request, out var session)
            ? Results.Ok(session)
            : Results.Problem(title: "Invalid demo customer credentials.", statusCode: StatusCodes.Status401Unauthorized);
    })
        .WithName("LoginMockCustomer")
        .WithSummary("Signs in a fictional demo customer.")
        .WithDescription("Issues a short-lived opaque demo session. This isolated endpoint never calls Bank of Cyprus. Do not log the returned token.")
        .Produces<DemoCustomerLoginResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    var demoCards = app.MapGroup("/v1/mock/cards")
        .WithTags("Demo mock cards")
        .RequireCors(DemoMockCorsPolicy.Name);

    // Minimal APIs do not need an authentication scheme here: this narrowly scoped demo key is
    // validated at the endpoint boundary and these routes are never mapped unless explicitly enabled.
    demoCards.AddEndpointFilter(new DemoApiKeyEndpointFilter(demoCardsOptions.ApiKey!));
    demoCards.AddEndpointFilter<DemoCustomerSessionEndpointFilter>();

    demoCards.MapGet("", (HttpContext context, IMockCardService cardService) => Results.Ok(cardService.GetCards(context.GetDemoCustomerId())))
        .WithName("GetMockCards")
        .WithSummary("Lists fictional demo customer cards.")
        .WithDescription("Returns cards and their associated fictional demo accounts. This endpoint never calls Bank of Cyprus.")
        .Produces<IReadOnlyList<MockCardResponse>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    demoCards.MapPost("/{cardId}/block", (string cardId, HttpContext context, IMockCardService cardService) =>
    {
        if (string.IsNullOrWhiteSpace(cardId)) return Results.Problem(title: "A card ID is required.", statusCode: StatusCodes.Status400BadRequest);
        return cardService.TryBlockCard(context.GetDemoCustomerId(), cardId, out var card)
            ? Results.Ok(card)
            : Results.Problem(title: "Mock card not found.", statusCode: StatusCodes.Status404NotFound);
    })
        .WithName("BlockMockCard")
        .WithSummary("Blocks a fictional demo card.")
        .WithDescription("Idempotently stores the Blocked status in memory for the application session. This endpoint never calls Bank of Cyprus.")
        .Produces<MockCardResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

    demoCards.MapGet("/{cardId}/transactions", (string cardId, HttpContext context, IMockCardService cardService) =>
    {
        if (string.IsNullOrWhiteSpace(cardId)) return Results.Problem(title: "A card ID is required.", statusCode: StatusCodes.Status400BadRequest);
        return cardService.TryGetLatestTransactions(context.GetDemoCustomerId(), cardId, out var transactions)
            ? Results.Ok(transactions)
            : Results.Problem(title: "Mock card not found.", statusCode: StatusCodes.Status404NotFound);
    })
        .WithName("GetMockCardTransactions")
        .WithSummary("Gets the latest ten fictional card transactions.")
        .WithDescription("Returns at most ten newest mock transactions. This endpoint never calls Bank of Cyprus.")
        .Produces<IReadOnlyList<MockCardTransactionResponse>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);
}

app.MapGet("/v1/auth/authorize", (
    string subscriptionId,
    IBankOfCyprusAuthorizationService authorizationService) =>
{
    try
    {
        var authorization = authorizationService.CreateAuthorizationUrl(subscriptionId);
        return Results.Ok(new BankOfCyprusAuthorizationUrlResponse(authorization.Url));
    }
    catch (ArgumentException)
    {
        return Results.Problem(title: "A subscription ID is required.", statusCode: StatusCodes.Status400BadRequest);
    }
    catch (BankOfCyprusAuthorizationException)
    {
        return Results.Problem(title: "Bank of Cyprus authorization is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
    .WithName("CreateBankOfCyprusAuthorizationUrl")
    .WithTags("Bank of Cyprus")
    .WithSummary("Creates a Bank of Cyprus customer-consent authorization URL.")
    .WithDescription("Creates a short-lived, single-use OAuth state and returns the Bank of Cyprus Sandbox authorization URL for the supplied subscription ID.")
    .Produces<BankOfCyprusAuthorizationUrlResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

app.MapGet("/v1/auth/callback", (
    string? code,
    string? state,
    string? error,
    [FromQuery(Name = "error_description")] string? errorDescription,
    IBankOfCyprusAuthorizationService authorizationService) =>
{
    if (!authorizationService.TryConsumeState(state ?? string.Empty, out var subscriptionId))
    {
        return Results.Problem(title: "The OAuth state is missing, expired, or invalid.", statusCode: StatusCodes.Status400BadRequest);
    }

    if (!string.IsNullOrWhiteSpace(error) || !string.IsNullOrWhiteSpace(errorDescription))
    {
        return Results.Problem(title: "Bank of Cyprus authorization was not completed.", statusCode: StatusCodes.Status400BadRequest);
    }

    if (string.IsNullOrWhiteSpace(code))
    {
        return Results.Problem(title: "The authorization response did not contain a code.", statusCode: StatusCodes.Status400BadRequest);
    }

    // The code is intentionally not logged or returned. Token exchange and subscription activation are outside this endpoint's scope.
    return Results.Ok(new BankOfCyprusAuthorizationCallbackResponse(subscriptionId, AuthorizationCodeReceived: true));
})
    .WithName("HandleBankOfCyprusAuthorizationCallback")
    .WithTags("Bank of Cyprus")
    .WithSummary("Handles the Bank of Cyprus OAuth callback.")
    .WithDescription("Validates and consumes the one-time OAuth state. Authorization codes and provider error descriptions are never logged or returned.")
    .Produces<BankOfCyprusAuthorizationCallbackResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest);

app.MapPost("/v1/subscriptions", async (
    BankOfCyprusCreateSubscriptionRequest request,
    IBankOfCyprusSubscriptionService subscriptionService,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await subscriptionService.CreateAsync(request, cancellationToken));
    }
    catch (BankOfCyprusAuthenticationException)
    {
        return Results.Problem(title: "Bank of Cyprus authentication failed.", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (BankOfCyprusSubscriptionException exception)
    {
        return Results.Problem(title: "Bank of Cyprus subscription request failed.", statusCode: ToGatewayStatusCode(exception));
    }
})
    .WithName("CreateBankOfCyprusSubscription")
    .WithTags("Bank of Cyprus")
    .Produces<BankOfCyprusSubscriptionResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status502BadGateway);

app.MapGet("/v1/subscriptions/{subscriptionId}", async (
    string subscriptionId,
    IBankOfCyprusSubscriptionService subscriptionService,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await subscriptionService.GetAsync(subscriptionId, cancellationToken));
    }
    catch (ArgumentException)
    {
        return Results.Problem(title: "A subscription ID is required.", statusCode: StatusCodes.Status400BadRequest);
    }
    catch (BankOfCyprusAuthenticationException)
    {
        return Results.Problem(title: "Bank of Cyprus authentication failed.", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (BankOfCyprusSubscriptionException exception)
    {
        return Results.Problem(title: "Bank of Cyprus subscription request failed.", statusCode: ToGatewayStatusCode(exception));
    }
})
    .WithName("GetBankOfCyprusSubscription")
    .WithTags("Bank of Cyprus")
    .Produces<IReadOnlyList<BankOfCyprusSubscriptionResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status502BadGateway);

app.MapGet("/v1/accounts", async (
    string subscriptionId,
    [FromHeader(Name = "Authorization")] string? authorization,
    IBankOfCyprusAccountsService accountsService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(subscriptionId))
    {
        return Results.Problem(title: "A subscription ID is required.", statusCode: StatusCodes.Status400BadRequest);
    }

    if (!AuthenticationHeaderValue.TryParse(authorization, out var header) ||
        !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(header.Parameter))
    {
        return Results.Problem(
            title: "A Bank of Cyprus customer OAuth bearer token is required.",
            statusCode: StatusCodes.Status401Unauthorized);
    }

    try
    {
        return Results.Ok(await accountsService.GetAccountsAsync(subscriptionId, header.Parameter, cancellationToken));
    }
    catch (BankOfCyprusAccountsException exception)
    {
        return Results.Problem(title: "Bank of Cyprus accounts request failed.", statusCode: ToAccountsGatewayStatusCode(exception));
    }
})
    .WithName("GetBankOfCyprusAccounts")
    .WithTags("Bank of Cyprus")
    .WithSummary("Gets accounts selected through Bank of Cyprus customer consent.")
    .WithDescription("Forwards the supplied UserOAuth2Security bearer token to the Bank of Cyprus sandbox. The subscription must have completed customer consent and activation; application tokens are never used for this operation.")
    .Produces<IReadOnlyList<BankOfCyprusAccountResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status401Unauthorized)
    .ProducesProblem(StatusCodes.Status502BadGateway);

app.MapGet("/v1/accounts/{accountId}", async (
    string accountId,
    string subscriptionId,
    [FromHeader(Name = "Authorization")] string? authorization,
    IBankOfCyprusAccountsService accountsService,
    CancellationToken cancellationToken) =>
{
    if (!TryGetCustomerToken(subscriptionId, authorization, out var customerToken, out var failure)) return failure;
    try { return Results.Ok(await accountsService.GetAccountDetailsAsync(accountId, subscriptionId, customerToken!, cancellationToken)); }
    catch (ArgumentException) { return Results.Problem(title: "An account ID is required.", statusCode: StatusCodes.Status400BadRequest); }
    catch (BankOfCyprusAccountsException exception) { return Results.Problem(title: "Bank of Cyprus account details request failed.", statusCode: ToAccountsGatewayStatusCode(exception)); }
})
    .WithName("GetBankOfCyprusAccountDetails").WithTags("Bank of Cyprus")
    .WithSummary("Gets detailed information for a consented Bank of Cyprus account.")
    .Produces<IReadOnlyList<BankOfCyprusAccountResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status502BadGateway);

app.MapGet("/v1/accounts/{accountId}/balance", async (
    string accountId,
    string subscriptionId,
    [FromHeader(Name = "Authorization")] string? authorization,
    IBankOfCyprusAccountsService accountsService,
    CancellationToken cancellationToken) =>
{
    if (!TryGetCustomerToken(subscriptionId, authorization, out var customerToken, out var failure)) return failure;
    try { return Results.Ok(await accountsService.GetAccountBalanceAsync(accountId, subscriptionId, customerToken!, cancellationToken)); }
    catch (ArgumentException) { return Results.Problem(title: "An account ID is required.", statusCode: StatusCodes.Status400BadRequest); }
    catch (BankOfCyprusAccountsException exception) { return Results.Problem(title: "Bank of Cyprus account balance request failed.", statusCode: ToAccountsGatewayStatusCode(exception)); }
})
    .WithName("GetBankOfCyprusAccountBalance").WithTags("Bank of Cyprus")
    .WithSummary("Gets available and current balances for a consented Bank of Cyprus account.")
    .Produces<IReadOnlyList<BankOfCyprusAccountResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status502BadGateway);

app.MapGet("/v1/accounts/{accountId}/transactions", async (
    string accountId,
    DateOnly startDate,
    DateOnly endDate,
    string subscriptionId,
    [FromHeader(Name = "Authorization")] string? authorization,
    IBankOfCyprusAccountsService accountsService,
    CancellationToken cancellationToken) =>
{
    if (!TryGetCustomerToken(subscriptionId, authorization, out var customerToken, out var failure)) return failure;
    try { return Results.Ok(await accountsService.GetAccountTransactionsAsync(accountId, startDate, endDate, subscriptionId, customerToken!, cancellationToken)); }
    catch (ArgumentException exception) { return Results.Problem(title: exception.Message, statusCode: StatusCodes.Status400BadRequest); }
    catch (BankOfCyprusAccountsException exception) { return Results.Problem(title: "Bank of Cyprus account transactions request failed.", statusCode: ToAccountsGatewayStatusCode(exception)); }
})
    .WithName("GetBankOfCyprusAccountTransactions").WithTags("Bank of Cyprus")
    .WithSummary("Gets up to the last 10 transactions for a consented Bank of Cyprus account.")
    .WithDescription("Uses the Bank of Cyprus account statement API with maxCount fixed to 10. startDate and endDate are required and forwarded as dd/MM/yyyy.")
    .Produces<BankOfCyprusAccountStatementResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status502BadGateway);

if (app.Environment.IsDevelopment())
{
    app.MapPost("/api/hackathon/boc/auth/test", async (
        IBankOfCyprusTokenService tokenService,
        CancellationToken cancellationToken) =>
    {
        try
        {
            var token = await tokenService.GetAccessTokenAsync(cancellationToken);
            return Results.Ok(new
            {
                success = true,
                tokenType = token.TokenType,
                scope = token.Scope,
                expiresAtUtc = token.ExpiresAtUtc
            });
        }
        catch (BankOfCyprusAuthenticationException)
        {
            return Results.Problem(
                title: "Bank of Cyprus authentication failed.",
                statusCode: StatusCodes.Status502BadGateway);
        }
    })
    .WithName("TestBankOfCyprusAuthentication")
    .WithTags("Bank of Cyprus")
    .Produces(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status502BadGateway);
}

app.Run();

static int ToGatewayStatusCode(BankOfCyprusSubscriptionException exception) =>
    exception.StatusCode is { } statusCode && (int)statusCode is >= 400 and < 500
        ? (int)statusCode
        : StatusCodes.Status502BadGateway;

static int ToAccountsGatewayStatusCode(BankOfCyprusAccountsException exception) =>
    exception.StatusCode is { } statusCode && (int)statusCode is >= 400 and < 500
        ? (int)statusCode
        : StatusCodes.Status502BadGateway;

static bool TryGetCustomerToken(string subscriptionId, string? authorization, out string? customerToken, out IResult failure)
{
    if (string.IsNullOrWhiteSpace(subscriptionId))
    {
        customerToken = null;
        failure = Results.Problem(title: "A subscription ID is required.", statusCode: StatusCodes.Status400BadRequest);
        return false;
    }

    if (!AuthenticationHeaderValue.TryParse(authorization, out var header) ||
        !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(header.Parameter))
    {
        customerToken = null;
        failure = Results.Problem(title: "A Bank of Cyprus customer OAuth bearer token is required.", statusCode: StatusCodes.Status401Unauthorized);
        return false;
    }

    customerToken = header.Parameter;
    failure = Results.Empty;
    return true;
}

public partial class Program;
