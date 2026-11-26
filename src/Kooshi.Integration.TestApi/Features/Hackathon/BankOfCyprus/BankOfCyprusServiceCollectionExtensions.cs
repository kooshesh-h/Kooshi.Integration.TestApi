using Microsoft.Extensions.Options;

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
            if (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseAddress))
            {
                client.BaseAddress = baseAddress;
            }
        });

        return services;
    }
}
