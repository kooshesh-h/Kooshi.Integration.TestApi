namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed record BankOfCyprusAccessToken(
    string AccessToken,
    string TokenType,
    string Scope,
    DateTimeOffset ExpiresAtUtc);
