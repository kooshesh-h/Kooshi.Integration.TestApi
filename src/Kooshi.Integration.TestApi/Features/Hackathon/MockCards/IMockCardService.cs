namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public interface IMockCardService
{
    IReadOnlyList<MockCardResponse> GetCards(string customerId);
    bool TryBlockCard(string customerId, string cardId, out MockCardResponse? card);
    bool TryGetLatestTransactions(string customerId, string cardId, out IReadOnlyList<MockCardTransactionResponse>? transactions);
}
