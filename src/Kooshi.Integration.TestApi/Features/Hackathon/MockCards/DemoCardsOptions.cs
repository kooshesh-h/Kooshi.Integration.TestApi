namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

/// <summary>Configuration for the isolated hackathon card demo.</summary>
public sealed class DemoCardsOptions
{
    public const string SectionName = "DemoCards";

    /// <summary>Must be explicitly true before the mock endpoints are mapped.</summary>
    public bool Enabled { get; init; }

    /// <summary>Environment names in which the demo may run.</summary>
    public string[] EnabledEnvironments { get; init; } = [];

    /// <summary>API key expected in the X-Demo-Api-Key request header.</summary>
    public string? ApiKey { get; init; }
}
