namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

public interface IBankOfCyprusSubscriptionService
{
    Task<BankOfCyprusSubscriptionResponse> CreateAsync(
        BankOfCyprusCreateSubscriptionRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BankOfCyprusSubscriptionResponse>> GetAsync(
        string subscriptionId,
        CancellationToken cancellationToken = default);
}
