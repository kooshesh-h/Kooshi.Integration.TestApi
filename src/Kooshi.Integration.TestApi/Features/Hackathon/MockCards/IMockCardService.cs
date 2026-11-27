namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public interface IMockCardService
{
    IReadOnlyList<MockCardResponse> GetCards();
    bool TryBlockCard(string cardId, out MockCardResponse? card);
    bool TryGetLatestTransactions(string cardId, out IReadOnlyList<MockCardTransactionResponse>? transactions);
}
