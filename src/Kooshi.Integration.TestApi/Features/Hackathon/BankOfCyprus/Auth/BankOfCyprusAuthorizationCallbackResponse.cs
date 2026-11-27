namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;

public sealed record BankOfCyprusAuthorizationCallbackResponse(string SubscriptionId, bool AuthorizationCodeReceived);
