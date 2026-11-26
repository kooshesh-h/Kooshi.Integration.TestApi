using System.Text.Json.Serialization;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed class BankOfCyprusTokenResponse
{
    [JsonPropertyName("token_type")]
    public required string TokenType { get; init; }

    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("expires_in")]
    public required int ExpiresIn { get; init; }

    [JsonPropertyName("consented_on")]
    public long ConsentedOn { get; init; }

    [JsonPropertyName("scope")]
    public required string Scope { get; init; }
}
