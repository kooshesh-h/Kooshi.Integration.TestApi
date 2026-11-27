namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public enum MockCardStatus
{
    Active,
    Blocked
}

/// <summary>A fictional card used exclusively by the enabled hackathon demo.</summary>
public sealed record MockCardResponse(
    string CardId,
    string AccountId,
    string AccountName,
    string MaskedCardNumber,
    string CardType,
    string ExpiryDate,
    MockCardStatus Status);

/// <summary>A fictional card transaction used exclusively by the enabled hackathon demo.</summary>
public sealed record MockCardTransactionResponse(
    string TransactionId,
    DateTimeOffset BookedAtUtc,
    string MerchantName,
    decimal Amount,
    string Currency,
    string TransactionType);

/// <summary>Demo-only credentials for a fictional hackathon customer.</summary>
public sealed record DemoCustomerLoginRequest(string Username, string Password);

/// <summary>An opaque, short-lived session issued only by the mock demo login endpoint.</summary>
public sealed record DemoCustomerLoginResponse(string SessionToken, DateTimeOffset ExpiresAtUtc);
