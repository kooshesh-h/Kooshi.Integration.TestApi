using Microsoft.Extensions.Options;

namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public static class MockCardServiceCollectionExtensions
{
    public static IServiceCollection AddMockCardDemo(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DemoCardsOptions>()
            .Bind(configuration.GetSection(DemoCardsOptions.SectionName));
        services.AddSingleton<IMockCardService, MockCardService>();
        services.AddSingleton<IDemoCustomerSessionService, DemoCustomerSessionService>();
        return services;
    }

    public static bool IsEnabledFor(this DemoCardsOptions options, string environmentName) =>
        options.Enabled &&
        !string.IsNullOrWhiteSpace(options.ApiKey) &&
        options.EnabledEnvironments.Any(environment => environment.Equals(environmentName, StringComparison.OrdinalIgnoreCase));
}
