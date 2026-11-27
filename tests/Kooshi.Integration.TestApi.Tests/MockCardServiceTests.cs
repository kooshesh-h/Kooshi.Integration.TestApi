using Kooshi.Integration.TestApi.Features.Hackathon.MockCards;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class MockCardServiceTests
{
    [Fact]
    public void Cards_are_fictional_masked_and_linked_to_demo_accounts()
    {
        var cards = new MockCardService().GetCards("demo-elena");

        Assert.NotEmpty(cards);
        Assert.All(cards, card =>
        {
            Assert.StartsWith("demo-", card.CardId);
            Assert.StartsWith("demo-", card.AccountId);
            Assert.Contains("•", card.MaskedCardNumber);
            Assert.False(string.IsNullOrWhiteSpace(card.CardType));
            Assert.Matches("^\\d{2}/\\d{2}$", card.ExpiryDate);
        });
    }

    [Fact]
    public void Blocking_a_card_is_idempotent_for_the_application_session()
    {
        var service = new MockCardService();

        Assert.True(service.TryBlockCard("demo-elena", "demo-card-001", out var first));
        Assert.True(service.TryBlockCard("demo-elena", "demo-card-001", out var second));

        Assert.Equal(MockCardStatus.Blocked, first!.Status);
        Assert.Equal(MockCardStatus.Blocked, second!.Status);
        Assert.Equal(MockCardStatus.Blocked, service.GetCards("demo-elena").Single(card => card.CardId == "demo-card-001").Status);
    }

    [Fact]
    public void Transactions_are_limited_to_the_latest_ten()
    {
        var service = new MockCardService();

        Assert.True(service.TryGetLatestTransactions("demo-andreas", "demo-card-002", out var transactions));

        Assert.Equal(10, transactions!.Count);
        Assert.True(transactions.Zip(transactions.Skip(1), (current, next) => current.BookedAtUtc >= next.BookedAtUtc).All(value => value));
    }

    [Fact]
    public void Unknown_cards_are_not_found()
    {
        var service = new MockCardService();

        Assert.False(service.TryBlockCard("demo-elena", "unknown", out _));
        Assert.False(service.TryGetLatestTransactions("demo-elena", "unknown", out _));
    }

    [Fact]
    public void Customer_cannot_access_another_customers_card()
    {
        var service = new MockCardService();

        Assert.Single(service.GetCards("demo-andreas"));
        Assert.False(service.TryBlockCard("demo-andreas", "demo-card-001", out _));
        Assert.False(service.TryGetLatestTransactions("demo-andreas", "demo-card-001", out _));
    }
}
