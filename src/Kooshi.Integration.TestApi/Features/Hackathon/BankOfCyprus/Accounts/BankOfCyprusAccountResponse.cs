using System.Text.Json.Serialization;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;

public sealed record BankOfCyprusAccountResponse(
    [property: JsonPropertyName("bankId")] string? BankId,
    [property: JsonPropertyName("accountId")] string? AccountId,
    [property: JsonPropertyName("accountAlias")] string? AccountAlias,
    [property: JsonPropertyName("accountType")] string? AccountType,
    [property: JsonPropertyName("accountName")] string? AccountName,
    [property: JsonPropertyName("IBAN")] string? Iban,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("infoTimeStamp")] string? InfoTimeStamp,
    [property: JsonPropertyName("interestRate")] decimal? InterestRate,
    [property: JsonPropertyName("maturityDate")] string? MaturityDate,
    [property: JsonPropertyName("lastPaymentDate")] string? LastPaymentDate,
    [property: JsonPropertyName("nextPaymentDate")] string? NextPaymentDate,
    [property: JsonPropertyName("remainingInstallments")] int? RemainingInstallments,
    [property: JsonPropertyName("balances")] IReadOnlyList<BankOfCyprusBalanceResponse>? Balances);

public sealed record BankOfCyprusBalanceResponse(
    [property: JsonPropertyName("amount")] decimal? Amount,
    [property: JsonPropertyName("balanceType")] string? BalanceType);

public sealed record BankOfCyprusAccountStatementResponse(
    [property: JsonPropertyName("account")] BankOfCyprusStatementAccountResponse? Account,
    [property: JsonPropertyName("transaction")] IReadOnlyList<BankOfCyprusTransactionResponse>? Transactions);

public sealed record BankOfCyprusStatementAccountResponse(
    [property: JsonPropertyName("bankId")] string? BankId,
    [property: JsonPropertyName("accountId")] string? AccountId,
    [property: JsonPropertyName("accountAlias")] string? AccountAlias,
    [property: JsonPropertyName("accountType")] string? AccountType,
    [property: JsonPropertyName("accountName")] string? AccountName,
    [property: JsonPropertyName("IBAN")] string? Iban,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("infoTimeStamp")] string? InfoTimeStamp);

public sealed record BankOfCyprusTransactionResponse(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("dcInd")] string? DebitCreditIndicator,
    [property: JsonPropertyName("transactionAmount")] BankOfCyprusAmountResponse? TransactionAmount,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("postingDate")] string? PostingDate,
    [property: JsonPropertyName("valueDate")] string? ValueDate,
    [property: JsonPropertyName("transactionType")] string? TransactionType);

public sealed record BankOfCyprusAmountResponse(
    [property: JsonPropertyName("amount")] decimal? Amount,
    [property: JsonPropertyName("currency")] string? Currency);
