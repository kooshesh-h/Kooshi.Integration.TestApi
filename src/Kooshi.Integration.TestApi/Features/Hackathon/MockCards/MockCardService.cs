using System.Collections.Concurrent;

namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

/// <summary>
/// In-memory fictional card data. This type does not call or share state with Bank of Cyprus services.
/// </summary>
public sealed class MockCardService : IMockCardService
{
    private static readonly MockCardResponse[] Cards =
    [
        new("demo-card-001", "demo-account-001", "Elena Demetriou • Everyday", "5355 12•• •••• 1842", "Visa Debit", "09/28", MockCardStatus.Active),
        new("demo-card-002", "demo-account-002", "Andreas Nicolaou • Savings", "4578 91•• •••• 7026", "Visa Debit", "01/29", MockCardStatus.Active),
        new("demo-card-003", "demo-account-001", "Elena Demetriou • Everyday", "5213 44•• •••• 3901", "Mastercard Credit", "06/27", MockCardStatus.Active)
    ];

    private readonly ConcurrentDictionary<string, MockCardStatus> _statuses = new(StringComparer.Ordinal);

    public IReadOnlyList<MockCardResponse> GetCards() => Cards.Select(ToCurrentResponse).ToArray();

    public bool TryBlockCard(string cardId, out MockCardResponse? card)
    {
        var source = FindCard(cardId);
        if (source is null)
        {
            card = null;
            return false;
        }

        // Assigning Blocked again has the same observable result, making this operation idempotent.
        _statuses.AddOrUpdate(source.CardId, MockCardStatus.Blocked, (_, _) => MockCardStatus.Blocked);
        card = ToCurrentResponse(source);
        return true;
    }

    public bool TryGetLatestTransactions(string cardId, out IReadOnlyList<MockCardTransactionResponse>? transactions)
    {
        if (FindCard(cardId) is null)
        {
            transactions = null;
            return false;
        }

        transactions = CreateTransactions(cardId)
            .OrderByDescending(transaction => transaction.BookedAtUtc)
            .Take(10)
            .ToArray();
        return true;
    }

    private MockCardResponse ToCurrentResponse(MockCardResponse card) =>
        card with { Status = _statuses.GetValueOrDefault(card.CardId, MockCardStatus.Active) };

    private static MockCardResponse? FindCard(string cardId) =>
        string.IsNullOrWhiteSpace(cardId) ? null : Cards.SingleOrDefault(card => card.CardId.Equals(cardId, StringComparison.Ordinal));

    private static IEnumerable<MockCardTransactionResponse> CreateTransactions(string cardId)
    {
        var merchants = new[] { "Limassol Market", "Aphrodite Coffee", "Nicosia Pharmacy", "Paphos Fuel", "Cyprus Telecom", "Larnaca Books", "Mediterranean Grocers", "Old Port Taverna", "Island Cinema", "Troodos Bakery", "Coral Bay Parking", "Akamas Outfitters" };
        var now = DateTimeOffset.UtcNow;
        return merchants.Select((merchant, index) => new MockCardTransactionResponse(
            $"{cardId}-txn-{index + 1:000}", now.AddDays(-index).AddMinutes(-index * 17), merchant,
            decimal.Round(4.75m + (index * 7.35m), 2), "EUR", index % 4 == 0 ? "Card payment reversal" : "Card payment"));
    }
}
