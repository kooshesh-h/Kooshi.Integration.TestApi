using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Kooshi Integration Test API",
        Version = "v1"
    });
});
builder.Services.AddBankOfCyprusIntegration(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
    .WithName("Health")
    .WithTags("System")
    .Produces(StatusCodes.Status200OK);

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

public partial class Program;
