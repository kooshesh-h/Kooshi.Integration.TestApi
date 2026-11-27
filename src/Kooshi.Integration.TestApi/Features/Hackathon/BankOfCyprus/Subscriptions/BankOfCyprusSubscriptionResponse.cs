namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

public sealed class BankOfCyprusSubscriptionResponse
{
    public string? SubscriptionId { get; init; }
    public string? Status { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<BankOfCyprusSelectedAccount> SelectedAccounts { get; init; } = [];
    public BankOfCyprusAccountPermissions? Accounts { get; init; }
    public BankOfCyprusPaymentPermissions? Payments { get; init; }
    public BankOfCyprusSubscriptionDuration? Duration { get; init; }
    public string? ExpirationDate { get; init; }
}

public sealed class BankOfCyprusSelectedAccount
{
    public string? AccountId { get; init; }
}

public sealed class BankOfCyprusSubscriptionDuration
{
    public string? StartDate { get; init; }
    public string? EndDate { get; init; }
}
