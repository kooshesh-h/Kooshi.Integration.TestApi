namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public static class DemoMockCorsPolicy
{
    public const string Name = "DemoMockEndpoints";

    public static readonly string[] AllowedOrigins =
    [
        "http://localhost:4200",
        "https://boc-demo.getkooshi.com"
    ];
}
