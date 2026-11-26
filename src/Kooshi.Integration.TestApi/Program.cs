using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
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

public partial class Program;
