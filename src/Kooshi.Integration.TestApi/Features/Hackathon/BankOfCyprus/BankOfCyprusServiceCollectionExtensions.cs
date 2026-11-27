using Microsoft.Extensions.Options;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Auth;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Accounts;
using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus.Subscriptions;

namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;

public static class BankOfCyprusServiceCollectionExtensions
{
    public const string HttpClientName = "BankOfCyprus";

    public static IServiceCollection AddBankOfCyprusIntegration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<BankOfCyprusOptions>()
            .Bind(configuration.GetSection(BankOfCyprusOptions.SectionName));

        services.AddHttpClient(HttpClientName, (serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BankOfCyprusOptions>>().Value;
            if (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseAddress) &&
                Uri.UriSchemeHttps.Equals(baseAddress.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                // Requests in this integration are rooted at the configured API host.
                // Discarding a path in BaseUrl prevents Uri resolution from changing the
                // OAuth endpoint when a configuration value omits a trailing slash.
                client.BaseAddress = new Uri(baseAddress.GetLeftPart(UriPartial.Authority));
            }
        });

        services.AddMemoryCache();
        services.AddSingleton<IBankOfCyprusTokenService, BankOfCyprusTokenService>();
        services.AddSingleton<IBankOfCyprusAuthorizationService, BankOfCyprusAuthorizationService>();
        services.AddSingleton<IBankOfCyprusSubscriptionService, BankOfCyprusSubscriptionService>();
        services.AddSingleton<IBankOfCyprusAccountsService, BankOfCyprusAccountsService>();

        return services;
    }
}
