using System.ComponentModel.DataAnnotations;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

public sealed class BankOfCyprusCreateSubscriptionRequest
{
    [Required]
    public required BankOfCyprusAccountPermissions Accounts { get; init; }

    public BankOfCyprusPaymentPermissions? Payments { get; init; }
}

public sealed class BankOfCyprusAccountPermissions
{
    public bool TransactionHistory { get; init; }
    public bool Balance { get; init; }
    public bool Details { get; init; }
    public bool CheckFundsAvailability { get; init; }
}

public sealed class BankOfCyprusPaymentPermissions
{
    [Range(0, double.MaxValue)]
    public decimal Limit { get; init; }

    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; init; }

    [Range(0, double.MaxValue)]
    public decimal Amount { get; init; }
}
